#!/usr/bin/env bash
# Runs inside the Unity editor container.
#
# Supports both licence modes:
#   UNITY_LICENSE  - contents of a Unity_lic.ulf file (works headless, recommended)
#   UNITY_EMAIL + UNITY_PASSWORD - username/password activation (needs an active
#                                  seat on the account; Unity returns zero
#                                  entitlements otherwise)
set -u

LIC_DIR="$HOME/.local/share/unity3d/Unity"
PROJECT_PATH="${PROJECT_PATH:-/project}"
LOG_PATH="${LOG_PATH:-/project/build/unity.log}"
METHOD="${BUILD_METHOD:-PhoenixDynasty.EditorTools.CIBuild.BuildAndroidApk}"

LIC_ARGS=()

if [ -n "${UNITY_LICENSE:-}" ]; then
  mkdir -p "$LIC_DIR"
  printf '%s' "$UNITY_LICENSE" > "$LIC_DIR/Unity_lic.ulf"
  echo "[ci] licence mode: UNITY_LICENSE file ($(wc -c < "$LIC_DIR/Unity_lic.ulf") bytes)"
elif [ -n "${UNITY_EMAIL:-}" ] && [ -n "${UNITY_PASSWORD:-}" ]; then
  echo "[ci] licence mode: UNITY_EMAIL / UNITY_PASSWORD"
  LIC_ARGS=(-username "$UNITY_EMAIL" -password "$UNITY_PASSWORD")
else
  echo "[ci] no Unity credentials provided (UNITY_LICENSE or UNITY_EMAIL/UNITY_PASSWORD)"
  exit 3
fi

mkdir -p "$(dirname "$LOG_PATH")"

unity-editor \
  -batchmode \
  -nographics \
  -quit \
  "${LIC_ARGS[@]}" \
  -projectPath "$PROJECT_PATH" \
  -executeMethod "$METHOD" \
  -logFile "$LOG_PATH"

exit $?
