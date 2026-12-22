param([string]$OutputDir="bin", [switch]$Test)
$ErrorActionPreference="Stop"
Set-Location $PSScriptRoot
New-Item -ItemType Directory -Force bin | Out-Null
$dll="bin/sdk/dynamic/release/bin/prism.dll"
if (!(Test-Path $dll)) {
    Invoke-WebRequest "https://github.com/ethindp/prism/releases/download/v0.18.4/prism-windows-x64.zip" -OutFile bin/prism-windows-x64.zip
    if ((Get-FileHash bin/prism-windows-x64.zip).Hash -ne "623ab4d0efb00d0cd278ed9e6c79c96b60951d285bf2ba8524ce4b718d003520"){throw "Invalid archive"}
    Expand-Archive bin/prism-windows-x64.zip bin/sdk -Force
}
if ((Get-FileHash $dll).Hash -ne "ADBE41D4C01435B3093C57B72C3E337394348D7C40EC4D22B98D9E29CC149697"){throw "Invalid DLL"}
New-Item -ItemType Directory -Force "$OutputDir/locales" | Out-Null
Copy-Item LICENSE "$OutputDir/LICENSE"
Copy-Item locales/*.po "$OutputDir/locales/"
New-Item -ItemType Directory -Force "$OutputDir/resources/controllers" | Out-Null
Copy-Item resources/controllers/controller-profiles.json "$OutputDir/resources/controllers/"
Copy-Item $dll "$OutputDir/prism.dll"
$compiler="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$options=@('/nologo','/reference:System.Web.Extensions.dll','/platform:x64',
    '/resource:locales\MKTAccess.pot,MKTAccess.pot','/recurse:src\*.cs')
$metadata=Get-ChildItem "${env:ProgramFiles(x86)}\Windows Kits\10\UnionMetadata\10.*\Windows.winmd" -ErrorAction SilentlyContinue | Sort-Object FullName -Descending | Select-Object -First 1
if($metadata) {
    $options+='/define:WINDOWS_OCR'
    $options+='/reference:System.Runtime.dll,System.Runtime.WindowsRuntime.dll,System.Runtime.InteropServices.WindowsRuntime.dll'
    $options+="/reference:$($metadata.FullName)"
}
& $compiler /target:winexe "/out:$OutputDir\MKTAccess.exe" @options
if ($LASTEXITCODE){throw "Compilation failed"}
if ($Test) {
    & $compiler /main:BindingTests "/out:$OutputDir\BindingTests.exe" @options tests\BindingTests.cs
    if ($LASTEXITCODE){throw "Test compilation failed"}
    & "$OutputDir/BindingTests.exe"
    if ($LASTEXITCODE){throw "Tests failed"}
}
