# APEX: WORLD TOUR — Technical Architecture

## 1. Stack

- **Engine**: Unity 6.0 LTS (6000.x), **URP 17.x**, C# 9, Android ARM64 + Win x64.
- **Packages**: Input System, Cinemachine (optional cinematic cams), Addressables,
  UGUI, Test Framework. Manifest: `Packages/manifest.json`.
- **Patterns**: Singleton (managers), EventBus (decoupled events), ObjectPool,
  ScriptableObject data, state machines (game/race), async scene loading.
- **Namespaces**: `Apex.Core`, `Apex.Vehicle`, `Apex.Racing`, `Apex.AI`,
  `Apex.Gameplay`, `Apex.Garage`, `Apex.Customization`, `Apex.Progression`,
  `Apex.UI`, `Apex.Audio`, `Apex.Camera`, `Apex.Mobile`.

## 2. Scene architecture

| Scene | Purpose | Key objects |
|---|---|---|
| `Boot` | Splash, init managers (DontDestroyOnLoad), quality, save load | GameManager, AudioManager, SaveSystem |
| `MainMenu` | Menu/profile/career/map/event flow | UIManager + controllers |
| `Garage` | 3D showcase, customization, upgrades | GarageManager, showcase rig |
| `Race_<Map>` | Countdown → race → results per map | RaceManager, TrackPath, spawns, AI, HUD |

Scenes are built reproducibly by `Assets/APEX/Scripts/Editor/ApexSceneBuilder.cs`
(APEX menu). No hand-edited binary state is load-bearing.

## 3. Core systems

- **GameManager**: game states (Boot/Menu/Garage/Loading/Race/Paused/Results),
  async additive scene loads, quality/FPS application, pause.
- **EventBus**: typed static pub/sub (`RaceEvents`, `UIEvents`...), no Find-calls.
- **ObjectPool/PoolManager**: nitro FX, skid puffs, debris, traffic, audio voices.
- **SaveSystem**: versioned JSON in `Application.persistentDataPath`
  (`apex_save_v1.json` + `.bak`), atomic writes, settings/profile/garage split.
- **Addressables**: cars/tracks/music groups for scale (wired after roster lock).

## 4. Vehicle

- **VehicleData (SO)**: class, drivetrain, mass, power/torque curves
  (AnimationCurve), gear ratios, drag, grip F/R, brake, steering curves,
  nitro capacity/efficiency, aero/downforce, audio profile, camera offsets,
  upgrade multipliers, customization slots.
- **VehicleController**: Rigidbody + arcade tyre model. Sub-steps at fixed
  update; per-axle lateral/longitudinal slip; drift state from handbrake +
  steering + speed; counter-steer assist; air control torque; landing align;
  collision impulse → slowdown + damage visuals + sound; surface grip via
  `SurfaceDetector` (raycast tag/physic material).
- **NitroSystem**: capacity, burn rate, recharge events (drift/air/near-miss/
  pickup), perfect-nitro window, shockwave at full meter; emits FX/audio/camera
  events; AI uses same component with strategy layer.
- **VehicleEffects**: brake-light emissive, nitro flames, tyre smoke, skidmarks
  (pooled), underglow, damage (detach/emit, deform-light).
- **EngineAudio**: RPM from speed/gears, pitch/filter curves, shift blip,
  turbo whistle, backfire; per-car profile from VehicleData.

## 5. Racing

- **TrackPath**: ordered waypoint loop/spline, arc-length table, `Project(pos)`
  → distance/lateral/curvature; racing-line offsets; gizmos; editor validation
  (closure, direction, min radius).
- **RacePositionTracker**: progress = lap*L + distance; position sort;
  wrong-way (dot velocity vs tangent); lap/CP validation (anti-cut: sequential
  checkpoints).
- **RaceManager**: states Countdown→Racing→Finished(+abandon); per-mode rules
  (see §6); timers, eliminations, drift score, nitro objectives; results +
  rewards via ProgressionManager; photo-finish/finish camera hooks.
- **CountdownController**: 3-2-1-GO events, input lock, AI hold.

