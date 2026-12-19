# Dowe Steps Recorder
[![Download for Android](https://img.shields.io/badge/Download_for_Android-APK_Preview-257745?style=for-the-badge)](https://github.com/mrjohndowe/stepsRecorder/releases/download/android-v1.0.0/DoweStepsRecorder-Android.apk) · [Android release notes](https://github.com/mrjohndowe/stepsRecorder/releases/tag/android-v1.0.0)

[![Download for Windows](https://img.shields.io/badge/Download_for_Windows-Installer-c31d30?style=for-the-badge)](https://github.com/mrjohndowe/stepsRecorder/releases/latest/download/StepsRecorderSetup.exe)

[Portable download](https://github.com/mrjohndowe/stepsRecorder/releases/latest/download/StepsRecorder.exe) · [Changelog](CHANGELOG.md) · [All releases](https://github.com/mrjohndowe/stepsRecorder/releases)

Run StepsRecorderSetup.exe to install for your Windows account, or StepsRecorder.exe to run directly. Keep the installer filename intact. Both use Windows 11's built-in .NET Framework. These binaries are unsigned.

Press Record and click outside the recorder. Each mouse press records the clicked monitor with a red circle, window title, position and time. The recorder ignores its own controls. Pause before viewing sensitive information. Keyboard input is not logged, but visible text can appear in screenshots. Elevated apps, secure desktops and protected video may not capture. Rapid clicks can capture a later screen state.

Stop, select steps, add comments or remove images, then save HTML or ZIP. Extract ZIP reports before opening Steps.html. Print from the browser for PDF. Unsaved sessions are held in memory and stop at 100 MB of compressed images. Review before sharing.

## Typing instructions

Select a click and enter the text to show in **Type**. Press Enter in that field or select **Then press Enter** to include the key instruction. Leave the field empty and check the box for a standalone Enter step. **Clear** removes both from the selected step. The line appears above the comment and screenshot. Text typed in other applications is never captured. Redact any sensitive information visible in screenshots separately.

## Privacy settings and suggested redactions

Open Settings while stopped. Use the separate boxes for names, phone numbers, email addresses, street addresses and other private text. Enter one value per line. Older saved entries appear in Other private text and still match automatically. Save and rescan encrypts this list for your Windows account in %LOCALAPPDATA%\Dowe Technologies\Steps Recorder\privacy.dat. Remove a line and save to forget it.

Stop triggers local Windows OCR. Select a flagged step and open Redact screenshot. Numbered outlines show candidates for personal entries, email addresses, US phone numbers, SSNs, long card-like numbers and some labeled secrets. Check individual candidates or select all. Add manual boxes as needed. Apply permanently replaces the image, Keep original dismisses the suggestions and discards edits, and Cancel leaves the review pending.

OCR can miss small, split or distorted text. Review every image before sharing. If OCR is unavailable, use manual boxes. Report titles, notes, typing instructions and descriptions are checked for patterns, but you must edit sensitive text yourself. Saving with pending scans or possible matches prompts for confirmation. Building from source requires the Windows 10 or 11 SDK for Windows.winmd.

## Cover private information

Pause or stop recording, select a step and click **Redact screenshot**. Drag over each private area with a little extra margin. Use **Actual size** to zoom in, scroll to inspect details, or **Undo** to remove the last box. Edit the step title if it names a private document. **Cancel** discards pending edits.

**Apply permanently** replaces the screenshot in the current session. Black boxes become opaque pixels in both HTML and ZIP reports. Review comments and other steps separately. Save the edited report again. Previously exported files are unchanged.

## Install and update

Shortcuts are created on the desktop and Start menu. To uninstall, close the app and remove those shortcuts and the folder:  
`%LOCALAPPDATA%\Dowe Technologies\Steps Recorder`.  
This includes preferences and previous versions.

The app checks [GitHub Releases](https://github.com/mrjohndowe/stepsRecorder/releases/latest) on startup and when you click Updates. No updates.txt is required. It verifies the installer against the GitHub SHA-256 digest and release version, then asks before restarting. No recordings are uploaded. Install the new setup once to enable this feed on 1.0.0.0 installations.

## Releases

Each push to main triggers a Windows build and tests. Successful runs publish both executables under a new tag. Commits pushed together share one release. Reruns keep the same version. Keep the workflow run counter intact. Versions start at 1.0.1.0 and roll to 1.1.0.0 at run 60000. Allow Actions to write repository contents.

Download current builds from Releases. The executables in the source tree are starter builds (1.0.0.1). For local testing run build.ps1 from Windows PowerShell. Run dist\StepsRecorder.exe separately with --test and --test-install using Start-Process -Wait -PassThru. Exit code zero indicates success.
