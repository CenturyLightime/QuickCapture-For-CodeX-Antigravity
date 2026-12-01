using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

internal sealed class Screenshot : Form {
 [StructLayout(LayoutKind.Sequential)] struct RECT {public int L,T,R,B; public Rectangle Box {get{return Rectangle.FromLTRB(L,T,R,B);}}}
 [StructLayout(LayoutKind.Sequential)] struct POINT {public int X,Y;}
 delegate bool EnumProc(IntPtr w,IntPtr p);
 [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
 [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc callback,IntPtr p);
 [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr w);
 [DllImport("user32.dll")] static extern bool IsIconic(IntPtr w);
 [DllImport("user32.dll")] static extern bool IsZoomed(IntPtr w);
 [DllImport("dwmapi.dll")] static extern int DwmFlush();
 [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr w,out RECT r);
 [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr w,out RECT r);
 [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr w,ref POINT p);
 [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr w,out uint pid);
 [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();
 [DllImport("user32.dll")] static extern bool AttachThreadInput(uint a,uint b,bool attach);
 [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr w);
 [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr w,int state);
 [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr w,int attr,out RECT r,int size);
 [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr w,int attr,out int r,int size);
 sealed class Candidate {public Rectangle Full,Client;}
 readonly List<Candidate> windows=new List<Candidate>();
 readonly Bitmap desktop;
 readonly Bitmap dimmed;
 readonly Panel confirmation=new Panel();
 readonly Button cancel=new Button(),confirm=new Button();
 readonly Rectangle screen;
 readonly System.Windows.Forms.Timer deadline;
 readonly Font font=new Font("Microsoft YaHei UI",11);
 Rectangle selection,downSelection,lastHint;
 Point start;
 bool pressed,custom,preferFull,review;
 string result="";
 readonly string test;

 Screenshot(string testMode){
  test=testMode;screen=SystemInformation.VirtualScreen;
  // EnumWindows returns top-to-bottom z order. Freeze window geometry with the pixels.
  uint self=(uint)Process.GetCurrentProcess().Id;
  EnumWindows((w,p)=>{
   uint pid;GetWindowThreadProcessId(w,out pid);int cloaked;
   if(pid==self||!IsWindowVisible(w)||IsIconic(w))return true;
   if(DwmGetWindowAttribute(w,14,out cloaked,4)==0&&cloaked!=0)return true;
   RECT full,client;
   if(DwmGetWindowAttribute(w,9,out full,16)!=0&&!GetWindowRect(w,out full))return true;
   if(full.Box.Width<40||full.Box.Height<30)return true;
   var c=new Candidate{Full=full.Box,Client=full.Box};
   if(GetClientRect(w,out client)){
    POINT origin=new POINT();ClientToScreen(w,ref origin);
    c.Client=new Rectangle(origin.X,origin.Y,client.R-client.L,client.B-client.T);
   }
   windows.Add(c);return true;
  },IntPtr.Zero);
  desktop=new Bitmap(screen.Width,screen.Height,PixelFormat.Format32bppArgb);
  using(var g=Graphics.FromImage(desktop))g.CopyFromScreen(screen.Location,Point.Empty,screen.Size);
  // Blend the desktop once, rather than alpha-blending millions of pixels per mouse move.
  dimmed=(Bitmap)desktop.Clone();
  using(var g=Graphics.FromImage(dimmed))using(var shade=new SolidBrush(Color.FromArgb(95,0,0,0)))g.FillRectangle(shade,new Rectangle(Point.Empty,dimmed.Size));
  Text="Codex Screenshot Selection";FormBorderStyle=FormBorderStyle.None;
  StartPosition=FormStartPosition.Manual;Bounds=screen;TopMost=true;ShowInTaskbar=false;
  DoubleBuffered=true;KeyPreview=true;Cursor=Cursors.Cross;
  confirmation.Size=new Size(88,40);confirmation.BackColor=Color.FromArgb(24,32,43);confirmation.Visible=false;
  cancel.Text="";cancel.AccessibleName="取消截图";confirm.Text="";confirm.AccessibleName="确认截图";
  int buttonX=4;
  foreach(var button in new[]{cancel,confirm}){
   button.SetBounds(buttonX,4,38,32);buttonX+=42;button.FlatStyle=FlatStyle.Flat;button.FlatAppearance.BorderSize=0;
   button.Font=new Font("Segoe UI",15);button.BackColor=confirmation.BackColor;button.ForeColor=button==cancel?Color.FromArgb(255,135,135):Color.FromArgb(110,231,170);
   button.FlatAppearance.MouseOverBackColor=Color.FromArgb(55,68,84);button.Cursor=Cursors.Hand;confirmation.Controls.Add(button);
   // Draw centered strokes instead of font glyphs, whose ascent can be clipped at high DPI.
   button.Paint+=(s,e)=>{
    var b=(Button)s;float cx=b.ClientSize.Width/2f,cy=b.ClientSize.Height/2f,r=Math.Min(b.ClientSize.Width,b.ClientSize.Height)*0.22f;
    e.Graphics.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
    using(var pen=new Pen(b.ForeColor,Math.Max(2f,r*0.28f))){
     pen.StartCap=pen.EndCap=System.Drawing.Drawing2D.LineCap.Round;
     if(b==cancel){e.Graphics.DrawLine(pen,cx-r,cy-r,cx+r,cy+r);e.Graphics.DrawLine(pen,cx+r,cy-r,cx-r,cy+r);}
     else e.Graphics.DrawLines(pen,new[]{new PointF(cx-r,cy),new PointF(cx-r*0.25f,cy+r*0.7f),new PointF(cx+r,cy-r*0.8f)});
    }
   };
  }
  cancel.Click+=(s,e)=>Close();confirm.Click+=(s,e)=>{if(review)Complete();};Controls.Add(confirmation);
  Shown+=(s,e)=>{
   // Explicitly show and take focus: the hidden-console launch must not hide the overlay.
   uint ignored;uint foregroundThread=GetWindowThreadProcessId(GetForegroundWindow(),out ignored),current=GetCurrentThreadId();
   bool attached=foregroundThread!=current&&AttachThreadInput(current,foregroundThread,true);
   try{ShowWindow(Handle,5);BringToFront();SetForegroundWindow(Handle);Activate();Focus();}
   finally{if(attached)AttachThreadInput(current,foregroundThread,false);}
   Snap(PointToClient(System.Windows.Forms.Cursor.Position));
   if(test!=null){var timer=new System.Windows.Forms.Timer{Interval=300};timer.Tick+=(ts,te)=>{
    timer.Stop();timer.Dispose();
    if(test=="--test-capture"||test=="--test-cancel"||test=="--test-toolbar"){
     selection=new Rectangle(24,24,120,80);ReviewSelection();
     if(!review||!confirmation.Visible||result.Length!=0)throw new InvalidOperationException("Selection was not held for confirmation");
     if(!confirmation.ClientRectangle.Contains(cancel.Bounds)||!confirmation.ClientRectangle.Contains(confirm.Bounds))throw new InvalidOperationException("Toolbar buttons clipped");
     if(test=="--test-toolbar")using(var preview=new Bitmap(confirmation.Width,confirmation.Height)){confirmation.DrawToBitmap(preview,confirmation.ClientRectangle);preview.Save(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"screenshot-toolbar-preview.png"),ImageFormat.Png);}
     if(test=="--test-capture")confirm.PerformClick();else cancel.PerformClick();
    }else Close();
   };timer.Start();}
  };
  KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Escape)Close();if(e.KeyCode==Keys.Enter&&review){Complete();e.Handled=true;}if(e.KeyCode==Keys.Space&&!pressed&&!review){preferFull=!preferFull;Snap(PointToClient(System.Windows.Forms.Cursor.Position));}};
  MouseDown+=(s,e)=>{
   if(e.Button==MouseButtons.Right){Close();return;}
   if(e.Button!=MouseButtons.Left)return;
   if(review){review=false;confirmation.Hide();Cursor=Cursors.Cross;}
   Snap(e.Location);start=e.Location;downSelection=selection;pressed=true;custom=false;Capture=true;
  };
  MouseMove+=(s,e)=>{
   if(review)return;
   if(!pressed){Snap(e.Location);return;}
   if(Math.Abs(e.X-start.X)>=4||Math.Abs(e.Y-start.Y)>=4)custom=true;
   if(custom)SetSelection(SelectionRect(start,e.Location,desktop.Size));
  };
  MouseUp+=(s,e)=>{
   if(!pressed||e.Button!=MouseButtons.Left)return;
   pressed=false;Capture=false;SetSelection(custom?SelectionRect(start,e.Location,desktop.Size):downSelection);
   ReviewSelection();
  };
  deadline=new System.Windows.Forms.Timer{Interval=90000};deadline.Tick+=(s,e)=>Close();deadline.Start();
 }
 internal static Rectangle SelectionRect(Point a,Point b,Size size){return Rectangle.Intersect(Rectangle.FromLTRB(Math.Min(a.X,b.X),Math.Min(a.Y,b.Y),Math.Max(a.X,b.X),Math.Max(a.Y,b.Y)),new Rectangle(Point.Empty,size));}
 void Snap(Point local){
  Point global=new Point(local.X+screen.X,local.Y+screen.Y);
  Rectangle next=screen;
  foreach(var w in windows){if(!w.Full.Contains(global))continue;next=!preferFull&&w.Client.Contains(global)&&w.Client.Width>2&&w.Client.Height>2?w.Client:w.Full;break;}
  next.Offset(-screen.X,-screen.Y);next=Rectangle.Intersect(next,new Rectangle(Point.Empty,desktop.Size));
  SetSelection(next);
 }
 Rectangle HintBounds(Rectangle box){
  int width=review?300:custom?280:840;
  int x=Math.Max(8,Math.Min(box.X+8,ClientSize.Width-width-16));
  int y=box.Y>46?box.Y-40:Math.Min(ClientSize.Height-40,box.Y+8);
  return new Rectangle(x-4,y-4,Math.Min(width,ClientSize.Width-8),34);
 }
 static void AddBorder(Region dirty,Rectangle box){
  if(box.Width<=0||box.Height<=0)return;
  dirty.Union(new Rectangle(box.X-2,box.Y-2,box.Width+4,5));
  dirty.Union(new Rectangle(box.X-2,box.Bottom-3,box.Width+4,5));
  dirty.Union(new Rectangle(box.X-2,box.Y-2,5,box.Height+4));
  dirty.Union(new Rectangle(box.Right-3,box.Y-2,5,box.Height+4));
 }
 void SetSelection(Rectangle next){
  if(selection==next)return;
  // Only redraw changed strips and the size label; the selected interior is unchanged.
  using(var dirty=new Region(selection)){
   dirty.Xor(next);AddBorder(dirty,selection);AddBorder(dirty,next);
   dirty.Union(lastHint);dirty.Union(HintBounds(selection));dirty.Union(HintBounds(next));selection=next;Invalidate(dirty);
  }
 }
 void ReviewSelection(){
  if(selection.Width<=2||selection.Height<=2)return;
  Invalidate(lastHint);Invalidate(HintBounds(selection));review=true;Cursor=Cursors.Default;
  // Apply all toolbar dimensions in the same physical-pixel coordinate system after autoscaling.
  float scale;using(var g=CreateGraphics())scale=g.DpiX/96f;
  int inset=(int)Math.Round(5*scale),w=(int)Math.Round(42*scale),h=(int)Math.Round(36*scale);
  confirmation.Size=new Size(w*2+inset*3,h+inset*2);
  cancel.SetBounds(inset,inset,w,h);confirm.SetBounds(w+inset*2,inset,w,h);
  var monitor=Screen.FromPoint(new Point(selection.Right+screen.X-1,selection.Bottom+screen.Y-1)).WorkingArea;
  monitor.Offset(-screen.X,-screen.Y);
  int x=Math.Max(monitor.Left,Math.Min(selection.Right-confirmation.Width,monitor.Right-confirmation.Width));
  int y=selection.Bottom+8;
  if(y+confirmation.Height>monitor.Bottom)y=Math.Max(monitor.Top,selection.Bottom-confirmation.Height-8);
  confirmation.Location=new Point(x,y);confirmation.Show();confirmation.BringToFront();confirm.Focus();
  Invalidate(HintBounds(selection));
 }
 void Complete(){
  selection=Rectangle.Intersect(selection,new Rectangle(Point.Empty,desktop.Size));
  if(selection.Width<=2||selection.Height<=2)return;
  using(var crop=desktop.Clone(selection,PixelFormat.Format32bppArgb))using(var stream=new MemoryStream()){
   crop.Save(stream,ImageFormat.Png);result=Convert.ToBase64String(stream.ToArray());
  }
  Close();
 }
 protected override void OnPaint(PaintEventArgs e){
  var clip=Rectangle.Intersect(e.ClipRectangle,ClientRectangle);
  e.Graphics.DrawImage(dimmed,clip,clip,GraphicsUnit.Pixel);
  if(selection.Width>0&&selection.Height>0){
   var visible=Rectangle.Intersect(selection,clip);
   if(visible.Width>0&&visible.Height>0)e.Graphics.DrawImage(desktop,visible,visible,GraphicsUnit.Pixel);
   using(var pen=new Pen(Color.FromArgb(76,190,255),2))e.Graphics.DrawRectangle(pen,selection.X,selection.Y,selection.Width-1,selection.Height-1);
  }
  string hint=review?"✓ 确认 / × 取消 · Enter 确认":custom?"自由框选 · 松开后确认":"悬停吸附 · 单击截窗口 · 拖动自由框选 · 空格切换内容/完整窗口 · Esc 取消";
  string text=hint+"  "+selection.Width+" × "+selection.Height;
  var label=HintBounds(selection);
  lastHint=label;
  using(var panel=new SolidBrush(Color.FromArgb(230,20,28,38)))e.Graphics.FillRectangle(panel,label);
  TextRenderer.DrawText(e.Graphics,text,font,new Point(label.X+4,label.Y+4),Color.White,TextFormatFlags.NoPadding);
 }
 protected override void Dispose(bool disposing){if(disposing){deadline.Dispose();desktop.Dispose();dimmed.Dispose();font.Dispose();cancel.Font.Dispose();confirm.Font.Dispose();}base.Dispose(disposing);}
 [STAThread] static void Main(string[] args){
  if(args.Length>0&&args[0]=="--self-test"){
   if(SelectionRect(new Point(150,100),new Point(-10,20),new Size(120,80))!=new Rectangle(0,20,120,60))Environment.Exit(2);
   Console.Write("geometry-ok");return;
  }
  IntPtr owner=IntPtr.Zero;bool minimized=false,wasMaximized=false;
  try{SetProcessDPIAware();Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
   uint ownerPid=0;bool keepVisible=Array.IndexOf(args,"--keep-visible")>=0;
   int ownerArg=Array.IndexOf(args,"--owner-pid");
   if(ownerArg>=0){
    if(ownerArg+1>=args.Length||!uint.TryParse(args[ownerArg+1],out ownerPid))throw new ArgumentException("Invalid owner PID");
    int area=0;
    EnumWindows((w,p)=>{uint pid;GetWindowThreadProcessId(w,out pid);RECT r;
     if(pid==ownerPid&&IsWindowVisible(w)&&!IsIconic(w)&&GetWindowRect(w,out r)&&r.Box.Width*r.Box.Height>area){owner=w;area=r.Box.Width*r.Box.Height;}return true;
    },IntPtr.Zero);
    if(owner==IntPtr.Zero)throw new InvalidOperationException("ChatGPT window unavailable");
    if(!keepVisible){wasMaximized=IsZoomed(owner);ShowWindow(owner,6);minimized=true;DwmFlush();Thread.Sleep(180);}
    if(args[0].StartsWith("--test-")&&IsIconic(owner)==keepVisible)throw new InvalidOperationException("Window visibility mode mismatch");
   }
   string testMode=args.Length>0&&args[0].StartsWith("--test-")?args[0]:null;
   using(var form=new Screenshot(testMode)){Application.Run(form);Console.Write(form.result);}
  }catch(Exception e){Console.Error.Write(e.GetType().Name+": "+e.Message);Environment.ExitCode=1;}
  finally{if(minimized){ShowWindow(owner,wasMaximized?3:9);SetForegroundWindow(owner);}}
 }
}
