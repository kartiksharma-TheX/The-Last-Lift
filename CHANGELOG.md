# Changelog

All notable changes. Format: `YYYY-MM-DD — Phase — Summary`.

## [Unreleased]

- 2027-01-02 — Phase 11 (#31) — Render pipeline rescue + cinematic
  post: URP package was installed but no pipeline asset existed, so the
  3D world rendered magenta — PipelineSetup now generates the URP asset
  pre-build and PipelineBoot assigns it at boot; per-theme URP Volume
  (bloom/vignette/chroma), RacePostFx nitro/drift/crash/win driver,
  CrashEvent + camera trauma; PostFxTests (7) + PostFxPlayTests (3).
- 2027-01-02 — Phase 10 (#30) — Premium nature + car detail: gnarled
  sakura avenue + groves + petal fall over Tokyo, cone-layer pines,
  arched frond palms (box trees retired), blossom/frond/bark textures
  with cutout foliage materials; carrier wheel rigs (spinning discs,
  static calipers), 5-spoke rims, mirrors, shark fin, chrome exhaust
  tips, canards; NatureTests (7) + trim tests (2); budgets 30 meshes,
  x40 tris.
- 2027-01-02 — Phase 9 (#27) — Content blast: 4 Kenney CC0 cars (mesh-
  override pipeline, roster 12), 4 tracks (Nordic/Amazon/NY/Volcano,
  career ch4) + procedural asphalt/ground detail textures (baked PNGs),
  CC-BY menu loop + 4 composed synth tracks (race-2/boss/victory/garage)
  with per-track/boss/garage wiring, ContentBlastTests (5).
- 2027-01-02 — Phase 8 (#21) — Presentation II: code-built VFX (pooled
  skid puffs, sparks, confetti, ground skidmarks; per-car nitro flames
  incl. cyan EV + tyre smoke), drift smoke/marks, crash sparks, win
  confetti, intro countdown camera orbit + win celebration orbit, UI
  screen fade transitions, minimap test hooks, PresentationTests (10).
- 2027-01-02 — Phase 7 (#20) — World expansion: 7 more tracks (verified
  layouts, themed art specs, prop scatter, ground ribbons, water), 10
  weather presets (fog/light/particles/ambience/road-grip), 8 baked
  race scenes, career chapters 2-3, sprint grids, TrackBuilderTests (6)
  + WeatherTests (5); Tokyo output byte-identical.
- 2027-01-02 — Phase 8 (#19) — Free-asset presentation I: CC0 SFX pack
  (countdown, win/lose, checkpoint, coin, UI, crash, horn, ignition,
  crowd) + OFL Chakra Petch UI font wired with synth/Legacy fallbacks;
  new reward/wrong-way/pause stings, drift whoosh, garage confirm/error,
  credits + manifest attribution, FreeAssetsTests (4) + AudioTests flip.
- 2027-01-02 — Phase Audio (#18) — First-final procedural audio: original
  SynthEngine bank (per-car engines incl. EV whine, skid/wind/nitro loops,
  impact thuds, UI/countdown/win/lose/chime stings, composed 90BPM menu +
  140BPM race loops), AudioManager event wiring (elimination/lap/countdown
  /finish) with licensed-clip override slots, Start-built per-car loops in
  the bridge, garage menu-music entry, SynthTests (9) + AudioTests (5).
- 2027-01-01 — Phase 1 — Applied the account's proven Unity CI licence
  recipe (Drive: Licence War docs): builder v6 + cli v0.1.85, Unity
  6000.3.30f1, EMAIL+PASSWORD only, sequential never-cancel jobs, committed
  dev keystore provisioned by CI, APK verify, release + failure-issue jobs.
- 2027-01-01 — Phase 1/6 — Made the game genuinely playable end-to-end:
  code-built menu/career/settings/credits, garage shop UI, HUD + touch
  controls + pause + results, race/garage bootstraps, Resources databases,
  default + Chapter 1 race configs, labelled placeholder car factory.
- 2027-01-01 — Phase 4/6 (#9) — AI grid + 13-mode verification: fixed
  phantom checkpoints (grid seeded past gate 1, forward-crossing only),
  eliminated racers now drop to back with testable FindLastActive, added
  TrackerTests (8) + AIRangeTests (5) + live-fire 6-car GridRaceTests +
  exact mode-contract tables in RulesTests. Run-24 follow-up (#17): fixed
  CS0136/CS0104 in new tests, hardened test gate (zero-test XML +
  compile-error detection) so broken tests can never report green. Plus
  ModeMatrixTests: all 13 modes driven end-to-end in PlayMode (orders,
  eliminations, clocks, drift/nitro targets, reward payout) and a
  RivalShowdown rewards NRE fix (null RivalIds).
- 2027-01-01 — Phase 5 (#8) — Original vehicle art: CarModelBuilder lofts 8
  class-distinct bodies (Street/Tuned/Super/Electric/Hyper-NOIR-Eclipse/
  Track/Concept/Classic) with trim, lights, aero; factory renamed
  PlaceholderCarFactory -> CarFactory; 8 builder tests added.
- 2027-01-01 — Phase 2 (#6) — Handling pass: per-car tune in roster.json
  (mass, power curves, aero, yaw, drift ladder, nitro, ABS) via shared
  VehicleRoster mapping; Rb.drag retune so rated top speeds are reachable;
  CI imports data before every Unity job + in-memory roster fallback;
  RosterTests (6) + HandlingTests (7) + TouchDriveTests (2).
- 2027-01-01 — Phase 3 (#7) — Tokyo Neon District art pass: procedural
  road ribbon, markings, barrier walls with cyan/magenta neon crowns,
  start gantry + banner, checkpoint gates, drive-through tunnel, street
  lights, glowing skyline (~17k tris, ~11 draw calls); grid slots now
  placed on the road facing travel direction; moonlight added.
- 2027-01-01 — Phase 1 — FIRST VERIFIED-GREEN RUN (run 20): blocking
  EditMode 17/17 + PlayMode 4/4, Android APK 33 MB, Windows zip 34 MB,
  release `build-20` complete (exe+_Data) and verified.
- 2027-01-01 — Phase 1 — Fixed run-19 gaps: `LogAssert.Expect` for the
  transient TrackPath validation error in PlayMode tests; `sudo chown`
  before the Windows zip (docker-root-owned `build/`); tests are now
  BLOCKING (job-level `continue-on-error` masked the PlayMode failure).
- 2027-01-01 — Phase 1 — FIRST FULLY GREEN RUN (run 18) + first release
  (`build-18`, 33 MB APK); Windows now ships as exe+_Data zip (build-18's
  bare exe couldn't run — noted in TEST_REPORT).
- 2027-01-01 — Phase 1 — Release job fully instrumented (captured log,
  two-phase create+upload, `release-logs` artifact) after run-17 failed
  silently; reporter needs now verifiably cover release (validator-guarded).
- 2027-01-01 — Phase 1 — Fixed run-16 release failure: space-safe asset
  upload (`mapfile`, the exe path has spaces) + `--target` pins the tag to
  the built commit; failure reporter now also covers the release job.
- 2027-01-01 — Phase 1 — Fixed run-14 gaps: removed `-quit` from `-runTests`
  (documented-unsupported, was suppressing all test output) + platform-
  guarded `Handheld.Vibrate` for the Windows player compile.
- 2027-01-01 — Phase 1 — FIRST GREEN ANDROID BUILD (run 13): APK built +
  verified; fixed Windows probe flavor (`windows-mono`) + deep test
  diagnostics (post-run XML/error capture, summary file, reporter greps).
- 2027-01-01 — Phase 1 — Restored Unity 6 `com.unity.modules.*` builtin
  packages (run 12 proved removal = CS1069) + added Apex/Apex.Editor/test
  asmdefs with correct references and PlayMode platforms.
- 2027-01-01 — Phase 1 — CI pivoted to direct unityci/editor docker with
  image probing + entrypoint licensing (Phoenix-exact) after builder v6
  failed pre-Unity twice with no diagnostics; all Unity output is now
  captured to workspace logs + tailed into failure issues.
- 2027-01-01 — Fixes — Removed invalid `com.unity.modules.*` manifest deps;
  fixed RulesTests compile (missing using); fixed mobile vibration to use
  Handheld.Vibrate (no such API as Vibration.Vibrate).

- 2027-01-01 — Phase 1 — Repository initialized: Unity 6/URP project skeleton,
  folder architecture, package manifest, Git ignore/LFS, CI (validate + Unity
  test + Android/Windows builds), full doc set (GDD, architecture, roadmap,
  asset manifest, test/build reports).
- 2027-01-01 — Phase 1/2 — Core framework: GameManager, EventBus, ObjectPool,
  versioned SaveSystem, quality/FPS applicator.
- 2027-01-01 — Phase 2 — Vehicle: VehicleData SO + 8-car roster, arcade
  physics controller (drift, air control, surfaces, damage hooks), NitroSystem
  (perfect nitro, shockwave), engine audio synth, vehicle effects.
- 2027-01-01 — Phase 2/3 — Racing: TrackPath (arc-length projection), position
  tracker (laps, anti-cut, wrong-way), RaceManager + 13-mode rules engine,
  countdown, rewards calculator.
- 2027-01-01 — Phase 4 — AI: 9 rival personalities data + AIDriver (racing
  lines, overtaking, corner speed, mistakes, fair-physics, capped rubber-band).
- 2027-01-01 — Phase 5 — Garage/customization/upgrades managers + persistence.
- 2027-01-01 — Phase 6 — UI screens + HUD + mobile input + audio manager +
  race camera rigs + Editor setup/scene-builder scripts + test suites.
