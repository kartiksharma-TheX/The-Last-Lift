# APEX: WORLD TOUR — Test Report

## QA process

1. `Tools/validate.py` — repo hygiene without Unity (structure, JSON, C#
   balance, assemblies, CI guardrails). Runs in CI and locally.
2. Unity EditMode tests (`Assets/Tests/EditMode`): save round-trip, rewards
   determinism, nitro math, position tracker, AI tuning ranges.
3. Unity PlayMode tests (`Assets/Tests/PlayMode`): countdown→finish,
   lap validation, elimination flow, garage select/upgrade, pause/resume.
4. Manual checklist per phase (device matrix when hardware available).
5. No "pass" is claimed without an executed run + log reference.

## Runs

| Date (UTC) | Suite | Result | Notes/log |
|---|---|---|---|
| 2027-01-01 | validate.py | PASS — 36/36 | commit `6040041`, local + CI |
| 2027-01-01 | Unity EditMode | PASS | CI run 18 (`53165930867`), `-runTests` green, XML verified by summary step |
| 2027-01-01 | Unity PlayMode | PASS (run 18 claim RETRACTED — see below) | job-level `continue-on-error` masked the result; run 19 XMLs proved 3/4 with 1 unhandled-log failure |
| 2027-01-01 | Unity PlayMode | 3/4 — 1 FAIL (unhandled `TrackPath` validation log) | CI run 19 (`53169543422`); fixed via `LogAssert.Expect` |
| 2027-01-01 | Unity PlayMode | PASS — 4/4 | CI run 20 (`53173337104`), blocking job green, XML verified |
| 2027-01-01 | Unity EditMode | PASS — 17/17 | CI run 20 (`53173337104`), blocking job green, XML verified |
| 2027-01-01 | Unity EditMode | PASS — all green incl. 3 new Tokyo builder tests | CI run 22 (`53179840217`), blocking job green, XML verified |
| 2027-01-01 | Unity PlayMode | PASS — 4/4 | CI run 22 (`53179840217`), blocking job green, XML verified |
| 2027-01-01 | Unity EditMode | PASS — +16 new (8 Tracker, 5 AIRange, 3 Rules) | CI run 25 (`53253176004`), blocking job green under hardened gate (zero-test + CS-error detection) |
| 2027-01-01 | Unity PlayMode | PASS — +1 new 6-car grid end-to-end | CI run 25 (`53253176004`), blocking job green; release `build-25` complete (APK 33MB + Win.zip 34MB) |
| 2027-01-01 | CI gate (#17) | PASS | run 24 proved zero-test XML slipped old gate; gate now fails on `testcasecount=0` + `error CS`, verified by run 25 |
| 2027-01-01 | Unity PlayMode | PASS — +8 new mode-matrix tests, all 13 modes | CI run 27 (`53255785076`): circuit/sprint orders, time-trial best, 2 eliminations, rush bonus+expiry, drift/nitro targets, reward payout; release `build-27` complete (APK 33MB + Win.zip 34MB) |
| 2027-01-01 | Unity EditMode | PASS — +8 new car-body tests | CI run 29 (`53259860857`): 8 original class bodies valid, distinct, tri-budgeted, trim-correct; factory cars drive-ready |
| 2027-01-01 | Vehicle art (#8) | PASS | 8 original bodies incl. NOIR ECLIPSE flagship ship in `build-29` (APK 33MB + Win.zip 34MB); all PlayMode suites green against new factory |
| 2027-01-01 | Unity EditMode | PASS — +6 new roster tests | CI run 31 (`53271850864`): 8 stable vehicles, 14 handling keys x 8 rows, tiers/drift-ladder/EV-curve design rules, shared mapping |
| 2027-01-01 | Unity PlayMode | PASS — +9 new handling/touch tests | CI run 31 (`53271850864`): 0-100/top-speed/braking/drift/nitro/steer per class + full touch chain; release `build-31` complete (APK 33MB + Win.zip 34MB) |
| 2027-01-01 | Handling (#6) | PASS | per-car tune measured in-editor (all 8 hit rated 0-100/top speed); Rb.drag retune; CI data import + roster fallback; touch exit proven |
| 2027-01-01 | Tokyo art (#7) | PASS | road/barriers/tunnel/gantry/skyline build in CI, meshes + colliders asserted by tests, release `build-22` complete |
| 2027-01-01 | Android build | PASS | CI run 18, APK 33 MB, `verify-android` green |
| 2027-01-01 | Windows build | PASS | CI run 18, player + `_Data` green (ships as zip from run 19+) |
| 2027-01-02 | Unity EditMode | PASS — +9 new synth tests | CI run 33 (`53287503469`): 15/15 original clips valid, no clipping/DC, seamless loops, deterministic synthesis, per-car character, tempo math |
| 2027-01-02 | Unity PlayMode | PASS — +5 new audio tests | CI run 33 (`53287503469`): music + countdown/win/lose/drop/chime stings fire, volumes apply, per-car engine/skid/wind/nitro track state; release `build-33` complete (APK 33MB + Win.zip 34MB) |
| 2027-01-02 | Procedural audio (#18) | PASS | race fully audible (music, engines incl. EV, skid, event stings); licensed-clip override slots; garage menu-music entry |
| 2027-01-02 | Unity EditMode | PASS — +4 new free-asset tests | CI run 35 (`53294775720`): 22 CC0 SFX + 2 OFL fonts load, license texts ship, Chakra Petch UI default (regular + bold) |
| 2027-01-02 | Unity PlayMode | PASS — audio real-clip flip | CI run 35 (`53294775720`): countdown/win/lose/lap/reward/horn/pause/ignition/crowd play licensed samples, synth fallback intact, drift whoosh; release `build-35` complete (APK 33MB + Win.zip 34MB) |
| 2027-01-02 | Unity import gate | FAIL→PASS (CS0234) | runs 36-39 failed at import: `Camera.main` in WeatherController resolved to `Apex.Camera`; fixed via `UnityEngine.Camera` + validator `csharp:camera-qualified`; CI now emits Unity errors as check annotations |
| 2027-01-02 | Unity EditMode | PASS — +21 new (#20: 6 TrackBuilder + 5 Weather; #21: 10 Presentation) | CI run 41 (`53300902078`): 8 layouts valid, Tokyo byte-identical, 10 weather presets, FX pools + cine states + fades + minimap |
| 2027-01-02 | Unity PlayMode | PASS — all suites green | CI run 41 (`53300902078`); release `build-41` complete (APK 35MB + Win.zip 37MB) |
| 2027-01-02 | World expansion (#20) | PASS | 8 playable tracks, 10 weather presets, career ch2/ch3, 8 baked scenes; distinct themes, tri budgets |
| 2027-01-02 | Presentation II (#21) | PASS | pooled VFX (smoke/sparks/confetti/skidmarks), nitro flames, intro/win camera orbits, UI fades, minimap |
| 2027-01-02 | Free assets (#19) | PASS | Inspector → Resources → synth resolution; 1GB APK budget gate added to verify-android |
| 2027-01-02 | Unity import gate | FAIL→PASS (CS0426 + CS0051) | runs 43-44 failed at import: `CarModelBuilder.BodySpec` is namespace-level (not nested) + `TrackTextures.Generate` exposed a private delegate type; one-line fixes each; CI emits Unity errors as annotations |
| 2027-01-02 | Unity EditMode | PASS — +5 new ContentBlast tests | CI run 45 (`53314671201`): Kenney meshes resolve + licensed car builds, roster KN mesh keys, detail textures valid/deterministic, materials wired; roster/track counts 8→12 |
| 2027-01-02 | Unity PlayMode | PASS — soundtrack slots + 12-car handling | CI run 45 (`53314671201`): licensed menu loop, boss/garage/victory synth slots, per-track mix; drift ladder incl. KN cars (KN-04 grips at 75); release `build-45` complete (APK 37MB + Win.zip 38MB) |
| 2027-01-02 | Content blast (#27) | PASS | 12 cars (4 Kenney CC0 via mesh override), 12 tracks + career ch4, baked asphalt/ground detail textures, 4 composed synth tracks + CC-BY menu loop |
| 2027-01-02 | Unity EditMode | PASS — +9 new (#30: 7 Nature + 2 trim) | CI run 47 (`53319804101`): sakura structure/determinism, pine/palm bands, foliage textures/materials, Tokyo avenue + petals; spokes/discs/calipers, mirrors/fin/tips; budgets 30 meshes / x40 tris |
| 2027-01-02 | Unity PlayMode | PASS — all suites green (carrier rigs) | CI run 47 (`53319804101`): handling/touch/audio green against split steer/spin wheel rigs; release `build-47` complete (APK 37MB + Win.zip 38MB) |
| 2027-01-02 | Premium nature + detail (#30) | PASS | Tokyo sakura avenue + petal fall, tree v2 everywhere, cutout foliage, bark trunks; showroom car trim; licensed-hunt documented (nothing vendovable) |
| 2027-01-02 | Unity import gate | FAIL→PASS (CS0246 + CS0103) | runs 49-50 failed at import: Volume lives in Core RP (missing asmdef ref) + lost _trauma field and GraphicsSettings using; fixed, refs validator-pinned |
| 2027-01-02 | Unity EditMode | PASS — +7 new PostFx tests | CI run 51 (`53326238171`): URP assets generate/wire/idempotent, boot assign makes URP current, materials ARE URP/Lit, 3-override volumes, theme tuning, mappings, trauma clamp |
| 2027-01-02 | Unity PlayMode | PASS — +3 new post/trauma tests | CI run 51 (`53326238171`): nitro→chroma/bloom, crash→trauma/pulse + decay, win→bloom swell; release `build-51` complete (APK 38MB + Win.zip 39MB) |
| 2027-01-02 | Pipeline rescue + post (#31) | PASS | magenta era ends (URP asset generated pre-build, assigned at boot); per-theme bloom/vignette/chroma, state driver, camera trauma |
| — | Device manual | NOT RUN | no devices attached |

## Coverage map (systems → tests)

- SaveSystem → EditMode `SaveTests` + validator JSON check.
- RewardsCalculator → EditMode `RewardsTests` (deterministic tables).
- NitroSystem → EditMode `NitroMathTests` + PlayMode burn/recharge.
- RacePositionTracker → EditMode `TrackerTests` (grid seed, phantom/sequential/forward-only gates, clean/cut laps, positions, elimination, wrong-way, sprint) + PlayMode laps/anti-cut.
- RaceManager/grid → PlayMode `GridRaceTests` (6-car 6-personality launch, countdown→GO, spread, distinct positions).
- AIDriver tuning → EditMode `AIRangeTests` (all params within fair bounds).
- RaceManager flows → PlayMode `ModeMatrixTests` (all 13 modes end-to-end).
- Rewards payout → PlayMode victory-to-credits assertion + EditMode `RewardsTests`.
- Vehicle bodies → EditMode `CarModelBuilderTests` (8 valid/distinct/low-poly/trim-correct styles + drive-ready factory cars).
- Handling tune → EditMode `RosterTests` + PlayMode `HandlingTests` (measured 0-100/top/brake/drift/nitro/steer per class).
- Touch driving → PlayMode `TouchDriveTests` (full touch chain drives ST-01; all 3 steering modes mapped).
- Garage/Customization/Upgrades → PlayMode select/apply/persist tests.
- UI navigation → PlayMode button-exists + clickable tests.
- Procedural audio → EditMode `SynthTests` (validity/clipping/seam/determinism/character/tempo/stings) + PlayMode `AudioTests` (music, stings, volumes, per-car voices).
- Free-licensed assets → EditMode `FreeAssetsTests` (22 SFX + 2 fonts + 3 licenses) + PlayMode real-clip event assertions (countdown/win/lose/lap/reward/horn/pause/ignition/crowd).
- Content blast → EditMode `ContentBlastTests` (licensed mesh resolve/build, KN mesh keys, detail-texture validity/determinism, material wiring) + PlayMode soundtrack-slot assertions.
- Premium nature → EditMode `NatureTests` (mesh helpers, sakura/pine/palm structure, determinism, foliage textures/materials, Tokyo avenue + petal fall in full build).
- Car trim → EditMode `CarModelBuilderTests` (spoke/disc/caliper counts per wheel, mirrors/fin/tips/canards per class, carrier hierarchy).
- Render pipeline → EditMode `PostFxTests` (URP asset gen/wire/idempotence, boot assign makes URP current, materials ARE URP/Lit, adaptive post flag).
- Cinematic post → EditMode mappings/theme-tuning/volume-structure + PlayMode `PostFxPlayTests` (nitro/crash/win behaviour, trauma decay).
- Camera/Input → PlayMode smoke (no exceptions, settings persist).

## Known issues (honest list)

1. Sandbox has no Unity Editor or .NET SDK, so compilation is verified in
   CI only (direct unityci/editor docker, `-runTests` + player builds).
   Mitigation: repo validator runs locally; every push runs full CI.
2. Scenes/prefabs are builder-generated; device runtime is the next real
   verification. Mitigation: builder validation + PlayMode smoke tests.
3. Vehicle bodies are original procedural art (8 class styles, first-final)
   + 4 licensed Kenney CC0 bodies via mesh override; SFX/menu music are
   licensed loops, race/boss/garage/victory music + detail textures are
   procedural (baked), clearly labelled.
4. FPS unmeasured — no performance claims made.
5. URP assigns at boot on first frame (one-time shader hitch possible on
   low-end devices); bloom look verified structurally only — device QA
   pending. Pre-#31 builds rendered the 3D world magenta (no pipeline
   asset); build-51+ is the first correct-rendering release.
6. Release `build-18` carries a bare Windows exe (no `_Data` folder) — fixed
   from run 19+ by shipping the player as a zip.

## Manual checklist (first playable)

Project opens 0 errors · menu navigates · garage selects · countdown runs ·
car drives on touch · nitro + drift work · AI finishes · positions correct ·
results + rewards · save persists after restart · pause/resume · 30 FPS base.
rect ·
results + rewards · save persists after restart · pause/resume · 30 FPS base.
