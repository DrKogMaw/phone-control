$ErrorActionPreference = 'Stop'
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
Push-Location $PSScriptRoot
try {
    & $compiler /nologo /target:winexe /platform:x64 /optimize+ /warnaserror+ /utf8output /codepage:65001 /win32icon:PhoneControl.ico /win32manifest:PhoneControl.manifest '/out:Phone Control.exe' /r:System.Windows.Forms.dll /r:System.Drawing.dll PhoneControl.cs
    if ($LASTEXITCODE -ne 0) { throw 'Phone Control build failed.' }
} finally {
    Pop-Location
}
