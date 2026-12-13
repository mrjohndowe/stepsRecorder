# Dowe Steps Recorder 1.0

Extract the ZIP. Run StepsRecorderSetup.exe to install for your Windows account, or StepsRecorder.exe to run directly. Keep the installer filename intact. Both use Windows 11's built-in .NET Framework. These binaries are unsigned.

Press Record and click outside the recorder. Each mouse press records the clicked monitor with a red circle, window title, position and time. The recorder ignores its own controls. Pause before viewing sensitive information. Keyboard input is not logged, but visible text can appear in screenshots. Elevated apps, secure desktops and protected video may not capture. Rapid clicks can capture a later screen state.

Stop, select steps, add comments or remove images, then save HTML or ZIP. Extract ZIP reports before opening Steps.html. Print from the browser for PDF. Unsaved sessions are held in memory and stop at 100 MB of compressed images. Review before sharing.

## Install and update

Shortcuts are created on the desktop and Start menu. To uninstall, close the app and remove those shortcuts and the folder:  
`%LOCALAPPDATA%\Dowe Technologies\Steps Recorder`.  
This includes preferences and previous versions.

Automatic updates require a public GitHub repository you control. For this build, create  
`%LOCALAPPDATA%\Dowe Technologies\Steps Recorder\updates.txt`  
containing only owner/repository in UTF-8. Create the folder if needed. Remove the file to disable checks. Only use a trusted repository because it supplies executable code.

Build with powershell  
```powershell
$scriptFile = ".\build.ps1"
$testCommand = "-- --test-install"
$filePath = "J:\.gitClones\stepsRecorder"

Set-Location $filePath
$startProgram = "Start-Process -Wait -PassThru"

if($startProgram -eq 0){
    powershell -ExecutionPolicy Bypass -File $scriptFile 
}else{
    powershell -ExecutionPolicy Bypass -File $scriptFile 
}


```

from the source directory. Optionally pass -Repository owner/repository to embed the feed. Increment AssemblyVersion in Distribution.cs before each release. Publish a stable GitHub release with matching tag (for example v1.0.1.0) and attach dist\StepsRecorderSetup.exe with its original name. The installed app checks at startup and via Updates, downloads newer builds, verifies GitHub's SHA-256 digest and asks before restarting. Save work first. A checksum does not verify publisher identity. No recording is uploaded.

Run `dist\StepsRecorder.exe --test` and `--test-install` separately with `Start-Process -Wait -PassThru`.  
Exit code zero indicates success. The tests use a synthetic image and temporary shortcut.
