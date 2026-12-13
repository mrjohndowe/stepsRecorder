param([ValidateRange(0,2147483647)][int]$ReleaseNumber = 0)
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
# Reserve the first revision for the bootstrap installer before the first release.
$version = if ($ReleaseNumber) {
    '1.{0}.{1}.0' -f [math]::Floor($ReleaseNumber / 60000), ($ReleaseNumber % 60000)
} else { '1.0.0.1' }
New-Item -ItemType Directory -Force dist | Out-Null
Set-Content dist/Version.cs ('[assembly:System.Reflection.AssemblyVersion("' + $version + '")]') -Encoding ASCII
$sdk = Get-ChildItem "C:\Program Files (x86)\Windows Kits\10\UnionMetadata\10.*\Windows.winmd" | Sort-Object FullName -Descending | Select-Object -First 1
if (!$sdk) { throw 'Install the Windows 10 or 11 SDK for Windows OCR metadata.' }
$framework = "$env:windir\Microsoft.NET\Framework64\v4.0.30319"
& "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /r:System.Security.dll "/r:$($sdk.FullName)" "/r:$framework\System.Runtime.WindowsRuntime.dll" "/r:$framework\System.Runtime.dll" "/r:$framework\System.Runtime.InteropServices.WindowsRuntime.dll" /target:winexe /win32icon:docs\app.ico /optimize+ /resource:logo.png /r:System.Web.Extensions.dll /r:System.Net.Http.dll /r:System.IO.Compression.dll /out:dist\StepsRecorderSetup.exe Recorder.cs Privacy.cs PrivacySettings.cs Redactor.cs Distribution.cs dist\Version.cs
if ($LASTEXITCODE) { throw 'Build failed' }
Copy-Item dist\StepsRecorderSetup.exe dist\StepsRecorder.exe -Force
Write-Host "Built Dowe Steps Recorder v$version"


