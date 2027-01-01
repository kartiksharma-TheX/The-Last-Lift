# The Licence War — how the Unity build was finally made to work

**Project:** Phoenix Dynasty (Unity 6000.3.30f1 + URP 17, Android APK from GitHub Actions)
**Repo:** `kartiksharma-TheX/The-Last-Lift`
**Date of the win:** 31 December 2026 · **Build that proved it:** run `52999855904`
**Written by:** the Arena agent that fought it, from the actual logs.

---

## TL;DR (Hinglish)

Unity build GitHub Actions par fail ho raha tha, error tha:

```
[Licensing::Client] Error: Code 404
(status: Found 0 entitlement groups and 0 free entitlements matching requested entitlement ids)
No valid Unity Editor license found.
```

Ye **account** ka problem nahi tha jise password daal ke theek kiya ja sake — editor sirf
`com.unity.editor.headless` entitlement maangta tha, jo khaali account ko milta hi nahi.

**Solution:** Unity ke andar hi ek licensing client hota hai jo apni licence **khud bana**
sakta hai, credentials se. Editor start karne se pehle ye chalana hai:

```bash
Unity.Licensing.Client --activate-all --include-personal --username "$UNITY_EMAIL" --password "$UNITY_PASSWORD"
Unity.Licensing.Client --activate-ulf            --username "$UNITY_EMAIL" --password "$UNITY_PASSWORD"
```

Bas. Iske baad editor project khol leta hai aur APK ban jata hai. Na `.ulf` upload, na
`license.unity3d.com`, na naya account, na PC.

---

## 1. The setup, and why it looked impossible

- The user has **no PC**, only a phone. Android APK had to be produced entirely by
  GitHub Actions; nothing could be done locally.
- Unity's licensing is designed around an interactive Hub login. Personal licences are
  traditionally minted by signing into Unity Hub on a *machine*.
- 30+ build attempts failed. Every one of them failed at the same line, and every one of
  them looked like a different problem.

## 2. The wall, quoted exactly

The failure that mattered, from the editor log of run 33:

```
User iranzzz228@gmail.com logged in successfully
[Licensing::Module] Successfully updated the access token
[Licensing::Client] Error: Code 404 while processing request
  (status: Found 0 entitlement groups and 0 free entitlements matching requested entitlement ids)
[Licensing::Module] Error: 'com.unity.editor.headless' was not found.
No valid Unity Editor license found. Please activate your license.
```

Read carefully, this says three things:

1. **The credentials are fine.** `logged in successfully`, access token updated.
2. **The account holds zero entitlements.** Not expired ones — zero groups, zero free.
3. **What the editor actually wants is `com.unity.editor.headless`** — the batch-mode
   entitlement, not the desktop one. An account with no seat assigned never receives it.

That is why adding email and password secrets over and over changed nothing.

## 3. Dead ends (do not repeat these)

| Attempt | Result |
|---|---|
| `UNITY_EMAIL` + `UNITY_PASSWORD` activation | login succeeds, 0 entitlements |
| `game-ci/unity-builder` with default settings | same error |
| `game-ci/unity-builder` with `cliVersion: v0.1.69`, image version 4 | same error |
| Direct `docker run` with `-username/-password` | same error |
| Banked on a stale `UNITY_LICENSE` secret | worse: the client never asks for a fresh entitlement at all |
| Manual activation file (`.alf`) | the file generated fine, but uploading it needs a web login only the user could do |
| Cancelling a stuck run | **burns the licence seat** — never cancel a Unity run |

The manual activation route is real and does work if a human can open
`license.unity3d.com/manual`; it was just not available in this setup. The `.alf`
generated from this repo contained the container machine id
`D7nTUnjNAmtsUMcnoyrqkgIbYdM=`, which is **stable across runs**, so a `.ulf` made from it
would have kept working forever. Keep that in mind as plan B.

## 4. The turning point — other repos, same account

Two other repositories on the same account had built Unity APKs successfully weeks
earlier:

- `CHALAWA-BY-SARVAM-` — 12 Dec 2026, `game-ci/unity-builder@v6`, `cliVersion v0.1.69`,
  Unity 6000.3.30f1, artifacts of 38 MB.
- `Doraemon-` — 23 Dec 2026, Android 44.5 MB and PC 139.1 MB, and it shipped a report
  stating plainly: **`UNITY_LICENSE` is not used; only `UNITY_EMAIL` and `UNITY_PASSWORD`.**

So the account *had* been entitled and had lost it. That proved the pipeline shape was
never the problem. It also proved something more useful: whatever those runs did, it was
something this repo was not doing.

## 5. The actual discovery

Unity ships a small binary inside the editor image:

```
/opt/unity/Editor/Data/Resources/Licensing/Client/Unity.Licensing.Client
```

Nobody documents it for CI use. Running `--help` on it in a throwaway job printed the
answer:

