param([switch]$Lint)
$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
  if (-not $env:ANDROID_HOME) { $env:ANDROID_HOME = Join-Path $env:LOCALAPPDATA 'Android\Sdk' }
  $gradle = Get-Command gradle -ErrorAction SilentlyContinue
  if ($gradle) { $exe = $gradle.Source } else {
    $exe = (Get-ChildItem "$env:USERPROFILE\.gradle\wrapper\dists\gradle-8.13-bin" -Recurse -Filter gradle.bat -ErrorAction SilentlyContinue | Select-Object -First 1).FullName
  }
  if (-not $exe) { throw 'Install Gradle 8.13 or open the android folder in Android Studio.' }
  $tasks = @('assembleDebug')
  if ($Lint) { $tasks += 'lintDebug' }
  & $exe --console=plain @tasks
  if ($LASTEXITCODE -ne 0) { throw "Gradle failed: $LASTEXITCODE" }
  $dest = Join-Path (Split-Path $PSScriptRoot) 'dist'
  New-Item -ItemType Directory -Force $dest | Out-Null
  Copy-Item 'app\build\outputs\apk\debug\app-debug.apk' (Join-Path $dest 'DoweStepsRecorder-Android-1.0.0-debug.apk') -Force
  Write-Host "APK saved to $dest"
} finally { Pop-Location }
