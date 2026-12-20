# PROGRESS MANIFEST — THE LAST LIFT

Machine-readable progress record so development continues across sessions without
losing work or re-litigating decisions.

**Engine decision:** Unity 6 LTS (6000.0.58f2) + URP — chosen by the owner over the
original Godot brief. Studio standard stack.
**Last updated:** session 1.

---

## Phase status

| Phase | Scope | Status |
|---|---|---|
| 1 | Lift, player movement, mobile controls, flashlight, camera modes | **Generated** (not compiled) |
| 2 | Materials, lighting, sound, interactive lift mechanics | **Generated** (not compiled) |
| 3 | Floor 52, Apartment 5204, electrical puzzles, Evelyn, verification | **Partial** — landing + verification done; apartment interior and puzzles not built |
| 4 | The Occupant, AI, Horror Director | **Generated** — AI present, not yet integrated into chapter scripting |
| 5 | Chapters 1–10, characters, puzzles, five endings | **Not started** |
| 6 | Localisation, saves, presets, accessibility, testing, optimisation | **Partial** — loc/save/presets done; accessibility and perf testing not run |
| 7 | Android APK + Windows builds | **Not run** — CI workflow written, never executed |

---

## File inventory (delivered, session 1)

### Core — `Assets/Scripts/Core/`
- `GameBootstrap.cs` — the single scene component; builds the world at runtime
- `GameManager.cs` — state machine, chapter, autosave, flags
- `GameSettings.cs` — 6 quality presets, camera mode, audio, accessibility
- `SaveSystem.cs` — atomic JSON save, 3 slots
- `Loc.cs` — CSV localisation, EN + HI, subtitle modes
- `TextureKit.cs` — 7 procedural PBR generators + normal-from-height
- `MaterialKit.cs` — cached URP/Lit material factory
- `MeshKit.cs` — box, room shell, plane, panel, cylinder, spawn helpers

### Player — `Assets/Scripts/Player/`
- `PlayerRig.cs`, `FirstPersonController.cs`, `PlayerInput.cs`
- `FlashlightController.cs`, `Interactor.cs` (+ `IInteractable`)

### Camera — `Assets/Scripts/Camera/`
- `CameraModeController.cs`, `CameraShake.cs`

### World — `Assets/Scripts/World/`
- `ElevatorController.cs`, `ElevatorDoor.cs`, `ElevatorPanel.cs`
- `FloorIndicator.cs`, `MirrorSurface.cs`, `FloorBuilder.cs`, `WorldBuilder.cs`

### Horror — `Assets/Scripts/Horror/`
- `HorrorDirector.cs` — fear 0–100, adaptive cadence, 8 category effect handlers
- `ParanormalEventLibrary.cs` — **50 authored events**, all routed to a live effect

### AI — `Assets/Scripts/AI/`
- `OccupantAI.cs` — 12 states, sight/hearing/memory, fake retreat, fair recovery

### Gameplay — `Assets/Scripts/Gameplay/`
- `PassengerVerification.cs` — 4 encounters, 10 signals, accept/reject consequences

### UI — `Assets/Scripts/UI/`
- `HUD.cs`, `TouchButton.cs`, `VirtualJoystick.cs`, `FontKit.cs`

### Audio — `Assets/Scripts/Audio/`
- `AudioDirector.cs` — pooled 3D one-shots, music/ambient fades

### Editor — `Assets/Editor/`
- `ProjectSetup.cs` — URP assets, Boot scene, Android/Windows player settings
- `CIBuild.cs` — `LastLift.EditorTools.CIBuild.BuildAndroidApk` / `BuildAndroidBundle` / `BuildWindows64`

### Assets
- `Assets/Resources/Audio/*.wav` — 35 clips, 2.68 MB, seed 20291017
- `Assets/Resources/Localization/strings.csv` — 39 keys, EN + Devanagari HI
- `tools/make_audio.py` — regenerates the entire audio library

### CI
- `.github/workflows/activation.yml`, `android.yml`, `windows.yml`, `validate.yml`

---

## Known gaps — be honest about these

1. **Never compiled.** No Unity editor exists in the generating environment. The
   first compile happens in GitHub Actions. Expect to fix errors there.
2. **Devanagari font not bundled.** Drop `NotoSansDevanagari.ttf` into
   `Assets/Resources/Fonts/` — Hindi is boxes until then.
3. **No voice acting.** Subtitles only.
4. **Chapters 1–10 and the five endings are not built.** Data hooks
   (`SaveData.collectedIdentities`, `flags`, `acceptedPassengers`) exist.
5. **Apartment 5204 interior does not exist.** The landing is a dressed corridor.
6. **AI is not wired into chapter scripting** — it activates on a bad verification
   decision only.
7. **No occlusion culling bake, no LOD groups, no Addressables yet.** All three are
   required before the campaign grows past one floor.
8. **APK size unmeasured.** No build has run.

---

## Next session, in order

1. Read the first GitHub Actions log and fix every compile error.
2. Bundle the Devanagari font.
3. Build Apartment 5204 interior + the electrical puzzle (Phase 3 completion).
4. Wire `OccupantAI` into a chapter controller with scripted spawn/despawn.
5. Add LOD groups and an occlusion bake to `FloorBuilder`.
6. Split floor content into Addressables groups, one catalog per chapter.
7. Accessibility pass: subtitle size, colourblind-safe prompts, reduce-motion audit.
