#!/usr/bin/env bash
# Build EXAM_STUDIO.apk with nothing but the Android SDK (no Gradle, no AndroidX).
#
#   ANDROID_SDK_ROOT=/path/to/android-sdk ./build_apk.sh
#
# Needs: android-34 platform, build-tools 34.0.0, a JDK 17 on PATH (javac, keytool).
set -euo pipefail

cd "$(dirname "$0")"

SDK="${ANDROID_SDK_ROOT:-${ANDROID_HOME:-}}"
if [ -z "$SDK" ]; then
  echo "ANDROID_SDK_ROOT is not set" >&2
  exit 1
fi
BT="$SDK/build-tools/34.0.0"
PLATFORM="$SDK/platforms/android-34/android.jar"
[ -f "$PLATFORM" ] || { echo "missing $PLATFORM" >&2; exit 1; }

VERSION_CODE="${VERSION_CODE:-3}"
VERSION_NAME="${VERSION_NAME:-2.1.0}"
KS="${KEYSTORE:-signing/exam-studio-release.jks}"
# CI keeps the key at the repository root; local checkouts keep it under android/signing/.
if [ ! -f "$KS" ] && [ -f "../exam-studio-release.jks" ]; then KS="../exam-studio-release.jks"; fi
KS_PASS="${KEYSTORE_PASSWORD:-examstudio2026}"
KEY_ALIAS="${KEY_ALIAS:-examstudio}"

OUT=build
rm -rf "$OUT"
mkdir -p "$OUT/res" "$OUT/classes" "$OUT/dex" "$OUT/rjava" "$OUT/apk"

echo "==> aapt2 compile"
"$BT/aapt2" compile --dir res -o "$OUT/res/resources.zip"

echo "==> aapt2 link"
"$BT/aapt2" link \
  -o "$OUT/apk/unsigned.apk" \
  -I "$PLATFORM" \
  --manifest AndroidManifest.xml \
  --min-sdk-version 24 \
  --target-sdk-version 34 \
  --replace-version \
  --version-code "$VERSION_CODE" \
  --version-name "$VERSION_NAME" \
  --java "$OUT/rjava" \
  --auto-add-overlay \
  "$OUT/res/resources.zip"

echo "==> javac"
javac -nowarn -source 8 -target 8 -encoding UTF-8 \
  -bootclasspath "$PLATFORM" \
  -d "$OUT/classes" \
  $(find java "$OUT/rjava" -name '*.java')

echo "==> d8"
"$BT/d8" --lib "$PLATFORM" --min-api 24 --release --output "$OUT/dex" \
  $(find "$OUT/classes" -name '*.class')

echo "==> package classes.dex"
python3 - "$OUT/apk/unsigned.apk" "$OUT/dex/classes.dex" <<'PY'
import shutil, sys, zipfile
apk, dex = sys.argv[1], sys.argv[2]
shutil.copyfile(apk, apk + ".tmp")
with zipfile.ZipFile(apk + ".tmp", "a", zipfile.ZIP_DEFLATED) as z:
    z.write(dex, "classes.dex")
shutil.move(apk + ".tmp", apk)
print("   classes.dex:", sum(1 for _ in zipfile.ZipFile(apk).namelist()), "entries total")
PY

echo "==> zipalign"
"$BT/zipalign" -f -p 4 "$OUT/apk/unsigned.apk" "$OUT/apk/aligned.apk"

echo "==> keystore"
if [ ! -f "$KS" ]; then
  mkdir -p "$(dirname "$KS")"
  keytool -genkeypair -v -keystore "$KS" -alias "$KEY_ALIAS" \
    -keyalg RSA -keysize 2048 -validity 10950 \
    -storepass "$KS_PASS" -keypass "$KS_PASS" \
    -dname "CN=EXAM STUDIO, OU=TRAY, O=TRAY, L=Daejeon, C=KR" >/dev/null
  echo "   generated $KS"
fi

echo "==> apksigner"
"$BT/apksigner" sign \
  --ks "$KS" --ks-pass "pass:$KS_PASS" --key-pass "pass:$KS_PASS" \
  --v1-signing-enabled true --v2-signing-enabled true --v3-signing-enabled true \
  --out "$OUT/EXAM_STUDIO.apk" "$OUT/apk/aligned.apk"

"$BT/apksigner" verify --print-certs "$OUT/EXAM_STUDIO.apk" | head -5
echo "==> badging"
"$BT/aapt2" dump badging "$OUT/EXAM_STUDIO.apk" | grep -E "^(package|application-label|sdkVersion|targetSdkVersion|launchable-activity)"
ls -lh "$OUT/EXAM_STUDIO.apk"
