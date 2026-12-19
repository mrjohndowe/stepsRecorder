# Dowe Steps Recorder for Android

Native Android companion to the Windows application. Android 11 (API 30) or newer, Java 17 and SDK 35.

## Build
Open this folder in Android Studio and run the app, or use Gradle 8.13:
```powershell
$env:ANDROID_HOME="$env:LOCALAPPDATA\Android\Sdk"
gradle assembleDebug
```

APK: app/build/outputs/apk/debug/app-debug.apk.

## Record
1. Enable Dowe Steps Recorder in Android Accessibility settings and allow notifications.
2. Start a new recording, enter a title and optional description. Recording does not start automatically.
3. Use another app. Accessible tap, long-press and scroll events are recorded with screenshots, at most one per 1.2 seconds. Some apps and protected surfaces cannot be captured. No keyboard input is collected.
4. Use the persistent recording notification to pause, resume or stop. Recording stops after 100 captured steps.
5. Open a recording in history. Edit step headings, typing instructions and comments, reorder and remove steps, and permanently cover sensitive areas. Review each step before export.
6. Export standalone HTML, a Markdown/HTML ZIP with images, or use Android Print to save PDF.

## Privacy
All recordings stay in private app storage until explicitly exported. No internet permission, analytics or cloud recognition. Bundled ML Kit recognition runs on-device and covers matching lines using common email, phone, card-like and other patterns plus settings entries. OCR can miss private content, especially on split lines or images. Pause before showing secrets and review every screenshot; protected/password events are not captured. The app does not read accessibility node content or typed text. No global touch positions are available in this version.

## Test checklist
- Start requires accessibility and visible notifications; no recording before starting.
- Tap/scroll external apps, pause/resume and stop via notification.
- Check screenshot redactions and manual box persistence; remove/reorder a step.
- Verify export refuses unreviewed steps and HTML/ZIP/PDF open correctly.
- Verify history survives app restart; protected screens do not yield readable protected data.

This initial Android build is independently versioned; the Windows release workflow remains unchanged.

## APK releases
On pushes to main that change Android sources or the Android workflow, CI builds and publishes an independently versioned Android preview as a prerelease named android-vVERSION. The APK is named DoweStepsRecorder-Android.apk. Android releases are never marked Latest so the Windows update feed remains unaffected. Increment versionName and versionCode in app/build.gradle for each new preview. CI does not replace published APKs for the same version. The GitHub Pages site provides the Android download. Debug keys may differ between builds; back up recordings before uninstalling a prior preview. Production signing requires a dedicated persistent signing key.
