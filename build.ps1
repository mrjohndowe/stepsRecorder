param([string]$Repository = '')
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
if ($Repository -and $Repository -cnotmatch '^[A-Za-z0-9-]+/[A-Za-z0-9_.-]+$') { throw 'Use owner/repository' }
New-Item -ItemType Directory -Force dist | Out-Null
Set-Content dist/Feed.cs ('static class Feed { public static readonly string Repo = "' + $Repository + '"; }') -Encoding ASCII
& "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /optimize+ /resource:logo.png /r:System.Web.Extensions.dll /r:System.Net.Http.dll /r:System.IO.Compression.dll /out:dist\StepsRecorderSetup.exe Recorder.cs Distribution.cs dist\Feed.cs
if ($LASTEXITCODE) { throw 'Build failed' }
Copy-Item dist\StepsRecorderSetup.exe dist\StepsRecorder.exe -Force

