$ErrorActionPreference = 'Stop'
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$build = Join-Path $PSScriptRoot '..\.build'
New-Item -ItemType Directory -Force $build | Out-Null
& $csc /nologo "/out:$build\RenderIcon.exe" "$PSScriptRoot\RenderIcon.cs"
if ($LASTEXITCODE) { throw 'Icon compiler failed' }
& "$build\RenderIcon.exe" $PSScriptRoot
if ($LASTEXITCODE) { throw 'Icon render failed' }
