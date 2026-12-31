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
LIC_CLIENT="${UNITY_LIC_CLIENT:-/opt/unity/Editor/Data/Resources/Licensing/Client/Unity.Licensing.Client}"

# Activate a Personal licence from the account credentials using the licensing
# client itself. The editor only asks the server for a *headless* entitlement,
# which an account without an assigned seat no longer gets; --activate-all with
# --include-personal mints the Unity_lic.ulf for this machine instead, and that
# file is what the editor then reads.
if [ -z "${UNITY_LICENSE:-}" ] && [ -n "${UNITY_EMAIL:-}" ] && [ -n "${UNITY_PASSWORD:-}" ]; then
  if [ -x "$LIC_CLIENT" ]; then
    echo "[ci] licensing client: $("$LIC_CLIENT" --version 2>&1 | head -1)"
    echo "[ci] --- seats on this account ---"
    "$LIC_CLIENT" --show-seats --username "$UNITY_EMAIL" --password "$UNITY_PASSWORD" 2>&1 | tail -25 || true
    echo "[ci] --- activate-all --include-personal ---"
    "$LIC_CLIENT" --activate-all --include-personal --username "$UNITY_EMAIL" --password "$UNITY_PASSWORD" --debug 2>&1 | tail -40 || true
    echo "[ci] --- activate-ulf ---"
    "$LIC_CLIENT" --activate-ulf --username "$UNITY_EMAIL" --password "$UNITY_PASSWORD" --debug 2>&1 | tail -40 || true
    echo "[ci] --- entitlements now ---"
    "$LIC_CLIENT" --showEntitlements 2>&1 | tail -40 || true
    echo "[ci] --- licence files ---"
    find "$HOME/.local/share/unity3d" -name '*.ulf' -o -name '*.xml' 2>/dev/null | head
  else
    echo "[ci] licensing client not found at $LIC_CLIENT"
  fi
fi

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
