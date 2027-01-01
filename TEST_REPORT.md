# APEX: WORLD TOUR — Test Report

## QA process

1. `Tools/validate.py` — repo hygiene without Unity (structure, JSON, C#
   balance, docs cross-links). Runs in CI and locally.
2. Unity EditMode tests (`Assets/Tests/EditMode`): save round-trip, rewards
   determinism, nitro math, position tracker, AI tuning ranges.
3. Unity PlayMode tests (`Assets/Tests/PlayMode`): countdown→finish,
   lap validation, elimination flow, garage select/upgrade, pause/resume.
4. Manual checklist per phase (device matrix when hardware available).
5. No "pass" is claimed without an executed run + log reference.

## Runs

| Date (UTC) | Suite | Result | Notes/log |
|---|---|---|---|
| 2027-01-01 | validate.py | PASS — 26/26 checks, 39 C# files, 27 systems | foundation commit, local run |
| — | Unity EditMode | NOT RUN | no Unity Editor in sandbox; runs in CI |
| — | Unity PlayMode | NOT RUN | no Unity Editor in sandbox; runs in CI |
| — | Device manual | NOT RUN | no devices attached |

## Coverage map (systems → tests)

- SaveSystem → EditMode `SaveTests` + validator JSON check.
- RewardsCalculator → EditMode `RewardsTests` (deterministic tables).
- NitroSystem → EditMode `NitroMathTests` + PlayMode burn/recharge.
- RacePositionTracker → EditMode projection tests + PlayMode laps/anti-cut.
- AIDriver tuning → EditMode `AIRangeTests` (all params within fair bounds).
- RaceManager flows → PlayMode per-mode smoke tests.
- Garage/Customization/Upgrades → PlayMode select/apply/persist tests.
- UI navigation → PlayMode button-exists + clickable tests.
- Audio/Camera/Input → PlayMode smoke (no exceptions, settings persist).

## Known issues (honest list)

1. Unity compilation unverified locally — sandbox has no Unity Editor or
   .NET SDK. Mitigation: CI `game-ci/unity-test-runner` on every push.
2. Scenes/prefabs are builder-generated; first in-editor build will be the
   real verification. Mitigation: `ApexSceneBuilder` validation step.
3. Vehicle models/textures/audio clips not yet sourced — procedural/placeholder
   stand-ins only, clearly labelled.
4. FPS unmeasured — no performance claims made.

## Manual checklist (first playable)

Project opens 0 errors · menu navigates · garage selects · countdown runs ·
car drives on touch · nitro + drift work · AI finishes · positions correct ·
results + rewards · save persists after restart · pause/resume · 30 FPS base.