## 6. Modes (rules engine: `RaceRules` + `RaceConfig` SO per event)

- Circuit: N laps, positions. Sprint: A→B single run. Elimination: last place
  out every T sec. TimeTrial: best lap, ghost-best (local). CheckpointRush:
  pass gates before timer expires (+bonus). Drift: score zones. Nitro:
  objectives (airtime/near-miss/speed traps). Showdown: 1v1 rival scripted
  duel. Championship: points across events. FinalBoss: elite rival + rubber-band
  off. Daily: seeded event, one scored entry/day. Special: themed mutators.

## 7. AI (`Apex.AI`)

- **AIRivalData (SO)**: personality params (skill 0–1, aggression, overtake
  bias, braking earliness, nitro aggression, mistake rate, line preference,
  shortcut usage, rubber-band allowance).
- **AIDriver**: pure-pursuit on TrackPath + lateral target (personality +
  overtake planner); corner speed from curvature lookahead; avoidance raycasts;
  mistake injector (seeded); recovery (re-project, steer back); uses the same
  VehicleController+NitroSystem as player (no cheat physics); difficulty via
  data, not teleportation. Rubber-band: ±4% power clamp, championships only,
  disclosed in tuning file.

## 8. Garage / customization / progression

- **GarageManager**: roster, showcase spawn, turntable, stat UI, compare,
  purchase/select; talks to SaveSystem + ProgressionManager.
- **CustomizationManager**: paint/finish, wheels, calipers, kits, spoilers,
  decals, underglow, lights; applies to shared material instances per car;
  persists per-vehicle config.
- **ProgressionManager**: XP/levels curve, credits, unlock rules, career
  chapters, daily seed, achievements; **RewardsCalculator**: deterministic
  payouts per mode/position/difficulty (auditable table in code + JSON).

## 9. UI

- **UIManager**: screen stack + modal + toast; addressable-safe prefab refs.
- Controllers per screen; HUD binds to EventBus (no per-frame Find); mini-map
  from TrackPath polyline; responsive anchors for tall/wide Android ratios.
- Fonts/icons original or OFL/CC0 (manifested).

## 10. Audio

- **AudioManager**: mixer groups (Master/Music/SFX/Engine/UI/Ambience), pooled
  voices, ducking (nitro/cinematic), settings persisted; procedural-first
  placeholders clearly labelled until licensed/original clips land (manifested).

## 11. Camera

- **RaceCamera**: chase/close/hood/cockpit rigs; speed FOV, nitro kick, shake
  (seeded noise), drift yaw offset; finish-line + replay hooks; optional
  Cinemachine impulse paths guarded by `#if APEX_CINEMACHINE`.

## 12. Input

- Input System actions (`Driving`: steer/throttle/brake/handbrake/nitro/
  camera/pause) + `MobileInputManager` (touch zones/buttons/tilt, sensitivity,
  layouts, haptics) with legacy fallback `#else` for editor smoke tests.

## 13. Performance budgets (Android)

- Draw calls ≤120 (Low) / ≤220 (High); tris ≤150k / ≤400k; texture mem ≤256MB;
  no per-frame allocations in driving/AI loops; fixed-step physics 50Hz;
  LODs on cars/trackside; pooled FX; async loads with budget slicer.
- Quality presets scripted (`QualityApplicator`) — never enable-all-effects.

## 14. Testing

- EditMode: save, rewards, nitro math, position tracker, AI tuning ranges.
- PlayMode: countdown→finish, lap validation, elimination, save round-trip.
- Repo validator `Tools/validate.py` (no Unity needed): structure, JSON, C#
  brace balance, manifest hygiene. CI runs validator + Unity tests + builds.

## 15. Build & release

- CI (`.github/workflows/`): validate → test (game-ci) → build Android AAB/APK
  + Windows x64 → artifacts. Secrets: `UNITY_LICENSE`, `UNITY_EMAIL`,
  `UNITY_PASSWORD`, Android keystore. Reproducible: locked manifest, builder
  scripts in `Assets/APEX/Scripts/Editor/`. See `BUILD_REPORT.md`.
