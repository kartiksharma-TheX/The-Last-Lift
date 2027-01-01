#!/bin/bash
# Probe Docker Hub for a unityci/editor image tag for $UNITY_VERSION.
# Usage: ci_probe_image.sh <platform> [<platform> ...]   e.g. base android
# Prints "IMAGE=<tag>" to stdout (append to $GITHUB_ENV); diagnostics to stderr.
# Exits 4 if no candidate tag exists.
set -e

UNITY_VERSION="${UNITY_VERSION:?ci_probe_image: set UNITY_VERSION first}"
if [ "$#" -lt 1 ]; then
  echo "ci_probe_image: usage: $0 <platform> [<platform> ...]" >&2
  exit 4
fi

FOUND=""
TRIED=""
for platform in "$@"; do
  for tag in \
    "unityci/editor:ubuntu-${UNITY_VERSION}-${platform}-4" \
    "unityci/editor:ubuntu-${UNITY_VERSION}-${platform}-3" \
    "unityci/editor:${UNITY_VERSION}-${platform}-4" \
    "unityci/editor:${UNITY_VERSION}-${platform}-3" ; do
    TRIED="$TRIED $tag"
    echo "probing $tag ..." >&2
    if docker manifest inspect "$tag" > /dev/null 2>&1; then
      FOUND="$tag"
      break 2
    fi
  done
done

if [ -z "$FOUND" ]; then
  echo "APEX-PROBE: FATAL: no unityci/editor image for Unity ${UNITY_VERSION}. Tried:${TRIED}" >&2
  exit 4
fi
echo "APEX-PROBE: using $FOUND" >&2
echo "IMAGE=$FOUND"
