# APEX: WORLD TOUR — Asset Manifest

Every third-party asset must be listed here before use. No entry = not used.
"Publicly accessible" is NOT a licence. Verify before integrating.

## Policy

1. Prefer original/procedural assets.
2. Allowed licences: CC0, CC-BY (with attribution), OFL, MIT/Apache/BSD,
   Unity Asset Store free/paid terms, or explicit written permission.
3. Forbidden: NC/ND for shipped content, unknown licences, ripped commercial
   content, full-repo copies for one file.
4. Record: name, source URL, creator, licence, attribution, use, modifications.

## Registered assets

| Asset | Source | Creator | Licence | Attribution | Use | Modifications |
|---|---|---|---|---|---|---|
| Street Coupe body | Original (procedural) | APEX team | Original — all rights held | — | ST-01 Apex Swift S | — |
| Drift Coupe body | Original (procedural) | APEX team | Original — all rights held | — | ST-02 Kaze R-Tune | — |
| Mid-Engine Super body | Original (procedural) | APEX team | Original — all rights held | — | SP-01 Veltro GTS | — |
| Electric Sedan body | Original (procedural) | APEX team | Original — all rights held | — | SP-02 Magnate S Volt | — |
| NOIR ECLIPSE Hyper body | Original (procedural) | APEX team | Original — all rights held | — | HY-01 flagship | — |
| Track Racer body | Original (procedural) | APEX team | Original — all rights held | — | TR-01 Circuit Falke R | — |
| Concept Wedge body | Original (procedural) | APEX team | Original — all rights held | — | CX-01 Mirage X | — |
| Classic GT body | Original (procedural) | APEX team | Original — all rights held | — | CL-01 Heritage GT 72 | — |
| Chakra Petch Bold + SemiBold | https://github.com/google/fonts (ofl/chakrapetch) | Juan Bruce / Pablo Impallari | OFL 1.1 (in-repo OFL.txt) | OFL text + credits screen | All UI text (bold titles, semi body) | None (2 of 12 weights) |
| UI/result/world SFX ×17 (wav) | https://github.com/loocnguyn/awesome-free-game-sounds | loocnguyn | CC0 1.0 (in-repo LICENSE-CC0-afgs) | Voluntary credit in credits screen | countdown, win/lose/game-over, checkpoint, achievement, level-up, coin, UI clicks, slide, rain-loop (reserved: weather) | None (17 of 120 files, original names kept) |
| Car/crowd SFX ×5 (mp3) | npm game-sound-effects (opengameart/ subset; decoded from base64) | various OGA authors via Chris Wu pack | CC0 1.0 asserted by pack (in-repo LICENSE); freesound/ subset EXCLUDED (mixed licences) | Pack credit in credits screen | car_crash ×2, car_horn, car_start, applause | Base64→mp3 decode only |

External models, textures, shaders and music remain unintegrated: all code,
vehicle bodies, track, sky, textures and music are original/procedural. The
factory rename (`PlaceholderCarFactory` → `CarFactory`) marks the bodies as
first-final art. Third-party SFX/fonts above are the only exceptions, each
with its licence text in-repo next to the files.

## Research queue (sourcing requires Unity + licence verification)

- ~~CC0 vehicle reference meshes~~ REJECTED 2027-01-02: GitHub-reachable
  packs are GLB-only (need a glTF importer package) or unverified mirrors;
  procedural bodies stay for style coherence.
- ~~CC0 PBR road/asphalt textures, HDRI skies~~ PROCEDURAL 2027-01-02:
  AllSkyFree is Asset Store-EULA (not redistributable via GitHub); road
  noise + night-sky shader are generated in code to match the neon look.
- ~~OFL fonts for UI~~ DONE 2027-01-02: Chakra Petch (see table).
- Licensed music: no clean GitHub/npm source found (MacLeod/Incompetech on
  blocked hosts, BoxCat repo is website-only); synth loops stay primary.
  Drop licensed loops at `Resources/Audio/Music/{menu,race}.mp3` — the
  manager prefers them automatically. win-long.wav reserved: championship.
- rain-loop.wav reserved: Phase 7 weather ambience.

## Visual direction note

The brief referenced an attached black-hypercar image; no image file was
present in the working environment, so art direction follows the written spec
(deep black metallic paint, aero silhouette, carbon wing, diffuser, red LED
signature) implemented as an original design (NOIR ECLIPSE).
