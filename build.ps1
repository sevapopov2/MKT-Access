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
Copy-Item $dll bin/prism.dll
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /platform:x64 /out:bin\MKTAccess.exe src\Launcher.cs src\Prism.cs
if ($LASTEXITCODE){throw "Compilation failed"}
