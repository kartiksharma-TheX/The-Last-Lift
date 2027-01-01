# APEX: WORLD TOUR — Build Report

## Proven licence recipe (from this account's Drive docs, applied 2027-01-01)

The Unity licensing war was already fought and won on this account
(`The Licence War — Phoenix Dynasty Unity CI`, Drive, 31 Dec 2026;
`10_LICENSE_SWITCH_EMAIL_PASSWORD_V6.md` + `REPORT_LICENSE_V6.md`, 23 Dec 2026).
APEX CI follows the winning recipe exactly:

1. **Secrets: `UNITY_EMAIL` + `UNITY_PASSWORD` ONLY.** Never add
   `UNITY_LICENSE` — a stale `.ulf` makes activation skip entirely and fail
   with `Found 0 entitlement groups and 0 free entitlements`.
2. **Direct `unityci/editor` docker + `Tools/unity_entrypoint.sh`** which runs
   `Unity.Licensing.Client --show-seats / --activate-all --include-personal /
   --activate-ulf / --showEntitlements` before `unity-editor` — the exact
   Phoenix win. (`game-ci/unity-builder@v6` + `cliVersion: v0.1.85` was
   tried first for APEX and failed in ~3.5 min before Unity ever ran, twice
   — runs 53140141178, 53140327516 — with no usable diagnostics, so it is
   banned from this pipeline. Same for `unity-test-runner@v4`: tests run
   via `-runTests` in the same direct-docker shape.)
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

- `test` runs `-runTests` (EditMode then PlayMode, sequential) in the same
  direct-docker shape with `continue-on-error: true`. Flip to blocking
  after the first green run.
- No game-ci actions are used anywhere: both failed opaquely (Actions log
  host + artifact blobs are unreachable from outside, so console-only
  failures cannot be diagnosed). Direct docker captures everything.
- Unity 6 REQUIRES `com.unity.modules.*@1.0.0` in the manifest (run 12:
  without them the compile dies with CS1069 type-forward errors for
  Audio/Physics/Particles/JsonUtility). They are builtin (resolve locally,
  no network) — never remove; the validator enforces the set.
- Assemblies: `Apex` (runtime) + `Apex.Editor` (Editor-only) + test suites
  referencing `Apex`. asmdefs cannot see the default assembly, so the test
  suites MUST list `Apex` in references (else CS0234). The PlayMode suite
  must include player platforms (NOT Editor-only) and must not reference
  `UnityEditor.TestRunner`.
- FIRST GREEN ANDROID BUILD: run 13 (commit `5aa5e46`) — APK built in 638s
  and passed `verify-android`. Windows image flavor is `windows-mono`
  (NOT `windows`/`windows-il2cpp` — probe 404s).
- FIRST FULLY GREEN PIPELINE + FIRST RELEASE: run 18 (commit `6040041`) —
  validator, EditMode, PlayMode, Android (33 MB APK), Windows, verify, and
  the `build-18` pre-release all green. (Build log "751 MB" is totalSize
  incl. symbols/intermediates; the shipped APK is 33 MB.)
- Windows releases ship as `APEX-World-Tour-Windows.zip` (exe + `_Data`);
  a bare exe cannot run (lesson from `build-18`).
- Docker runs as root, so everything Unity creates (`build/`, `Library/`,
  `*.log`, test XMLs) is root-owned: runner-side steps that WRITE into
  those paths must `sudo chown` first (run 19: zip died on EACCES). Reads
  are fine (world-readable) — uploads, greps, and summaries need nothing.
- PlayMode tests fail on ANY unhandled error log: validation `LogError`s
  fired during setup must be wrapped in `LogAssert.Expect` (run 19:
  `TrackPath.Awake` fires before test waypoints are assigned).
- Test job is BLOCKING (no job-level `continue-on-error`): masking let a
  real PlayMode failure ride into the `build-18` release unnoticed.
- FIRST VERIFIED-GREEN RUN: run 20 (commit `61d2622`) — validator 37/37,
  EditMode 17/17, PlayMode 4/4, Android APK 33 MB, Windows zip 34 MB
  (exe + `_Data`), `verify-android` green, release `build-20` published
  with both assets. This is the baseline every future run must match.
- Unity writes nothing to stdout when `-logFile` is set, so CI appends
  post-run diagnostics (XML extracts, error greps) to the captured docker
  logs; the failure reporter additionally greps whole unity logs for error
  lines. Never rely on console-only output.
- NEVER pass `-quit` with `-runTests` (Unity docs: unsupported; runs 5-14
  proved it exits after refresh with no tests and no XML). Unity exits on
  its own when the run finishes.
- `Handheld` (and other mobile-only APIs) MUST be wrapped in
  `#if UNITY_ANDROID || UNITY_IOS` — unguarded use compiles on Android but
  breaks the Windows player with CS0103 (run 14).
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
