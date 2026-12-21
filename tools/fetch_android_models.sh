#!/usr/bin/env bash
# Fetch the510 Poly Haven CC0 photoreal GLBs into Assets/Resources/Models.
# Runs ON THE CI RUNNER before the Unity build — big binaries never live in
# git (turn-end pruning wipes large untracked files from the sandbox, and a
# multi-GB push is undesirable). Existing short-name models are kept; GLB
# duplicates (same bytes) are skipped; category prefix resolves name clashes.
set -euo pipefail
cd "$(dirname "$0")/.."

DB=$(gh api repos/Un96/home-3d-models --jq .default_branch)
DB2=$(gh api repos/KhronosGroup/glTF-Sample-Assets --jq .default_branch)
TMP=$(mktemp -d)
echo "fetching Un96/home-3d-models [$DB] ..."
curl -sL --max-time 2400 -o "$TMP/un96.tgz" \
  "https://codeload.github.com/Un96/home-3d-models/tar.gz/refs/heads/$DB"
mkdir -p "$TMP/ext"
tar -xzf "$TMP/un96.tgz" -C "$TMP/ext" \
  --wildcards --no-anchored '*.glb' --strip-components=2
echo "fetching KhronosGroup/glTF-Sample-Assets [$DB2] ..."
curl -sL --max-time 2400 -o "$TMP/khronos.tgz" \
  "https://codeload.github.com/KhronosGroup/glTF-Sample-Assets/tar.gz/refs/heads/$DB2"
tar -xzf "$TMP/khronos.tgz" -C "$TMP/ext" \
  --wildcards '*/glTF-Binary/*.glb' --strip-components=3
echo "glb files staged: $(find "$TMP/ext" -name '*.glb' | wc -l)"

python3 - "$TMP/ext" <<'PYEOF'
import os, sys, shutil, hashlib, glob, uuid
SRC, DST = sys.argv[1], "Assets/Resources/Models"
os.makedirs(DST, exist_ok=True)

def sha(p):
    h = hashlib.sha256()
    with open(p, "rb") as f:
        for c in iter(lambda: f.read(1 << 20), b""):
            h.update(c)
    return h.hexdigest()

existing = {sha(p) for p in glob.glob(DST + "/*.bytes")}
names = {os.path.basename(p) for p in glob.glob(DST + "/*.bytes")}
added = 0
for g in sorted(glob.glob(SRC + "/**/*.glb", recursive=True)):
    if sha(g) in existing:
        continue
    base = os.path.splitext(os.path.basename(g))[0]
    name = base
    if name + ".bytes" in names:
        cat = os.path.basename(os.path.dirname(g))
        name = f"{cat}_{base}"
        if name + ".bytes" in names:
            name = f"{cat}_{base}_{added}"
    shutil.copy2(g, os.path.join(DST, name + ".bytes"))
    names.add(name + ".bytes")
    added += 1

TPL = ("fileFormatVersion: 2\nguid: {g}\nTextScriptImporter:\n"
       "  externalObjects: {{}}\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n")
m = 0
for p in glob.glob(DST + "/*.bytes"):
    if not os.path.exists(p + ".meta"):
        with open(p + ".meta", "w") as f:
            f.write(TPL.format(g=uuid.uuid4().hex))
        m += 1

total = sum(os.path.getsize(p) for p in glob.glob(DST + "/*.bytes"))
print(f"Resources/Models: {len(glob.glob(DST + '/*.bytes'))} files, "
      f"{total // 1048576} MB (+{added} this run, +{m} metas)")
PYEOF

rm -rf "$TMP"
