# Phoenix Dynasty

An original arcade racing game for Android. Built with Unity 6 + URP, shipped as an
APK straight from GitHub Actions.

**Racing Online - Coming Soon.** Offline today: career-style circuit racing against
bots, with local WiFi multiplayer and Bluetooth planned.

This is *not* a copy of Asphalt or any other racing title: no licensed cars, no
borrowed tracks, no reused art or UI. The arcade-racing genre is fair game - the
name, the cars, the world and the code here are original.

---

## Status: playable web build (Unity build blocked)

The Unity project in `Assets/` is complete for P1 but **cannot be compiled**:
Unity's licensing server returns zero editor entitlements for the account, so the
CI editor refuses to start (`No valid Unity Editor license found`). Getting past
that needs a licence file or an active seat, which needs a machine running Unity Hub.

So the game is being built on a stack with no licence gate:

```
cd web
npm install
npm run dev        # http://localhost:5173
```

Same game design, same 12 rendering features, running on Three.js:

| Feature | Web implementation |
|---|---|
| Procedural noise terrain | `noise.js` + `world.js` heightfield with baked vertex AO |
| Normal / roughness detail | procedural asphalt canvas texture, PBR materials |
| Contact shadows | shadow-blob under every car, real shadow maps from the sun |
| HDR sky | 2048x1024 procedural equirectangular golden-hour sky |
| Soft shadows | directional light, PCFSoft, 2048 shadow map following the player |
| Planar reflection | `Reflector` mirrored camera in a custom rippling water shader |
| Subsurface scattering | warm backlit foliage tint on instanced canopies |
| Particles / spray | additive spray and light-shaft cards |
| Volumetric light | 24 additive sun shafts angled along the sun |
| Motion blur | `AfterimagePass` damp driven by actual speed |
| Colour grading | ACES tonemapping + contrast/saturation/warmth/vignette/grain pass |
| Instancing | 1500 instanced trees + 260 rocks, a handful of draw calls |

Controls: **A/D** or arrows to steer, **W/S** throttle and brake, **Space** nitro,
**Shift** drift. On a phone: on-screen buttons, auto-accelerate.

---

## Unity status: P1 - the car drives

| Working now | Next |
|---|---|
| Arcade handling: drift, nitro charged by drifting, downforce | Asset-pack integration (cars + track kits) |
| Procedural valley circuit: road, banks, lake, rails, trees, start gate | Multiple tracks and layouts |
| Golden hour lighting rig + 12-feature render stack (below) | Career ladder, credits, garage, upgrades |
| 3 bot rivals with rubber-banding | LAN WiFi multiplayer, then Bluetooth |
| Lap counter, position, lap timer, countdown, HUD | Online (teaser only for now) |
| Touch controls + keyboard fallback, synthesized audio | More modes: time attack, elimination, knockout |

## Controls

| Action | Touch | Keyboard |
|---|---|---|
| Steer | Left / Right buttons | A / D or arrows |
| Accelerate | automatic | W / Up |
| Brake / reverse | BRAKE | S / Down |
| Drift | DRIFT | Left Shift |
| Nitro | NITRO | Space |
| Restart after finish | tap | R |

## The 12 rendering features

Every one of these is implemented in this repo - nothing is faked in a screenshot.

| # | Feature | Where |
|---|---|---|
| 1 | Procedural noise breaks up flat riverbanks and terrain | `MathNoise.cs`, `WorldBuilder.HeightAt` |
| 2 | Normal maps for real surface ripples | `TextureKit.NormalMap`, `Surface.shader`, `Water.shader` |
| 3 | Roughness maps kill plastic shine | `TextureKit.Roughness`, `Surface.shader` |
| 4 | Ambient occlusion for depth between rocks and edges | baked vertex AO in `MeshKit.Ground`, `ContactShadow.shader` blobs |
| 5 | HDR sky instead of flat ambient light | `TextureKit.Sky` (RGBAHalf), `Sky.shader`, `Atmosphere.cs` |
| 6 | Soft shadows stretching across the road | `Atmosphere.BuildSun`, URP soft shadows |
| 7 | Planar reflection mirrors mountains and trees | `PlanarReflection.cs` + `Water.shader` |
| 8 | Subsurface scattering makes backlit leaves glow | `Foliage.shader` |
| 9 | Particles turn flat wakes into fine spray | `SprayFX.cs`, valley mist in `Atmosphere.cs` |
| 10 | Volumetric golden sunbeams in the mist | `LightShaft.shader` shafts, `Atmosphere.cs` |
| 11 | Motion blur makes 130 km/h feel fast | `PostFX.cs`, driven by `RaceDirector` |
| 12 | Color grade locks the cinematic look | `PostFX.cs` - ACES, lift/gamma/gain, bloom, vignette, grain |

