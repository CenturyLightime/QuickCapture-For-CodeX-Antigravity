param([Parameter(Mandatory = $true)][string]$ThemeDir)

$ErrorActionPreference = 'Stop'
$theme = (Resolve-Path -LiteralPath $ThemeDir).Path
$engine = Join-Path $theme 'engine'
$session = Get-Content -Raw -LiteralPath (Join-Path $engine 'session.mjs')
if ($session -notmatch 'installScreenshotButton,captureRegion' -or
    $session -notmatch 'Runtime.addBinding.{0,12}name:.codexCaptureRegion' -or
    $session -notmatch 'capture-visible') {
    throw 'This Sandrone Codex installation does not expose the matching screenshot bridge.'
}
$manifest = Get-Content -Raw -LiteralPath (Join-Path $theme 'integrity.json') | ConvertFrom-Json
$files = @('screenshot.mjs', 'Codex.Screenshot.exe')
foreach ($file in $files) {
    $source = Join-Path $PSScriptRoot $file
    if ((Get-FileHash -LiteralPath $source).Hash -ne $manifest."engine/$file") {
        throw "Installed theme manifest does not match $file. Use a compatible Sandrone release."
    }
    $target = Join-Path $engine $file
    if ((Test-Path -LiteralPath $target) -and (Get-FileHash -LiteralPath $target).Hash -ne $manifest."engine/$file") {
        throw "Local $file has been modified. The installer did not overwrite it."
    }
}
foreach ($file in $files) {
    $target = Join-Path $engine $file
    if (-not (Test-Path -LiteralPath $target)) {
        [IO.File]::Copy((Join-Path $PSScriptRoot $file), $target, $false)
    }
}
Write-Output 'Sandrone Codex screenshot integration verified. Restart the theme to load it.'
