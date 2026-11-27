$ErrorActionPreference = 'Stop'

$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$dist = New-Item -ItemType Directory -Force -Path (Join-Path $PSScriptRoot 'dist')
$exe = Join-Path $dist.FullName 'Samsung HDTV Control.exe'
$source = Join-Path $PSScriptRoot 'ToggleHdtv.cs'
$icon = Join-Path $PSScriptRoot 'Samsung HDTV Control.ico'
& $compiler /nologo /warnaserror /optimize+ /target:winexe /platform:x64 "/out:$exe" "/win32icon:$icon" "/resource:$icon,SamsungHdtvIcon" $source
if ($LASTEXITCODE -ne 0) { throw "Compiler exited with code $LASTEXITCODE." }
Copy-Item -LiteralPath $icon -Destination $dist.FullName -Force
$exe
