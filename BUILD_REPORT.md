# APEX: WORLD TOUR — Build Report

## Environment truth (2027-01-01, sandbox)

- OS: Linux x86_64, no Unity Editor, no .NET SDK, no Android SDK, no Java.
- Network limited to github.com / npm / pypi — Unity Package Manager and
  Android SDK downloads are NOT available here.
- Consequence: **no local Unity build is possible in this environment.**
  Anything below marked "CI" runs on GitHub Actions runners.

## CI pipeline (`.github/workflows/ci.yml`)

1. `validate` job: Python repo validator (no Unity needed).
2. `test` job: `game-ci/unity-test-runner@v4` (EditMode + PlayMode).
3. `build-android` job: `game-ci/unity-builder@v4` → ARM64 AAB (+APK).
4. `build-windows` job: `game-ci/unity-builder@v4` → x64 build.
5. Artifacts uploaded per run; failing jobs block merge.

Required repository secrets (set by maintainer, never committed):

- `UNITY_LICENSE`, `UNITY_EMAIL`, `UNITY_PASSWORD`
- `ANDROID_KEYSTORE_BASE64`, `ANDROID_KEYSTORE_PASS`,
  `ANDROID_KEYALIAS_NAME`, `ANDROID_KEYALIAS_PASS`

Unity version for CI: `6000.0.x` (update `UNITY_VERSION` in workflow to the
exact LTS picked at Phase-1 exit; keep manifest + CI in sync).

## Build matrix

| Target | Config | Status | Artifact | FPS claim |
|---|---|---|---|---|
| Android ARM64 (AAB) | Development/Release | NOT BUILT YET | — | none (unmeasured) |
| Windows x64 | Release | NOT BUILT YET | — | none (unmeasured) |

## Reproducing locally (maintainer machine with Unity 6)

```sh
# Open project in Unity 6.0 LTS, run APEX → Project Setup → Run Full Setup,
# then APEX → Scene Builder → Build All Scenes.
# CLI (example, adjust paths/version):
/opt/Unity/Editor/Unity -batchmode -nographics -quit \
  -projectPath "$PWD" \
  -executeMethod Apex.Editor.ApexBuildScript.BuildAndroid \
  -logFile build-android.log
```

## History

- 2027-01-01: foundation committed; no builds produced yet. No build results
  are invented; this file updates only from real CI/local runs with log links.
