# THE LAST LIFT — Asset Credits

Everything in this project was built for it. Third-party open assets are
listed below with their sources and licenses.

## Font

| Asset | Source | License |
|---|---|---|
| Noto Sans Devanagari | [google/fonts — ofl/notosansdevanagari](https://github.com/google/fonts/tree/main/ofl/notosansdevanagari) | SIL Open Font License 1.1 |

## Photoreal 3D props (`Assets/Resources/Models/*.bytes`)

Loaded at runtime by the project's own `GLBLoader` (no Unity packages used).

| Props | Source | License |
|---|---|---|
| sofa, armchair, side_table, vase, desk, drawer, crate, cake, boombox, radio, secam (security camera), fire_alarm, extinguisher, generator, cone (wet-floor sign), chemset (chemistry set), cassette (cassette player), helmet (damaged helmet) | Poly Haven scans, downloaded from [Un96/home-3d-models](https://github.com/Un96/home-3d-models) | CC0 (per Poly Haven / repo statement) |
| TrafficCone, DamagedHelmet | [KhronosGroup/glTF-Sample-Assets](https://github.com/KhronosGroup/glTF-Sample-Assets) | See per-model license in that repository (CC-BY / CC0) |

Models are stored as `.bytes` (Unity `TextAsset`) because Unity does not
import `.glb` directly. Geometry is mirrored into Unity's left-handed space at
load time (negated X, reversed winding).

## Textures (`Assets/Resources/Textures/*.jpg`)

| Texture | Source | License |
|---|---|---|
| hardwood2_diffuse (+ height map) | [mrdoob/three.js — examples/textures](https://github.com/mrdoob/three.js/tree/master/examples/textures) | MIT (three.js repository) |
| plaster_wall, ceiling_tile, wood_door, painted_metal, hall_floor, rubber_floor, fabric, wallpaper, carpet, brushed_steel, basement_concrete | Original AI-generated artwork made for this project | Project original |

All textures are authored at 4096-class resolution; the Android import
override caps them at 2048 for the target device (OPPO A16), while desktop
builds keep the full 4K.

## Audio

All 35 clips in `Assets/Resources/Audio/` are procedurally synthesized for
this project (`tools/make_audio.py`) — original works, no third-party samples.

## Full photoreal library (`PhotoLibrary/`, ≈6.4 GB, outside Assets/)

The project ships a complete open-licensed asset library — see
`PhotoLibrary/README.md` for the full table. Sources: **Poly Haven** (510
CC0 scans via Un96/home-3d-models), **BabylonJS/Assets**, **Khronos
glTF-Sample-Assets** (127 models), **three.js examples** (MIT), **PBR.ONE**
HDRI environments, **CC0 texture libraries** (DevTextures, CC0TexturesUtils,
ambientCG set, 2K PBR pack), **pmndrs/drei-assets** HDRIs, plus six
project-generated 8192² texture files. It is not imported by Unity; the game
streams a curated subset through `GLBLoader`.

## Engine

- Unity 6 LTS (6000.0.58f2) + Universal Render Pipeline — Unity Editor terms apply to the built game.

## Character statue — Doraemon (`Assets/Resources/Models/doraemon.bytes`)

| Asset | Source | License |
|---|---|---|
| Doraemon3D model | [Sketchfab — Doraemon by satriek](https://sketchfab.com/3d-models/doraemon-b11372b0c29a4ef4b9691180d05870ec) (via [unbroken10/Doraemon](https://github.com/unbroken10/Doraemon)) | CC-BY-4.0 |

This work is based on "Doraemon" (https://sketchfab.com/3d-models/doraemon-b11372b0c29a4ef4b9691180d05870ec) by satriek (https://sketchfab.com/satriek) licensed under CC-BY-4.0 (http://creativecommons.org/licenses/by/4.0/).

The Nobita statue is built procedurally from code (no third-party asset).

## Doraemon Neighborhood (lake, house, street, store)

- **Barramundi fish model** — `BarramundiFish.glb` from the Khronos glTF-Sample-Assets
  repository (public domain / Khronos license; no attribution required, credited here
  out of honesty). https://github.com/KhronosGroup/glTF-Sample-Assets
- **Grass tufts** (`grass_medium_01`, `grass_bermuda_01`) and **bush**
  (`wild_rooibos_bush`) — Poly Haven models, CC0. https://polyhaven.com
- **Trees** (`tree1`–`tree3`) and **street/asphalt, valley grass, water foam** textures
  — Babylon.js example assets, Apache License 2.0. https://github.com/BabylonJS/Babylon.js
- **Sky panorama** (`kloppenheim_06_puresky_4k.hdr`) — Poly Haven HDRI, CC0.
  https://polyhaven.com/a/kloppenheim_06_puresky
- Layout researched from the Doraemon wiki neighborhood map (Nobita's house, the
  vacant lot with concrete pipes, the general store, the riverbank fishing spot);
  house, store, street and lake geometry built in code for this game.
