#!/usr/bin/env bash
# Builds the Android APK by running the Unity editor image directly.
#
# Why not the GameCI action? Its logs live inside the action and are not
# downloadable from every environment, which makes failures invisible. Here the
# editor's own log is written into build/unity.log so CI can publish it.
#
# Required env: UNITY_EMAIL, UNITY_PASSWORD
set -u

IMAGE="${UNITY_IMAGE:-unityci/editor:ubuntu-6000.3.30f1-android-4}"
METHOD="${BUILD_METHOD:-PhoenixDynasty.EditorTools.CIBuild.BuildAndroidApk}"

mkdir -p build

if [ -z "${UNITY_LICENSE:-}" ] && { [ -z "${UNITY_EMAIL:-}" ] || [ -z "${UNITY_PASSWORD:-}" ]; }; then
  echo "No Unity credentials: set UNITY_LICENSE, or UNITY_EMAIL + UNITY_PASSWORD" | tee build/unity.log
  exit 1
fi

echo "Pulling $IMAGE ..."
if ! docker pull "$IMAGE"; then
  echo "IMAGE_PULL_FAILED: could not pull $IMAGE" | tee build/unity.log
  exit 1
fi

echo "Running Unity ($METHOD) ..."
docker run --rm \
  -e UNITY_EMAIL \
  -e UNITY_PASSWORD \
  -e UNITY_LICENSE \
  -e BUILD_METHOD="$METHOD" \
  -e BUILD_VERSION_CODE="${BUILD_VERSION_CODE:-1}" \
  -v "$PWD":/project \
  -w /project \
  "$IMAGE" \
  bash /project/tools/unity_entrypoint.sh 2>&1 | tee build/docker-stdout.log

CODE=${PIPESTATUS[0]}
echo "unity container exit code: $CODE"

# the container writes as root; make the outputs readable for later CI steps
if command -v sudo >/dev/null 2>&1; then
  sudo chown -R "$(id -u):$(id -g)" build 2>/dev/null || true
fi

echo "--- build/ ---"
ls -la build || true
exit "$CODE"
