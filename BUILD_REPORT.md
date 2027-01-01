# APEX: WORLD TOUR — Build Report

## Proven licence recipe (from this account's Drive docs, applied 2027-01-01)

The Unity licensing war was already fought and won on this account
(`The Licence War — Phoenix Dynasty Unity CI`, Drive, 31 Dec 2026;
`10_LICENSE_SWITCH_EMAIL_PASSWORD_V6.md` + `REPORT_LICENSE_V6.md`, 23 Dec 2026).
APEX CI follows the winning recipe exactly:

1. **Secrets: `UNITY_EMAIL` + `UNITY_PASSWORD` ONLY.** Never add
   `UNITY_LICENSE` — a stale `.ulf` makes activation skip entirely and fail
   with `Found 0 entitlement groups and 0 free entitlements`.
2. **`game-ci/unity-builder@v6` + `cliVersion: v0.1.85`** (proven green on
   this account, Doraemon run 51344987686: Android 44.5 MB, PC 139.1 MB).
   v6 activates a Personal seat headlessly via `Unity.Licensing.Client
   --activate-all --include-personal`.
3. **Unity `6000.3.30f1`** (proven green on THIS repo, Phoenix run
   52999855904 → 24 MB APK + release).
4. **One Unity job at a time** (`needs` chain); **never cancel a running
   Unity job** (`cancel-in-progress: false`) — cancelling burns the seat.
5. Password must NOT start with `@`; no 2FA on the CI Unity account.
6. **Committed dev keystore** (`Tools/apex.keystore`, force-added past
   `*.keystore`), wired by absolute path in `ApexBuildScript` → stable APK
   signatures across runs. **Dev-grade:** keystore + passwords are in the
   repo; move to secrets before any store release.
7. `versionCode` = CI run number (no more install conflicts).
8. APK verified in CI (zip integrity, manifest, arm64 `libil2cpp`, sha256).
9. Failures file a GitHub issue with the Unity log tail (Actions logs are
   often unreachable from a phone; issues always load).
10. Green builds publish a GitHub release with APK + Windows EXE + hashes.

Fallback if builder-v6 licensing ever 404s: direct docker
(`unityci/editor`) + explicit `Unity.Licensing.Client --show-seats /
--activate-all --include-personal / --activate-ulf / --showEntitlements`
before `unity-editor` — the exact Phoenix win. Plan B: manual `.alf` → `.ulf`
via license.unity3d.com (needs a human web login).

## Environment truth (2027-01-01, sandbox)

- OS: Linux x86_64, no Unity Editor, no .NET SDK, no Java/keytool.
- Network limited to github.com / npm / pypi.
- Consequence: **no local Unity build is possible in this environment.**
  Builds + tests run on GitHub Actions runners. The agent cannot read repo
  secrets via API (403 by design); the CI guard step proves their presence
  on every run without printing values.

## CI pipeline (`.github/workflows/ci.yml`)

`validate` → `keystore` → `test` (non-blocking until proven) →
`build-android` → `verify-android` → `build-windows` → `release`;
`report-failure` files an issue with log tails on any failure.

- `test` uses `unity-test-runner@v4` (latest stable; v5 is beta-only) with
  `continue-on-error: true` because the test-runner licensing path is
  unproven on this account. Flip to blocking after the first green run.
- If `UNITY_EMAIL`/`UNITY_PASSWORD` are missing, jobs fail fast with a clear
  message (no values printed). If activation fails 401/invalid-credential,
  it is an account problem (wrong password, social login, 2FA) — not code.

## Build matrix

| Target | Config | Status | Artifact | FPS claim |
|---|---|---|---|---|
| Android ARM64 (APK) | Release | AWAITING FIRST CI RUN | — | none (unmeasured) |
| Windows x64 | Release | AWAITING FIRST CI RUN | — | none (unmeasured) |

## Reproducing locally (maintainer machine with Unity 6)

Open the project in Unity 6000.3.30f1, run APEX → Project Setup →
Run Full Setup, then APEX → Scene Builder → Build All Scenes, then build
via the Build Settings or:

```sh
/opt/Unity/Editor/Unity -batchmode -nographics -quit \
  -projectPath "$PWD" \
  -executeMethod Apex.Editor.ApexBuildScript.BuildAndroid \
  -runNumber 1 -logFile ./unity-android.log
```

## History

- 2027-01-01: foundation committed; CI rewritten to the proven v6 recipe;
  no builds produced yet. This file updates only from real runs with links.
