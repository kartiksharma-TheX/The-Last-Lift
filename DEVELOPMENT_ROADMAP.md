# APEX: WORLD TOUR — Development Roadmap

Phases run sequentially; each must meet its exit criteria before the next is
declared complete. Checkboxes reflect verified state, not ambition.

## PHASE 1 — Project Foundation [IN PROGRESS]

- [x] Inspect repo/environment (empty repo, no Unity Editor in sandbox)
- [x] Folder architecture + Git config (ignore/LFS) + docs skeleton
- [x] Package manifest (Unity 6 / URP 17 / Input / Cinemachine / Addressables)
- [x] Core framework code (GameManager, EventBus, pools, save)
- [x] CI rewritten to proven v6 licence recipe (Drive: Licence War docs)
- [x] Full game loop wired: menu/career/settings/credits, garage shop,
      HUD/pause/results, bootstraps, code-built UI, placeholder cars
- [ ] First CI run green (validates secrets + Unity 6000.3.30f1 open)
- [ ] Test-runner flipped to blocking after first green test run
- Exit: project opens in Unity 6 with 0 errors; CI configured.

## PHASE 2 — Vehicle Foundation [IN PROGRESS]

- [x] VehicleData SO + 8-car roster data
- [x] VehicleController arcade physics + drift + air control
- [x] NitroSystem (meter/perfect/shockwave) + effects hooks
- [x] Engine audio synth + chase camera + mobile input
- [ ] In-editor handling pass per class (needs Unity)
- [ ] First drivable car verified on device
- Exit: one car drives well on touch with nitro + drift.

## PHASE 3 — First Playable Track [PLANNED]

- [ ] Tokyo Neon District layout, road mesh, barriers, lighting
- [ ] TrackPath validation, checkpoints, anti-cut
- [ ] Start/finish, countdown, basic HUD
- Exit: solo race start→finish with timer + results.

## PHASE 4 — Racing AI [CODE READY, UNVERIFIED IN-EDITOR]

- [x] AIDriver (lines, overtake, corner speed, mistakes, fair physics)
- [x] 9 rival personalities data
- [ ] Multi-AI race verified, positions correct, no cheating
- Exit: 6-car grid, competitive fair race.

## PHASE 5 — Garage & Vehicles [CODE READY, UNVERIFIED IN-EDITOR]

- [x] GarageManager, CustomizationManager, upgrade categories
- [ ] 3D showcase + 5+ sourced/original car models in place
- Exit: select/buy/customize/upgrade with measurable effects.

## PHASE 6 — Game Modes [CODE READY, UNVERIFIED IN-EDITOR]

- [x] Rules engine: 13 modes in RaceRules/RaceConfig
- [ ] Each mode playable end-to-end with rewards
- Exit: all advertised modes functional.

## PHASE 7 — World Expansion [PLANNED]

- [ ] Remaining 7 destinations + layouts + weather variants
- Exit: 8 distinct maps, multi-route where promised.

## PHASE 8 — Presentation [PLANNED]

- [ ] Menus finalized, SFX/music, materials, VFX, cinematics
- Exit: premium look/sound pass complete.

## PHASE 9 — Optimization [PLANNED]

- [ ] Profile CPU/GPU/memory, LODs, shader pass, quality scaling
- Exit: 30 FPS low-end / 60 FPS capable, measured on device.

## PHASE 10 — Final QA & Release [PLANNED]

- [ ] Regression, critical fixes, Android (+Win) builds, artifacts verified
- Exit: downloadable verified builds + release notes.

## Milestones / issues

Track substantial systems as GitHub milestones + issues (created once `gh`
access is confirmed in this environment). Until then this file is the tracker.

## Definition of done (initial playable release)

Working menu · 1 track · 5+ cars · physics · nitro · touch · AI grid · HUD ·
results · garage · selection · upgrades · save/load · audio · Android build.
Expanded release: 8 maps, 30–40 cars, championships, full rivals.
