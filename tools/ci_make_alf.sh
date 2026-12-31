#!/usr/bin/env bash
# Generates a Unity manual activation request (.alf) inside the editor container.
#
# Why: a Personal licence can be turned into a Unity_lic.ulf WITHOUT a physical
# computer, by uploading this .alf at license.unity3d.com/manual from a phone.
# Once the .ulf is pasted into the UNITY_LICENSE secret, the Android build stops
# asking Unity's server for entitlements and runs off the file instead.
#
# -createManualActivationFile does not itself require a licence, so it works even
# when the account currently reports zero entitlements.
set -u

IMAGE="${UNITY_IMAGE:-unityci/editor:ubuntu-6000.3.30f1-android-4}"
mkdir -p build

echo "Pulling $IMAGE ..."
if ! docker pull "$IMAGE"; then
  echo "IMAGE_PULL_FAILED: could not pull $IMAGE" | tee build/alf.log
  exit 10
fi

# The editor writes Unity_v<version>.alf into the working directory.
docker run --rm \
  -v "$PWD":/project \
  -w /project/build \
  "$IMAGE" \
  sh -c 'unity-editor -batchmode -nographics -createManualActivationFile -logFile /project/build/alf.log; echo "EXIT:$?"' \
  || true

echo "--- files produced ---"
ls -la build || true

ALF=$(find build -maxdepth 2 -name '*.alf' | head -1)
if [ -z "$ALF" ]; then
  echo "NO_ALF: the editor did not produce an activation request file."
  echo "That means this Unity version/account combination cannot do manual activation."
  echo "--- last 60 lines of the editor log ---"
  tail -60 build/alf.log 2>/dev/null || echo "(no log)"
  exit 11
fi

echo "ALF_FOUND: $ALF ($(stat -c%s "$ALF") bytes)"
base64 -w0 "$ALF" > build/unity.alf.b64
echo "BASE64_READY: build/unity.alf.b64 ($(stat -c%s build/unity.alf.b64) bytes)"
