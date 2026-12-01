import {execFile} from 'node:child_process';
import {fileURLToPath} from 'node:url';
import {readFile} from 'node:fs/promises';

export function installScreenshotButton(){
 const key='__CODEX_SCREENSHOT_BUTTON__';
 if(window[key]?.version===2){window[key].sync();return;}
 window[key]?.dispose?.();
 let busy=false,queued=false,origin=null;
 const buttons=new Set();
 const sync=()=>{
  for(const b of buttons)if(!b.isConnected)buttons.delete(b);
  for(const add of document.querySelectorAll('[data-composer-navigation-target="add-context"]')){
   const parent=add.closest('span.contents')||add;
   if(parent.nextElementSibling?.matches('[data-codex-screenshot-button]'))continue;
   const b=document.createElement('button');b.type='button';b.className=add.className;
   b.dataset.codexScreenshotButton='true';b.setAttribute('aria-label','截图');b.title='截图：最小化后框选；Alt＋点击保留窗口；悬停吸附窗口，拖动自由框选';
   b.innerHTML='<svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.7" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M8 5 9.5 3h5L16 5h4a1 1 0 0 1 1 1v13a1 1 0 0 1-1 1H4a1 1 0 0 1-1-1V6a1 1 0 0 1 1-1z"/><circle cx="12" cy="12" r="4"/></svg>';
   b.addEventListener('click',event=>{
    if(busy)return;
    origin=document.querySelector('[data-codex-composer][contenteditable="true"]');
    if(!origin||typeof window.codexCaptureRegion!=='function'){b.title='截图连接尚未就绪，请稍后再试';return;}
    busy=true;for(const x of buttons){x.disabled=true;x.setAttribute('aria-busy','true');}
    window.codexCaptureRegion(event.altKey?'capture-visible':'capture');
   });
   parent.after(b);buttons.add(b);
  }
 };
 const observer=new MutationObserver(()=>{if(!queued){queued=true;queueMicrotask(()=>{queued=false;sync();});}});
 observer.observe(document.documentElement,{subtree:true,childList:true});
 window[key]={version:2,sync,finish(data,error){
  try{
   if(error)throw new Error(error);
   if(data){
    if(!origin?.isConnected)throw new Error('聊天已切换，请重新截图');
    const bytes=Uint8Array.from(atob(data),c=>c.charCodeAt(0));
    const dt=new DataTransfer();dt.items.add(new File([bytes],`截图-${Date.now()}.png`,{type:'image/png'}));
    origin.focus();origin.dispatchEvent(new ClipboardEvent('paste',{clipboardData:dt,bubbles:true,cancelable:true}));
   }
  }catch(e){for(const b of buttons)b.title='截图未添加：'+e.message;console.error('截图未添加：'+e.message);}
  finally{busy=false;origin=null;for(const b of buttons){b.disabled=false;b.removeAttribute('aria-busy');}}
 },dispose(){observer.disconnect();for(const b of buttons)b.remove();delete window[key];}};
 sync();
}

let capturing=false;
export async function captureRegion(session,keepVisible=false){
 if(capturing){await session.evaluate(`window.__CODEX_SCREENSHOT_BUTTON__?.finish(null)`);return;}
 capturing=true;
 try{
  const state=JSON.parse((await readFile(new URL('../state/managed.json',import.meta.url),'utf8')).replace(/^\uFEFF/,''));
  if(!Number.isSafeInteger(state.ownerPid)||state.ownerPid<=0)throw new Error('未找到 ChatGPT 窗口进程');
  const args=['--owner-pid',String(state.ownerPid),...(keepVisible?['--keep-visible']:[])];
  const data=await new Promise((resolve,reject)=>execFile(fileURLToPath(new URL('./Codex.Screenshot.exe',import.meta.url)),args,{windowsHide:true,timeout:120000,maxBuffer:48*1024*1024},(error,stdout)=>error?reject(new Error('截图窗口未能完成，请重试')):resolve(stdout.trim())));
  await session.evaluate(`window.__CODEX_SCREENSHOT_BUTTON__?.finish(${JSON.stringify(data||null)})`);
 }catch(e){await session.evaluate(`window.__CODEX_SCREENSHOT_BUTTON__?.finish(null,${JSON.stringify(e.message)})`).catch(()=>{});}
 finally{capturing=false;}
}
