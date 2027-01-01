#!/bin/bash
# APEX Unity container entrypoint — the Phoenix-exact licence win.
#
# Activates a Personal seat via Unity's own licensing client BEFORE the
# editor starts (the editor alone asks for com.unity.editor.headless and
# gives up with 0 entitlements on a bare account), then execs unity-editor
# with all given arguments.
#
# Secrets (UNITY_EMAIL/UNITY_PASSWORD) are passed as env vars and NEVER
# echoed. Only the argument list (method names, paths, run number) is printed.
set -e

LIC_CLIENT=/opt/unity/Editor/Data/Resources/Licensing/Client/Unity.Licensing.Client

if [ ! -x "$LIC_CLIENT" ]; then
  echo "APEX-ENTRYPOINT: FATAL: licensing client not found at $LIC_CLIENT"
  ls /opt/unity/Editor/Data/Resources/Licensing/Client/ || true
  exit 3
fi

echo "APEX-ENTRYPOINT: seats before activation:"
"$LIC_CLIENT" --show-seats --username "$UNITY_EMAIL" --password "$UNITY_PASSWORD" || true

echo "APEX-ENTRYPOINT: activating Personal seat..."
"$LIC_CLIENT" --activate-all --include-personal --username "$UNITY_EMAIL" --password "$UNITY_PASSWORD"
"$LIC_CLIENT" --activate-ulf --username "$UNITY_EMAIL" --password "$UNITY_PASSWORD"

echo "APEX-ENTRYPOINT: entitlements after activation:"
"$LIC_CLIENT" --showEntitlements || true

echo "APEX-ENTRYPOINT: starting editor."
exec /opt/unity/Editor/unity-editor "$@"
