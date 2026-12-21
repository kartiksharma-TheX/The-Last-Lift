#!/usr/bin/env bash
# Re-fetch the entire PhotoLibrary (≈6.4 GB) from GitHub.
# Usage:  bash tools/fetch_photolibrary.sh
# Only github.com / codeload.github.com / api.github.com are required.
set -e
PL="$(cd "$(dirname "$0")/.." && pwd)/PhotoLibrary"
mkdir -p "$PL"
cd /tmp

fetch() { # repo dest [pattern...]
  local repo="$1" dest="$2"; shift 2
  local br; br=$(gh api "repos/$repo" --jq .default_branch)
  echo "→ $repo [$br]"
  curl -sL --max-time 2400 -o pkg.tgz "https://codeload.github.com/$repo/tar.gz/refs/heads/$br"
  mkdir -p "$dest"
  if [ $# -gt 0 ]; then
    tar -xzf pkg.tgz -C "$dest" --wildcards "$@" --strip-components=1 2>/dev/null || true
  else
    tar -xzf pkg.tgz -C "$dest" --strip-components=1 2>/dev/null || true
  fi
  rm -f pkg.tgz
}

fetch "Un96/home-3d-models"                 "$PL/polyhaven-models"   --no-anchored '*.glb'
fetch "KhronosGroup/glTF-Sample-Assets"     "$PL/khronos-models"     '*/glTF-Binary/*.glb'
fetch "BabylonJS/Assets"                    "$PL/babylon-assets"
fetch "Gl1ch5/assets-for-ai-agents"         "$PL/texture-pack-2k"
fetch "struffel/PBR.ONE"                    "$PL/pbrone-hdri"
fetch "Nolram12345/DevTextures"             "$PL/cc0-devtextures"   # branch: public-release
fetch "keijiro/CC0TexturesUtils"            "$PL/cc0-utils"
fetch "fabien-michel/sweethome3d-textures-ambientcg" "$PL/ambientcg-sweethome"
fetch "pmndrs/drei-assets"                  "$PL/drei-hdri"          --no-anchored '*.hdr' '*.exr'

# three.js: keep only examples/textures + examples/models
BR=$(gh api repos/mrdoob/three.js --jq .default_branch)
curl -sL --max-time 2400 -o three.tgz "https://codeload.github.com/mrdoob/three.js/tar.gz/refs/heads/$BR"
mkdir -p "$PL/threejs-examples"
tar -xzf three.tgz -C "$PL/threejs-examples" --wildcards \
  '*/examples/textures/*' '*/examples/models/*' --strip-components=2 2>/dev/null || true
rm -f three.tgz

# 8K hero textures (generated from Assets/Resources/Textures)
mkdir -p "$PL/textures-8k"
python3 -m pip install --quiet pillow 2>/dev/null || true
python3 - <<'PY'
from PIL import Image
import os, glob
os.makedirs("PhotoLibrary/textures-8k", exist_ok=True)
for src in glob.glob("Assets/Resources/Textures/*.jpg"):
    name = os.path.splitext(os.path.basename(src))[0]
    if name.endswith("_h"): continue
    out = f"PhotoLibrary/textures-8k/{name}_8K.jpg"
    if os.path.exists(out): continue
    im = Image.open(src).convert("RGB").resize((8192, 8192), Image.LANCZOS)
    im.save(out, "JPEG", quality=86, optimize=True, progressive=True)
    print(name, "->8K")
PY

echo "DONE: $(find "$PL" -type f | wc -l) files, $(du -sh "$PL" | cut -f1)"
