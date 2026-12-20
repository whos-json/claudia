param([switch]$Test, [switch]$Screenshots)
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$csc = Join-Path $framework 'csc.exe'
$flags = @('/nologo','/optimize+','/win32icon:assets\Claudia.ico','/r:System.Web.Extensions.dll',"/r:$framework\WPF\UIAutomationClient.dll","/r:$framework\WPF\UIAutomationTypes.dll","/r:$framework\WPF\WindowsBase.dll")
$source = @('src\Claudia.cs','src\DesktopExit.cs')
if ($Test -or $Screenshots) {
    New-Item -ItemType Directory -Force -Path .build | Out-Null
    & $csc @flags /define:TESTBUILD /out:.build\Tests.exe @source src\Tests.cs
    if ($LASTEXITCODE) { throw 'Test compile failed' }
    & .\.build\Tests.exe .build
    if ($LASTEXITCODE) { throw 'Tests failed' }
    if ($Screenshots) {
        Copy-Item .build\local.png,.build\online.png docs\images
    }
}
& $csc @flags /target:winexe /out:Claudia.exe @source
if ($LASTEXITCODE) { throw 'Build failed' }
Get-FileHash .\Claudia.exe
