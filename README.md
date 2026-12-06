# EXAM STUDIO — Android APK · Windows EXE

Two thin native shells around the **EXAM STUDIO** web app
(`https://exam-prep-studio.ai-trak-tray.workers.dev`). The apps load the live site, so a web update shows up in
the apps immediately — no store update needed.

| App | File | Package / runtime |
| --- | --- | --- |
| Android | `EXAM_STUDIO.apk` | `dev.tray.examstudio` · minSdk 24 / targetSdk 34 |
| Windows | `EXAM_STUDIO.exe` | single executable, double-click, no install (Win 10/11 x64) |

Latest builds:

- APK → https://github.com/TRAY0328/exam-studio-apps/releases/latest/download/EXAM_STUDIO.apk
- EXE → https://github.com/TRAY0328/exam-studio-apps/releases/latest/download/EXAM_STUDIO.exe

## Android build

Built with the **Android SDK alone** — no Gradle, no AndroidX (APK ≈ 45 KB).

```
android/
  AndroidManifest.xml                           package, permissions, theme
  java/dev/tray/examstudio/MainActivity.java    WebView shell (fullscreen video, downloads, back)
  res/values/                                   colors, theme, app name
  build_apk.sh                                  aapt2 → javac → d8 → zipalign → apksigner
```

Icons are generated right before the build by `tools/gen_icons.py` (`res/mipmap-*`).

Behaviour: internet, sound without a user gesture, fullscreen web video, Android back mapped to web history,
same-site links stay in the app while external links open in the browser, downloads go to the Download folder,
a self-retry screen when offline, and "press once more to exit" when closing.

Local build:

```bash
export ANDROID_SDK_ROOT=~/Android/Sdk        # android-34 + build-tools 34.0.0
bash android/build_apk.sh                    # → android/build/EXAM_STUDIO.apk
```

## Windows build

.NET 8 WinForms + **Edge WebView2** (preinstalled on Windows 10/11), single-file, self-contained.

```
windows/
  ExamStudio.csproj   net8.0-windows, self-contained, single file, win-x64
  Program.cs          one window + WebView2, fullscreen video, new windows/external links, save dialog
  build_exe.ps1       dotnet publish wrapper
```

`windows/app.ico` is produced by the same `tools/gen_icons.py`.

Local build (Windows or any machine with the .NET 8 SDK):

```powershell
cd windows
dotnet publish ExamStudio.csproj -c Release -o ..\dist   # → dist\EXAM_STUDIO.exe
```

Shortcuts: `F5`/`Ctrl+R` reload, `F11` fullscreen, `Alt+←` (or the mouse back button) back.

## About the signing key

`exam-studio-release.jks` (repository root) is a **self-signed key used only by this app**
(alias `examstudio`). It is committed on purpose so a rebuilt APK installs over the previous one instead of
failing with a signature mismatch; it is not a store key. If this app ever goes to Google Play, sign it with a new
key instead. Reading the key needs its password, which is documented in the Android build script's default and in
the Korean README — anyone who can read this repository can therefore sign a build that installs over the app, so
treat installs that do not come from this repository's releases with care.

## Icons

One script, `tools/gen_icons.py`, produces the Android launcher icons (legacy + adaptive), the Windows `.ico` and
512/1024 PNGs for docs (needs Pillow). CI runs it before the build.

## License

MIT — Copyright (c) 2026 TRAY. See [`LICENSE`](LICENSE).
