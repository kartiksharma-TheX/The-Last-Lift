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

No external models, textures, shaders, music or SFX have been integrated at
this stage. All code and all vehicle bodies are original. The factory rename
(`PlaceholderCarFactory` → `CarFactory`) marks the bodies as first-final art;
remaining placeholders (if any) are labelled in-scene and in `TEST_REPORT.md`.

## Research queue (sourcing requires Unity + licence verification)

- CC0 vehicle reference meshes (sourcing candidates, unverified — do not ship
  until each licence is confirmed and logged above).
- CC0 PBR road/asphalt textures, HDRI skies for reflections only.
- OFL fonts for UI; original icon set preferred.
- Original or licensed music/SFX; procedural engine synth is the fallback.

## Visual direction note

The brief referenced an attached black-hypercar image; no image file was
present in the working environment, so art direction follows the written spec
(deep black metallic paint, aero silhouette, carbon wing, diffuser, red LED
signature) implemented as an original design (NOIR ECLIPSE).