```
--activate-all          Activate all subscriptions assigned to the user on the current machine.
                        Must be used with --accessToken or --username and --password.
--include-personal      Fallback to Personal Edition if no seats are assigned to the user
                        with --activate-all.
--activate-ulf          Acquire Unity ULF license file. Add --serial parameter to activate
                        a PRO license.
--show-seats            List all subscriptions assigned to the current user.
--showEntitlements      List all entitlements granted to the current user.
```

`--include-personal` is the whole war. The editor's own activation path asks for an
entitlement and gives up when the account has none. The client's `--activate-all
--include-personal` instead **writes the machine-bound `Unity_lic.ulf`** for a Personal
licence, and the editor reads that file happily.

## 6. The winning change

`tools/unity_entrypoint.sh`, before Unity starts, when no `.ulf` was supplied:

```bash
LIC_CLIENT=/opt/unity/Editor/Data/Resources/Licensing/Client/Unity.Licensing.Client

"$LIC_CLIENT" --show-seats      --username "$UNITY_EMAIL" --password "$UNITY_PASSWORD"
"$LIC_CLIENT" --activate-all --include-personal --username "$UNITY_EMAIL" --password "$UNITY_PASSWORD"
"$LIC_CLIENT" --activate-ulf    --username "$UNITY_EMAIL" --password "$UNITY_PASSWORD"
"$LIC_CLIENT" --showEntitlements
```

The next run stopped failing at the licence and started failing at **C# compile errors** —
which is exactly what a working licence looks like. Two rounds later the APK existed:

```
build/Android/PHOENIX-DYNASTY.apk   24 MB
Github release: build-20261231-164930
```

## 7. The battles that were hiding behind the licence

Once Unity could compile, the real problems surfaced one at a time. All of them had been
invisible for weeks because the editor never started.

**a) URP 17 API changes**
```
error CS0200: 'UniversalRenderPipelineAsset.supportsTerrainHoles' is read only
error CS0122: 'UniversalRenderPipelineGlobalSettings' is inaccessible
```
Fixed by setting the first through reflection and calling the second's `Ensure()` via
reflection as well.

**b) `PhysicMaterial` was renamed**
```
error CS0619: 'PhysicMaterial' is obsolete ... use PhysicsMaterial instead
```

**c) The car fell through the world** — and this is the single best example of why a phone
screenshot beats guessing. Three bugs, all invisible in code review:
- `MeshKit.Ground` passed **normalised 0..1 grid coordinates** to a height function written
  in **world metres**. The entire 620 m terrain was generated from a one metre patch: flat
  plain, no hills, no road flattening. The car spawned 6 m below the road.
- `Strip`/`Ribbon` triangles were wound so their normals pointed **down**. The road was
  backface-culled (invisible) and Physics raycasts passed straight through it. The spawn
  probe reported `Terrain` instead of `Road`.
- The play-area corridor was narrower than the terrain grid spacing, so even correct
  heights would have lifted the ground above the tarmac through interpolation.

**d) "Invalid package" on install** — three separate causes:
- Unity invents a **fresh debug signing key inside every CI container**, so consecutive
  APKs had different signatures and Android refused the update. Fixed with a fixed
  keystore committed to the repo.
- Unity's own `.gitignore` contains `*.keystore`, so the keystore was **silently never
  committed** and CI kept signing with a debug key. `git check-ignore -v` proved it.
- `versionCode` stayed `1` for every build; it now follows the CI run number.
- The APK is now verified in CI: zip integrity, entry count, manifest presence, both ABIs,
  md5/sha256 and the signing certificate are printed into the release notes.

**e) Stuck touch buttons stopped the car** — a finger that slides off an on-screen button
never sends `pointer-up`, so the button stays held. A held steer also scrubbed speed hard
enough to prevent acceleration, which read as "the car does not move at all". Controls now
release whenever the screen has no touches.

## 8. How to reproduce from scratch

1. Two repository secrets only: `UNITY_EMAIL`, `UNITY_PASSWORD`. Do **not** add
   `UNITY_LICENSE` — a stale `.ulf` makes the client skip activation entirely.
2. Commit a keystore and reference it from an editor script using an **absolute path
   resolved from `Application.dataPath`**, and force-add it past `*.keystore`.
3. In the container entrypoint, run the three `Unity.Licensing.Client` calls above before
   `unity-editor`.
4. Pass the Unity build a log path (`-logFile /project/build/unity.log`) and publish the
   log into a **GitHub issue** on failure — the Actions log host is often unreachable from
   the outside, an issue is always readable from a phone.
5. Build with `-executeMethod`, guard every setup step in `try/catch`, and never cancel a
   run: cancelling keeps the licence seat.

## 9. Lessons worth keeping

- **"Login succeeded" is not "licensed".** Read the entitlement line, not the login line.
- **The engine's own tools are documented nowhere.** `--help` on the binary inside the
  image was worth more than a week of guessing.
- **Other repositories on the same account are ground truth.** They prove what is possible
  and what changed.
- **A phone screenshot is a debugging tool.** An on-screen error overlay turned a black
  screen into a precise bug report three times in a row.
- **Two bugs can cancel out and look like one.** The invisible road and the misplaced
  terrain both had to be fixed before the car could simply stand still on tarmac.
