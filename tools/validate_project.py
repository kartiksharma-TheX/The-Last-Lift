#!/usr/bin/env python3
"""Static project validation. Runs in CI without Unity: catches the failures that
would otherwise cost a 30-minute build to discover."""
import os, re, sys, json

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
errors, warnings = [], []

def read(p):
    with open(os.path.join(ROOT, p), encoding="utf-8") as f:
        return f.read()

# 1. required files
required = [
    "Packages/manifest.json", "ProjectSettings/ProjectVersion.txt",
    "Assets/Editor/ProjectSetup.cs", "Assets/Editor/CIBuild.cs",
    "Assets/Scripts/Core/GameBootstrap.cs",
    "Assets/Resources/Localization/strings.csv",
]
for r in required:
    if not os.path.exists(os.path.join(ROOT, r)):
        errors.append("missing required file: " + r)

# 2. every namespace/class referenced by the bootstrap exists
cs_files = []
for dirpath, _, names in os.walk(os.path.join(ROOT, "Assets")):
    for n in names:
        if n.endswith(".cs"):
            cs_files.append(os.path.join(dirpath, n))

declared = set()
for f in cs_files:
    src = open(f, encoding="utf-8").read()
    for m in re.finditer(r"\b(?:class|struct|interface|enum)\s+([A-Za-z_][A-Za-z0-9_]*)", src):
        declared.add(m.group(1))

for needed in ["GameBootstrap","GameManager","ElevatorController","HorrorDirector",
               "OccupantAI","PassengerVerification","HUD","AudioDirector","PlayerRig",
               "MaterialKit","MeshKit","TextureKit","SaveSystem","Loc","CIBuild","ProjectSetup"]:
    if needed not in declared:
        errors.append("type not declared anywhere: " + needed)

# 3. brace balance per file (catches truncated generation)
for f in cs_files:
    src = open(f, encoding="utf-8").read()
    if src.count("{") != src.count("}"):
        errors.append("unbalanced braces in %s (%d open / %d close)" % (
            os.path.relpath(f, ROOT), src.count("{"), src.count("}")))

# 4. every audio clip name used in code has a .wav
audio_dir = os.path.join(ROOT, "Assets/Resources/Audio")
clips = {os.path.splitext(n)[0] for n in os.listdir(audio_dir)} if os.path.isdir(audio_dir) else set()
used = set()
for f in cs_files:
    src = open(f, encoding="utf-8").read()
    used |= set(re.findall(r'(?:PlayAt|Play2D|PlayMusic|PlayAmbient|Clip)\(\s*"([a-z0-9_]+)"', src))
missing = sorted(u for u in (used - clips) if not any(c.startswith(u) for c in clips))
for m in missing:
    warnings.append("audio clip referenced but not generated: " + m)

# 5. localisation keys used in code exist in the CSV
keys = set()
csv_path = os.path.join(ROOT, "Assets/Resources/Localization/strings.csv")
if os.path.exists(csv_path):
    for line in open(csv_path, encoding="utf-8"):
        m = re.match(r'"([^"]+)"', line)
        if m: keys.add(m.group(1))
loc_used = set()
for f in cs_files:
    src = open(f, encoding="utf-8").read()
    loc_used |= set(re.findall(r'Loc\.Get(?:Subtitle)?\(\s*"([a-zA-Z0-9_.]+)"', src))
for k in sorted(loc_used - keys):
    errors.append("localisation key used but missing from strings.csv: " + k)

# 6. manifest sanity
try:
    man = json.loads(read("Packages/manifest.json"))
    if "com.unity.render-pipelines.universal" not in man.get("dependencies", {}):
        errors.append("URP package missing from manifest.json")
except Exception as e:
    errors.append("manifest.json is not valid JSON: %s" % e)

print("C# files: %d | types: %d | audio clips: %d | loc keys: %d" %
      (len(cs_files), len(declared), len(clips), len(keys)))
for w in warnings:
    print("WARN  " + w)
for e in errors:
    print("ERROR " + e)

if errors:
    print("\nVALIDATION FAILED: %d error(s)" % len(errors))
    sys.exit(1)
print("\nVALIDATION PASSED")
