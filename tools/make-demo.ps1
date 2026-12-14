# Rebuilds docs/demo.gif. Needs ffmpeg on the PATH.
# Usage: powershell -ExecutionPolicy Bypass -File tools\make-demo.ps1
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$bin = Join-Path $root 'bin'
$frames = Join-Path $root 'docs\frames'
New-Item -ItemType Directory -Force $bin | Out-Null

& $csc /nologo /target:exe /optimize /main:DemoGen /r:System.Windows.Forms.dll /r:System.Drawing.dll `
    "/out:$bin\DemoGen.exe" (Join-Path $PSScriptRoot 'DemoGen.cs') (Join-Path $root 'MxAkku.cs')
if ($LASTEXITCODE -ne 0) { throw "Build failed" }
& "$bin\DemoGen.exe" $frames
if ($LASTEXITCODE -ne 0) { throw "Rendering frames failed" }

& ffmpeg -y -loglevel error -f concat -safe 0 -i (Join-Path $frames 'list.txt') `
    -vf "split[a][b];[a]palettegen=stats_mode=full:reserve_transparent=0[p];[b][p]paletteuse=dither=none" `
    -fps_mode vfr -loop 0 (Join-Path $root 'docs\demo.gif')
if ($LASTEXITCODE -ne 0) { throw "ffmpeg failed" }
Write-Host "Wrote docs\demo.gif"
