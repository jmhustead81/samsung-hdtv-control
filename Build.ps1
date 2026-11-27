$ErrorActionPreference = 'Stop'

$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$dist = New-Item -ItemType Directory -Force -Path (Join-Path $PSScriptRoot 'dist')
$exe = Join-Path $dist.FullName 'Samsung HDTV Control.exe'
$source = Join-Path $PSScriptRoot 'ToggleHdtv.cs'
& $compiler /nologo /warnaserror /optimize+ /target:winexe /platform:x64 "/out:$exe" $source
if ($LASTEXITCODE -ne 0) { throw "Compiler exited with code $LASTEXITCODE." }
$exe
