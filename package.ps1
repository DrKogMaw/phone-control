param([Parameter(Mandatory)][string]$WixBin)
$ErrorActionPreference = 'Stop'
$compiler = Join-Path $WixBin 'candle.exe'
$linker = Join-Path $WixBin 'light.exe'
$object = Join-Path $env:TEMP ('PhoneControl-' + [Guid]::NewGuid().ToString('N') + '.wixobj')
Push-Location $PSScriptRoot
try {
    & .\build.ps1
    & $compiler -nologo '-dTools=tools\scrcpy-win64-v5.0.1' -out $object PhoneControl.wxs
    if ($LASTEXITCODE) { throw 'Installer compilation failed.' }
    & $linker -nologo -spdb -out 'Phone Control Setup.msi' $object
    if ($LASTEXITCODE) { throw 'Installer validation or linking failed.' }
} finally {
    Pop-Location
    if (Test-Path -LiteralPath $object) { Remove-Item -LiteralPath $object }
}
