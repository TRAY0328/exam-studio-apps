# EXAM STUDIO — Android APK · Windows EXE

[English (README.md)](README.md) · **한국어**

`https://exam-prep-studio.ai-trak-tray.workers.dev` 를 그대로 감싼 네이티브 앱 셸 두 가지입니다.
웹 앱이 업데이트되면 앱도 자동으로 최신 내용을 보여 줍니다(별도 스토어 업데이트 불필요).

| 앱 | 파일 | 패키지 / 실행 |
| --- | --- | --- |
| Android | `EXAM_STUDIO.apk` | `dev.tray.examstudio` · minSdk 24 / targetSdk 34 |
| Windows | `EXAM_STUDIO.exe` | 단일 실행 파일, 설치 없이 더블클릭 (Win 10/11 x64) |

가장 최근 빌드(다운로드):

- APK → https://github.com/TRAY0328/exam-studio-apps/releases/latest/download/EXAM_STUDIO.apk
- EXE → https://github.com/TRAY0328/exam-studio-apps/releases/latest/download/EXAM_STUDIO.exe

## Android 쪽 구성

Gradle·AndroidX 없이 **Android SDK 만으로 빌드**합니다(APK 약 45KB).

```
android/
  AndroidManifest.xml                  패키지·권한·테마
  java/dev/tray/examstudio/MainActivity.java   WebView 셸 (전체화면 영상, 다운로드, 뒤로가기)
  res/values/                          색·테마·앱 이름
  build_apk.sh                         aapt2 → javac → d8 → zipalign → apksigner
```

아이콘은 `tools/gen_icons.py` 로 빌드 직전에 생성합니다(`res/mipmap-*`).

지원 기능: 인터넷, 사운드(사용자 제스처 없이 재생), 웹 전체화면 영상, 안드로이드 뒤로가기(웹 히스토리),
같은 사이트는 앱 안에서 / 외부 링크는 기본 브라우저로, 파일 다운로드는 다운로드 폴더로,
오프라인일 때 자체 재시도 화면, 앱을 닫을 때 "한 번 더 누르면 종료".

로컬 빌드:

```bash
export ANDROID_SDK_ROOT=~/Android/Sdk        # android-34 + build-tools 34.0.0
bash android/build_apk.sh                    # → android/build/EXAM_STUDIO.apk
```

## Windows 쪽 구성

.NET 8 WinForms + **Edge WebView2** (Windows 10/11 기본 탑재) 단일 파일 앱.

```
windows/
  ExamStudio.csproj   net8.0-windows, self-contained, single file, win-x64
  Program.cs          창 하나 + WebView2, 전체화면 영상, 새 창/외부 링크, 다운로드 저장 대화상자
  build_exe.ps1       dotnet publish 래퍼
```

`windows/app.ico` 도 `tools/gen_icons.py` 가 만듭니다.

로컬 빌드 (Windows 또는 .NET 8 SDK가 있는 곳):

```powershell
cd windows
dotnet publish ExamStudio.csproj -c Release -o ..\dist   # → dist\EXAM_STUDIO.exe
```

단축키: `F5`/`Ctrl+R` 새로고침, `F11` 전체화면, `Alt+←`(또는 마우스 뒤로 버튼) 뒤로.

## 서명 키에 대해

`exam-studio-release.jks` (저장소 루트) 는 이 앱 전용 **자체 서명 키**입니다
(alias `examstudio`, 비밀번호 `examstudio2026`). 스토어 배포용이 아니라
"같은 키로 다시 빌드한 APK가 기존 설치 위에 덮어 설치되게" 하려고 저장소에 함께 둡니다.
나중에 Play 스토어에 올릴 계획이 생기면 이 키는 쓰지 말고 새 키로 다시 서명하세요.

## 아이콘

`tools/gen_icons.py` 하나로 안드로이드 런처(레거시 + 어댑티브), Windows `.ico`,
문서용 512/1024 PNG를 모두 만듭니다. (Pillow 필요) — CI에서 빌드 전에 자동 실행됩니다.

## 라이선스

MIT · Copyright (c) 2026 TRAY. [`LICENSE`](LICENSE)