Screen-space AO and proper volumetric raymarching are the two things I deliberately
did *not* ship in P1: baked vertex AO + contact blobs and geometric light shafts give
80% of the look for a fraction of the mobile GPU cost. They are the first candidates
for a later pass.

## Build

Everything is generated at runtime - no asset imports, no prefabs, no scene authoring.
The `Boot` scene contains a single `GameBootstrap` component and is created by the
editor script on demand.

### On GitHub (how the APK is made)

1. Add two repository secrets: `UNITY_EMAIL` and `UNITY_PASSWORD` (free Unity
   Personal account - no serial, no `.ulf` file).
2. Actions -> **Android Build** -> *Run workflow*.
3. ~35 minutes later the APK lands in **Releases** and as a build artifact.

The workflow activates Unity through GameCI, builds with IL2CPP for ARM64, uploads
the APK and publishes a release.

### In the Unity editor

Open the project with **Unity 6000.3.30f1**, then:

- `PHOENIX DYNASTY -> 1. Set Up Project`
- `PHOENIX DYNASTY -> 2. Generate Boot Scene`
- press Play, or `PHOENIX DYNASTY -> Build -> Android APK`

## Layout

```
Assets/
  Editor/            ProjectSetup (URP + player settings + scene), CIBuild (CI entry points)
  Resources/Shaders/ Surface, Water, Foliage, LightShaft, ContactShadow, Sky
  Scripts/
    Core/            bootstrap, noise, textures, meshes, materials, settings
    World/           race spline, world builder, water, race director
    Rendering/       atmosphere, post FX, planar reflection, spray
    Vehicle/         arcade car physics, car builder, bot driver
    CameraRig/       chase camera
    UI/              HUD, touch controls
    Audio/           procedural engine / wind / tyre audio
```

## Notes

- Repo size stays tiny on purpose: assets are code, not files. Any CC0/CC-BY pack we
  add later goes in with attribution in `CREDITS.md`.
- `Assets/Scenes/Boot.unity`, `Assets/Settings/*` are generated and gitignored.

---

## Installable APK (working)

Latest build: **[PHOENIX-DYNASTY.apk](https://github.com/kartiksharma-TheX/The-Last-Lift/releases/latest/download/PHOENIX-DYNASTY.apk)** (24 MB, Unity 6000.3.30f1, URP, Android).

On the phone: open the link, download, allow "install unknown apps" for the browser, then install.
It ships as an installable APK, not a Play Store listing, so Android will show the usual sideload warning.

### How the CI licence works (this is the part that took 35 builds)

The editor asks Unity's licensing service for a `com.unity.editor.headless`
entitlement. An account with no seat assigned answers:

```
[Licensing::Client] Error: Code 404
  (status: Found 0 entitlement groups and 0 free entitlements matching requested entitlement ids)
No valid Unity Editor license found.
```

Signing in is not enough, and a stale `Unity_lic.ulf` makes it worse, because the
client then never asks for a fresh entitlement at all. The fix is to mint the
licence from the licensing client that ships inside the editor image, before
Unity starts:

```
Unity.Licensing.Client --activate-all --include-personal --username <email> --password <password>
Unity.Licensing.Client --activate-ulf             --username <email> --password <password>
```

`tools/unity_entrypoint.sh` runs both, then reads the resulting machine-bound
`Unity_lic.ulf`. No web page, no activation file upload, no new account. Only
`UNITY_EMAIL` and `UNITY_PASSWORD` secrets are needed, and no `UNITY_LICENSE`
secret should exist, because a stale one skips the activation step.
