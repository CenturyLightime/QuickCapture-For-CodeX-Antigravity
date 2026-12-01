param(
    [string]$AppDir = (Join-Path $env:LOCALAPPDATA 'Programs\antigravity'),
    [switch]$Uninstall
)

$ErrorActionPreference = 'Stop'
$appDir = (Resolve-Path -LiteralPath $AppDir).Path
$exe = Join-Path $appDir 'Antigravity.exe'
if ((Get-Item -LiteralPath $exe).VersionInfo.FileVersion -ne '2.37.0') {
    throw 'This installer supports Windows Antigravity 2.37.0.'
}
$resources = Join-Path $appDir 'resources'
$archive = Join-Path $resources 'app.asar'
$helperHash = '2add62ee6a35bafe598896b064838223c448ea963ab5d03b0d52026ab3cc3eb7'
$currentHash = (Get-FileHash -LiteralPath $archive).Hash
$editions = @(
    @{
        Name = 'stock'
        Backup = 'app.asar.before-quick-screenshot-stock'
        Original = '7781b2aa00300902a2a3e2e5f6722eedc32216c290f426b47b767c7ce8c08e5f'
        Patched = '32b675d9cb3082e3a9b0bdbd097ad25749ed97373470dd85eee094542fdf9540'
    },
    @{
        Name = 'Chinese localized'
        Backup = 'app.asar.before-quick-screenshot'
        Original = '2155ea67fd94a98bd6344e70b9984318b0c1358195135ff386543fcb8d6f0f20'
        Patched = '78d22931efcc5f999d208ae76040f9217e2b8965df7e897c4810a02b3df492ae'
    }
)
$edition = $editions | Where-Object { $currentHash -in @($_.Original, $_.Patched) }
if (-not $edition) {
    throw 'The current archive does not match either supported Antigravity 2.37.0 edition.'
}
$backup = Join-Path $resources $edition.Backup
$originalHash = $edition.Original
$patchedHash = $edition.Patched

if ($Uninstall -and $currentHash -eq $originalHash) {
    Write-Output 'QuickCapture is already uninstalled.'
    return
}
if (Get-Process Antigravity -ErrorAction SilentlyContinue | Where-Object Path -eq $exe) {
    throw 'Save your work and fully quit Antigravity before running this installer.'
}

$stage = Join-Path $resources ('app.asar.quick-capture-' + [guid]::NewGuid().ToString('N'))
$replaced = $stage + '.replaced'
try {
    if ($Uninstall) {
        if ($currentHash -ne $patchedHash -or (Get-FileHash -LiteralPath $backup).Hash -ne $originalHash) {
            throw 'The current archive or its backup has changed. Automatic rollback stopped.'
        }
        Copy-Item -LiteralPath $backup -Destination $stage
        if ((Get-FileHash -LiteralPath $archive).Hash -ne $currentHash) { throw 'The archive changed during rollback.' }
        [IO.File]::Replace($stage, $archive, $replaced)
        Write-Output "Antigravity $($edition.Name) archive restored."
        return
    }

    if ((Test-Path -LiteralPath $backup) -and (Get-FileHash -LiteralPath $backup).Hash -ne $originalHash) {
        throw 'The previous backup has changed. Installation stopped.'
    }
    if ($currentHash -eq $patchedHash -and -not (Test-Path -LiteralPath $backup)) {
        throw 'The patched archive has no verified original backup.'
    }
    if ($currentHash -eq $originalHash) {
        $node = (Get-Command node.exe -ErrorAction Stop).Source
        & $node (Join-Path $PSScriptRoot 'build.cjs') $archive $stage
        if ($LASTEXITCODE -or (Get-FileHash -LiteralPath $stage).Hash -ne $patchedHash) {
            throw 'Patched archive verification failed.'
        }
    }
    $helper = Join-Path $PSScriptRoot 'Codex.Screenshot.exe'
    if ((Get-FileHash -LiteralPath $helper).Hash -ne $helperHash) { throw 'Screenshot component checksum mismatch.' }
    $dir = Join-Path $resources 'quick-screenshot'
    New-Item -ItemType Directory -Path $dir -Force | Out-Null
    Copy-Item -LiteralPath $helper,(Join-Path $PSScriptRoot 'LICENSE') -Destination $dir
    if ($currentHash -eq $originalHash) {
        if ((Get-FileHash -LiteralPath $archive).Hash -ne $currentHash) { throw 'The archive changed during installation.' }
        if (Test-Path -LiteralPath $backup) { [IO.File]::Replace($stage, $archive, $replaced) }
        else { [IO.File]::Replace($stage, $archive, $backup) }
    }
    Write-Output "QuickCapture is installed for Antigravity $($edition.Name). Open the app to use the composer button."
} finally {
    foreach ($temporary in @($stage, $replaced)) {
        if (Test-Path -LiteralPath $temporary) { Remove-Item -LiteralPath $temporary -Force }
    }
}
