#!/usr/bin/env python3
"""APEX repo validator — runs without Unity.

Checks: folder structure, docs, JSON data schemas, package manifest,
C# hygiene (brace balance, namespace, UnityEditor leakage), CI presence.
Exit 0 = PASS, 1 = FAIL. Prints a human-readable report.
"""
import json
import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
PASS, FAIL = "PASS", "FAIL"
results = []


def check(name, ok, detail=""):
    results.append((name, PASS if ok else FAIL, detail))
    return ok


def rd(path):
    with open(os.path.join(ROOT, path), encoding="utf-8") as f:
        return f.read()


def main():
    # 1. Structure
    required_dirs = [
        "Assets/APEX/Scripts/Core", "Assets/APEX/Scripts/Vehicle",
        "Assets/APEX/Scripts/Physics", "Assets/APEX/Scripts/Racing",
        "Assets/APEX/Scripts/AI", "Assets/APEX/Scripts/Gameplay",
        "Assets/APEX/Scripts/Garage", "Assets/APEX/Scripts/Customization",
        "Assets/APEX/Scripts/Progression", "Assets/APEX/Scripts/UI",
        "Assets/APEX/Scripts/Audio", "Assets/APEX/Scripts/Camera",
        "Assets/APEX/Scripts/Mobile", "Assets/APEX/Scripts/Editor",
        "Assets/APEX/Data/Cars", "Assets/APEX/Data/Tracks",
        "Assets/APEX/Data/Events", "Assets/APEX/Data/AI",
        "Assets/APEX/Data/Upgrades", "Assets/Tests/EditMode",
        "Assets/Tests/PlayMode", "Packages", "ProjectSettings",
        ".github/workflows", "Tools",
    ]
    missing = [d for d in required_dirs if not os.path.isdir(os.path.join(ROOT, d))]
    check("folder-structure", not missing, f"missing={missing}" if missing else f"{len(required_dirs)} dirs ok")

    for doc in ["README.md", "GAME_DESIGN_DOCUMENT.md", "TECHNICAL_ARCHITECTURE.md",
                "ASSET_MANIFEST.md", "DEVELOPMENT_ROADMAP.md", "TEST_REPORT.md",
                "BUILD_REPORT.md", "CHANGELOG.md", ".gitignore", ".gitattributes",
                "Packages/manifest.json", "ProjectSettings/ProjectVersion.txt",
                ".github/workflows/ci.yml"]:
        check(f"doc:{doc}", os.path.isfile(os.path.join(ROOT, doc)))

    # 2. Manifest
    try:
        manifest = json.loads(rd("Packages/manifest.json"))
        deps = manifest.get("dependencies", {})
        need = ["com.unity.render-pipelines.universal", "com.unity.inputsystem",
                "com.unity.addressables", "com.unity.cinemachine",
                "com.unity.test-framework"]
        missing_dep = [d for d in need if d not in deps]
        check("packages:required-deps", not missing_dep,
              f"missing={missing_dep}" if missing_dep else f"{len(deps)} deps")
        # Unity 6 ships engine types as builtin module packages: without them
        # the compile fails with CS1069 (AudioModule etc). Never remove these.
        need_mods = ["com.unity.modules.audio", "com.unity.modules.jsonserialize",
                     "com.unity.modules.particlesystem", "com.unity.modules.physics"]
        missing_mod = [d for d in need_mods if d not in deps]
        check("packages:engine-modules", not missing_mod,
              f"missing={missing_mod}" if missing_mod else "audio/json/particles/physics")
    except Exception as ex:
        check("packages:required-deps", False, str(ex))
        check("packages:engine-modules", False, str(ex))

    # 3. JSON data schemas
    try:
        roster = json.loads(rd("Assets/APEX/Data/Cars/roster.json"))["vehicles"]
        ids = [c["id"] for c in roster]
        ok = len(roster) == 12 and len(set(ids)) == 12 and "ST-01" in ids and "HY-01" in ids
        ok = ok and all(150 <= c["topSpeedKmh"] <= 420 for c in roster)
        ok = ok and any(c["price"] == 0 for c in roster)
        check("data:roster", ok, f"{len(roster)} cars")
        # Handling pass (#6): every row states every tuning key, so no car
        # silently falls back to shared defaults; abs is an explicit bool.
        hkeys = ["massKg", "power", "drag", "rolling", "yawResponse", "steerSpeed",
                 "driftInitiateKmh", "driftBoost", "counterSteer", "driftGripMult",
                 "nitroBurn", "nitroRegenDrift", "nitroRegenAir", "abs"]
        hok = all(all(k in c for k in hkeys) for c in roster)
        hok = hok and all(isinstance(c["abs"], bool) for c in roster)
        hok = hok and all(len(c["power"]) >= 4 and len(c["power"]) % 2 == 0 for c in roster)
        hok = hok and all(2.0 <= c["zeroToHundred"] <= 10.0 for c in roster)
        check("data:roster-handling", hok, "14 tuning keys x 12 rows")
    except Exception as ex:
        check("data:roster", False, str(ex))
        check("data:roster-handling", False, str(ex))

    try:
        rivals = json.loads(rd("Assets/APEX/Data/AI/rivals.json"))["rivals"]
        ids = [r["id"] for r in rivals]
        ok = len(rivals) == 9 and len(set(ids)) == 9
        keys = ["skill", "aggression", "overtake", "defensive", "drift", "nitro", "mistakes", "shortcut"]
        ok = ok and all(0.0 <= r[k] <= 1.0 for r in rivals for k in keys)
        ok = ok and all(-1.0 <= r["line"] <= 1.0 and r["rubberband"] <= 0.05 for r in rivals)
        boss = [r for r in rivals if r["personality"] == "EliteBoss"]
        ok = ok and len(boss) == 1 and boss[0]["rubberband"] == 0
        check("data:rivals", ok, f"{len(rivals)} rivals")
    except Exception as ex:
        check("data:rivals", False, str(ex))

    try:
        tracks = json.loads(rd("Assets/APEX/Data/Tracks/tracks.json"))["tracks"]
        ok = len(tracks) == 12 and sum(1 for t in tracks if t["status"] == "playable_first") == 1
        ok = ok and tracks[0]["id"] == "MAP01" and all(t["lengthM"] > 1000 for t in tracks)
        ok = ok and sum(1 for t in tracks if t["status"] == "playable") == 11
        check("data:tracks", ok, f"{len(tracks)} tracks, 11 + first playable")
    except Exception as ex:
        check("data:tracks", False, str(ex))

    try:
        up = json.loads(rd("Assets/APEX/Data/Upgrades/upgrades.json"))
        cats = up["categories"]
        ok = len(cats) == 7 and all(len(c["costs"]) == 5 for c in cats)
        ok = ok and all(all(b > a for a, b in zip(c["costs"], c["costs"][1:])) for c in cats)
        check("data:upgrades", ok, f"{len(cats)} categories x5")
    except Exception as ex:
        check("data:upgrades", False, str(ex))

    try:
        ch1 = json.loads(rd("Assets/APEX/Data/Events/career_chapter1.json"))
        ok = ch1["chapter"] == 1 and len(ch1["events"]) >= 4
        modes = {e["mode"] for e in ch1["events"]}
        ok = ok and len(modes) >= 3
        check("data:career-ch1", ok, f"{len(ch1['events'])} events, {len(modes)} modes")

        ch2 = json.loads(rd("Assets/APEX/Data/Events/career_chapter2.json"))
        ch3 = json.loads(rd("Assets/APEX/Data/Events/career_chapter3.json"))
        ids = {t["id"] for t in tracks}
        weathers = set(re.findall(r'\["([a-z_]+)"\] = new Preset',
                                  rd("Assets/APEX/Scripts/Racing/WeatherController.cs")))
        cok = ch2["chapter"] == 2 and ch3["chapter"] == 3
        cok = cok and len(ch2["events"]) == 6 and len(ch3["events"]) == 6
        evs = ch2["events"] + ch3["events"]
        cok = cok and all(e["trackId"] in ids for e in evs)
        cok = cok and all(e.get("weather", "clear_night") in weathers for e in evs)
        cok = cok and len({e["eventId"] for e in evs}) == 12
        check("data:career-ch23", cok, "ch2+ch3: 12 events, valid tracks/weathers")

        ch4 = json.loads(rd("Assets/APEX/Data/Events/career_chapter4.json"))
        evs4 = ch4["events"]
        c4ok = ch4["chapter"] == 4 and len(evs4) == 6
        c4ok = c4ok and all(e["trackId"] in ids for e in evs4)
        c4ok = c4ok and all(e.get("weather", "clear_night") in weathers for e in evs4)
        c4ok = c4ok and len({e["eventId"] for e in evs + evs4}) == 18
        check("data:career-ch4", c4ok, "ch4: 6 events, valid tracks/weathers/ids")
    except Exception as ex:
        check("data:career-ch1", False, str(ex))
        check("data:career-ch23", False, str(ex))
        check("data:career-ch4", False, str(ex))

    # 4. C# hygiene
    cs_files = []
    for dirpath, _, filenames in os.walk(os.path.join(ROOT, "Assets")):
        for fn in filenames:
            if fn.endswith(".cs"):
                cs_files.append(os.path.join(dirpath, fn))
    check("csharp:count", len(cs_files) >= 25, f"{len(cs_files)} files")

    bad_balance, bad_ns, editor_leak = [], [], []
    for fp in cs_files:
        src = open(fp, encoding="utf-8").read()
        if src.count("{") != src.count("}"):
            bad_balance.append(os.path.relpath(fp, ROOT))
        if src.count("(") != src.count(")"):
            bad_balance.append(os.path.relpath(fp, ROOT) + " (parens)")
        if "namespace Apex" not in src:
            bad_ns.append(os.path.relpath(fp, ROOT))
        rel = os.path.relpath(fp, ROOT).replace(os.sep, "/")
        # EditMode tests are editor-side by nature; PlayMode tests ship to
        # devices, so UnityEditor stays banned there and in runtime code.
        editor_side = "/Editor/" in rel or "/Tests/EditMode/" in rel
        if "UnityEditor" in src and not editor_side:
            if "#if UNITY_EDITOR" not in src:
                editor_leak.append(rel)
    try:
        vib = rd("Assets/APEX/Scripts/Mobile/MobileInputManager.cs")
        check("csharp:handheld-guarded",
              "Handheld" not in vib or "#if UNITY_ANDROID" in vib,
              "mobile-only API must be platform-guarded (Windows CS0103)")
    except Exception as ex:
        check("csharp:handheld-guarded", False, str(ex))
    check("csharp:brace-balance", not bad_balance, "; ".join(bad_balance) if bad_balance else "ok")
    # Unqualified Camera.* inside Apex.* namespaces resolves to Apex.Camera
    # (CS0234, run-36 era): runtime code must say UnityEngine.Camera.
    bad_cam = []
    for fp in cs_files:
        rel = os.path.relpath(fp, ROOT)
        if "/Editor/" in rel.replace(os.sep, "/") or "/Tests/" in rel.replace(os.sep, "/"):
            continue
        src = open(fp, encoding="utf-8").read()
        for i, line in enumerate(src.split("\n"), 1):
            code = line.split("//")[0]
            if "UnityEngine.Camera" in code or "RaceCamera" in code or "Apex.Camera" in code:
                continue
            if re.search(r"(?<![\w.])Camera\s*\.", code):
                bad_cam.append(f"{rel}:{i}")
    check("csharp:camera-qualified", not bad_cam, "; ".join(bad_cam) if bad_cam else "ok")
    check("csharp:namespace", not bad_ns, "; ".join(bad_ns) if bad_ns else "ok")
    check("csharp:no-editor-leak", not editor_leak, "; ".join(editor_leak) if editor_leak else "ok")

    # 5. Key systems present
    key_files = [
        "Assets/APEX/Scripts/Core/GameManager.cs",
        "Assets/APEX/Scripts/Core/EventBus.cs",
        "Assets/APEX/Scripts/Core/ObjectPool.cs",
        "Assets/APEX/Scripts/Core/SaveSystem/SaveSystem.cs",
        "Assets/APEX/Scripts/Vehicle/VehicleData.cs",
        "Assets/APEX/Scripts/Vehicle/VehicleController.cs",
        "Assets/APEX/Scripts/Vehicle/NitroSystem.cs",
        "Assets/APEX/Scripts/Vehicle/EngineAudio.cs",
        "Assets/APEX/Scripts/Racing/TrackPath.cs",
        "Assets/APEX/Scripts/Racing/RacePositionTracker.cs",
        "Assets/APEX/Scripts/Racing/RaceConfig.cs",
        "Assets/APEX/Scripts/Racing/RaceRules.cs",
        "Assets/APEX/Scripts/Racing/RaceManager.cs",
        "Assets/APEX/Scripts/AI/AIRivalData.cs",
        "Assets/APEX/Scripts/AI/AIDriver.cs",
        "Assets/APEX/Scripts/Garage/GarageManager.cs",
        "Assets/APEX/Scripts/Customization/CustomizationManager.cs",
        "Assets/APEX/Scripts/Progression/ProgressionManager.cs",
        "Assets/APEX/Scripts/UI/UIManager.cs",
        "Assets/APEX/Scripts/UI/HUDController.cs",
        "Assets/APEX/Scripts/Audio/AudioManager.cs",
        "Assets/APEX/Scripts/Camera/RaceCamera.cs",
        "Assets/APEX/Scripts/Mobile/MobileInputManager.cs",
        "Assets/APEX/Scripts/Gameplay/PlayerDriver.cs",
        "Assets/APEX/Scripts/Gameplay/RaceSelection.cs",
        "Assets/APEX/Scripts/Gameplay/RaceBootstrap.cs",
        "Assets/APEX/Scripts/Garage/GarageBootstrap.cs",
        "Assets/APEX/Scripts/Vehicle/VehicleDatabase.cs",
        "Assets/APEX/Scripts/Vehicle/CarFactory.cs",
        "Assets/APEX/Scripts/Vehicle/CarModelBuilder.cs",
        "Assets/APEX/Scripts/Vehicle/VehicleRoster.cs",
        "Assets/Tests/EditMode/CarModelBuilderTests.cs",
        "Assets/Tests/EditMode/RosterTests.cs",
        "Assets/Tests/PlayMode/HandlingTests.cs",
        "Assets/Tests/PlayMode/TouchDriveTests.cs",
        "Assets/APEX/Scripts/AI/RivalDatabase.cs",
        "Assets/APEX/Scripts/UI/UiFactory.cs",
        "Assets/APEX/Scripts/UI/CareerUIController.cs",
        "Assets/APEX/Scripts/UI/CreditsUIController.cs",
        "Assets/APEX/Scripts/UI/SettingsUIController.cs",
        "Assets/APEX/Scripts/UI/PauseMenuController.cs",
        "Assets/APEX/Scripts/UI/ResultsUIController.cs",
        "Assets/APEX/Scripts/UI/GarageUIController.cs",
        "Assets/APEX/Scripts/Editor/ApexProjectSetup.cs",
        "Assets/APEX/Scripts/Editor/ApexBuildScript.cs",
        "Assets/APEX/Scripts/Editor/DataImporter.cs",
        "Assets/APEX/Scripts/Editor/MenuUIBuilder.cs",
        "Assets/APEX/Scripts/Editor/RaceUIBuilder.cs",
        "Assets/APEX/Scripts/Editor/GarageUIBuilder.cs",
        "Assets/Tests/EditMode/Apex.EditModeTests.asmdef",
        "Assets/Tests/PlayMode/Apex.PlayModeTests.asmdef",
        "Assets/Tests/EditMode/TokyoTrackBuilderTests.cs",
        "Assets/Tests/EditMode/TrackerTests.cs",
        "Assets/Tests/EditMode/AIRangeTests.cs",
        "Assets/Tests/PlayMode/GridRaceTests.cs",
        "Assets/Tests/PlayMode/ModeMatrixTests.cs",
        "Assets/APEX/Scripts/Audio/SynthEngine.cs",
        "Assets/Tests/EditMode/SynthTests.cs",
        "Assets/Tests/EditMode/FreeAssetsTests.cs",
        "Assets/Tests/PlayMode/AudioTests.cs",
        "Assets/APEX/Scripts/Editor/TrackLayouts.cs",
        "Assets/APEX/Scripts/Editor/TrackArtSpec.cs",
        "Assets/APEX/Scripts/Editor/TrackMeshData.cs",
        "Assets/APEX/Scripts/Editor/TrackProps.cs",
        "Assets/APEX/Scripts/Racing/WeatherController.cs",
        "Assets/Tests/EditMode/TrackBuilderTests.cs",
        "Assets/Tests/EditMode/WeatherTests.cs",
        "Assets/APEX/Scripts/Vehicle/FxFactory.cs",
        "Assets/Tests/EditMode/PresentationTests.cs",
        "Assets/APEX/Scripts/Apex.asmdef",
        "Assets/APEX/Scripts/Editor/Apex.Editor.asmdef",
        "Assets/APEX/Scripts/Editor/TokyoTrackBuilder.cs",
        "Assets/APEX/Scripts/Vehicle/ExternalCarBody.cs",
        "Assets/APEX/Scripts/Editor/TrackTextures.cs",
        "Assets/Tests/EditMode/ContentBlastTests.cs",
        "Assets/APEX/Scripts/Editor/TrackNature.cs",
        "Assets/Tests/EditMode/NatureTests.cs",
        "Assets/APEX/Scripts/Core/PipelineBoot.cs",
        "Assets/APEX/Scripts/Editor/PipelineSetup.cs",
        "Assets/APEX/Scripts/Camera/RacePostFx.cs",
        "Assets/APEX/Scripts/Editor/PostFxBuilder.cs",
        "Assets/Tests/EditMode/PostFxTests.cs",
        "Assets/Tests/PlayMode/PostFxPlayTests.cs",
    ]
    missing_sys = [f for f in key_files if not os.path.isfile(os.path.join(ROOT, f))]
    check("systems:all-present", not missing_sys,
          f"missing={missing_sys}" if missing_sys else f"{len(key_files)} systems")

    # 5b-ii. World expansion (#20, #27): 12 layouts + 12 specs + scenes.
    try:
        layouts = rd("Assets/APEX/Scripts/Editor/TrackLayouts.cs")
        specs = rd("Assets/APEX/Scripts/Editor/TrackArtSpec.cs")
        setup = rd("Assets/APEX/Scripts/Editor/ApexProjectSetup.cs")
        ok = len(re.findall(r'\["(MAP\d+)"\] = new Layout', layouts)) == 12
        ok = ok and len(re.findall(r'TrackId = "(MAP\d+)"', specs)) == 12
        ok = ok and "BuildRaceScene(string trackId)" in setup
        ok = ok and "TrackLayouts.TrackIds" in setup
        ok = ok and "WeatherController" in setup
        check("systems:world-expansion", ok, "12 layouts + 12 specs + scene loop")
    except Exception as ex:
        check("systems:world-expansion", False, str(ex))

    # 5b-iii. Presentation II (#21): FX pools + cine + fades + minimap hooks.
    try:
        fx = rd("Assets/APEX/Scripts/Vehicle/FxFactory.cs")
        vfx = rd("Assets/APEX/Scripts/Vehicle/VehicleEffects.cs")
        cam = rd("Assets/APEX/Scripts/Camera/RaceCamera.cs")
        racemgr = rd("Assets/APEX/Scripts/Racing/RaceManager.cs")
        ui = rd("Assets/APEX/Scripts/UI/UIManager.cs")
        mmap = rd("Assets/APEX/Scripts/UI/MinimapView.cs")
        ok = all(k in fx for k in ["SkidPuff", "Sparks", "Confetti", "SkidMark"])
        ok = ok and "RegisterOnce" in fx and "RegisterOnce" in vfx
        ok = ok and "BindFx" in vfx and "PlayFinish" in vfx
        ok = ok and "PlayIntroCine" in cam and "PlayWinCine" in cam
        ok = ok and "PlayIntroCine" in racemgr and "PlayWinCine" in racemgr
        ok = ok and "TotalDuration" in rd("Assets/APEX/Scripts/Racing/CountdownController.cs")
        ok = ok and "FadeIn" in ui
        ok = ok and "PointCount" in mmap and "BindPath" in mmap
        check("systems:presentation", ok, "fx pools + cine hooks + fades + minimap")
    except Exception as ex:
        check("systems:presentation", False, str(ex))

    # 5b-iv. Content blast (#27): licensed meshes + music + textures + ch4.
    try:
        ken = os.listdir(os.path.join(ROOT, "Assets/APEX/Resources/CarMeshes/Kenney"))
        ktex = os.listdir(os.path.join(ROOT, "Assets/APEX/Resources/CarMeshes/Kenney/Textures"))
        mus = os.listdir(os.path.join(ROOT, "Assets/APEX/Resources/Audio/Music"))
        ok = sum(1 for f in ken if f.endswith(".obj")) >= 11
        ok = ok and "LICENSE-Kenney-CarKit.txt" in ken and "colormap.png" in ktex
        ok = ok and "menu_calm.ogg" in mus and "LICENSE-CCBY3-HorrorPen.txt" in mus
        ok = ok and "career_chapter4" in rd("Assets/APEX/Scripts/Editor/DataImporter.cs")
        ok = ok and "ExternalCarBody" in rd("Assets/APEX/Scripts/Vehicle/CarFactory.cs")
        ok = ok and "MeshId" in rd("Assets/APEX/Scripts/Vehicle/VehicleRoster.cs")
        mgr27 = rd("Assets/APEX/Scripts/Audio/AudioManager.cs")
        ok = ok and all(k in mgr27 for k in ["PlayRaceMusicForTrack", "PlayBossMusic",
                                             "PlayGarageMusic", "PlayVictoryMusic"])
        ok = ok and "EnsureBakedAssets" in rd("Assets/APEX/Scripts/Editor/TrackTextures.cs")
        ok = ok and "EnsureBakedAssets" in rd("Assets/APEX/Scripts/Editor/ApexProjectSetup.cs")
        ok = ok and "TrackTextures.AsphaltDetail" in rd("Assets/APEX/Scripts/Editor/TrackMeshData.cs")
        check("systems:content-blast", ok, "kenney + menu_calm + ch4 + soundtrack + texengine")
    except Exception as ex:
        check("systems:content-blast", False, str(ex))

    # 5b-v. Premium nature + car detail (#30): sakura avenue, tree v2,
    # foliage textures/materials, carrier wheel rigs, mirrors/fin/tips.
    try:
        nat = rd("Assets/APEX/Scripts/Editor/TrackNature.cs")
        artspec = rd("Assets/APEX/Scripts/Editor/TrackArtSpec.cs")
        tex = rd("Assets/APEX/Scripts/Editor/TrackTextures.cs")
        meshdata = rd("Assets/APEX/Scripts/Editor/TrackMeshData.cs")
        props = rd("Assets/APEX/Scripts/Editor/TrackProps.cs")
        cmb = rd("Assets/APEX/Scripts/Vehicle/CarModelBuilder.cs")
        vc = rd("Assets/APEX/Scripts/Vehicle/VehicleController.cs")
        xbody = rd("Assets/APEX/Scripts/Vehicle/ExternalCarBody.cs")
        ok = all(k in nat for k in ["AddSakura", "BuildSakuraAvenue", "BuildPetalFall",
                                    "AddPineV2", "AddPalmV2"])
        ok = ok and "Sakura = 1 << 7" in artspec
        ok = ok and "PropSet.Skyline | PropSet.Sakura" in artspec
        ok = ok and all(k in tex for k in ["BlossomSprite", "FrondSprite", "PaintBark",
                                           "blossom_sprite", "frond_sprite", "bark_detail"])
        ok = ok and "Cutout(" in meshdata and "Blossom" in meshdata and "Frond" in meshdata
        ok = ok and "BuildSakuraAvenue" in props and "PropsBlossom" in props
        ok = ok and "AddPalm(" not in props and "AddPine(" not in props
        ok = ok and all(k in cmb for k in ["Carrier_", "BrakeDisc_", "Caliper", "MirrorGlass",
                                           "AntennaFin", "CanardL", "_Tip", "_Bore"])
        ok = ok and "Carrier" in vc and "Carrier_" in xbody
        check("systems:nature", ok, "sakura + tree-v2 + foliage mats + carrier rigs + trim")
    except Exception as ex:
        check("systems:nature", False, str(ex))

    # 5b-vi. Pipeline rescue + cinematic post (#31): URP assets generated
    # pre-build, runtime assign at boot, per-theme volumes, trauma.
    try:
        boot = rd("Assets/APEX/Scripts/Core/PipelineBoot.cs")
        pipeset = rd("Assets/APEX/Scripts/Editor/PipelineSetup.cs")
        gm = rd("Assets/APEX/Scripts/Core/GameManager.cs")
        build = rd("Assets/APEX/Scripts/Editor/ApexBuildScript.cs")
        pfx = rd("Assets/APEX/Scripts/Editor/PostFxBuilder.cs")
        rpfx = rd("Assets/APEX/Scripts/Camera/RacePostFx.cs")
        rcam = rd("Assets/APEX/Scripts/Camera/RaceCamera.cs")
        ebus = rd("Assets/APEX/Scripts/Core/EventBus.cs")
        ok = all(k in boot for k in ["Pipeline/ApexURP", "QualitySettings.renderPipeline",
                                     "IsUrpActive", "EnsureAssigned"])
        ok = ok and all(k in pipeset for k in ["ApexRenderer.asset", "ApexURP.asset",
                                               "m_RendererDataList", "RendererHasPostData"])
        ok = ok and "PipelineBoot.EnsureAssigned" in gm
        ok = ok and build.index("PipelineSetup.EnsurePipelineAssets") < build.index("BuildAllScenes")
        ok = ok and all(k in pfx for k in ["VolumeProfile", "Bloom", "Vignette",
                                           "ChromaticAberration", "renderPostProcessing"])
        ok = ok and all(k in rpfx for k in ["ComputeChroma", "ComputeBloom", "ComputeVignette",
                                            "CrashEvent", "RaceFinishedEvent"])
        ok = ok and all(k in rcam for k in ["AddTrauma", "CrashEvent", "_trauma"])
        ok = ok and "CrashEvent" in ebus
        ok = ok and "BloomStrength" in specs and "VignetteStrength" in specs
        ok = ok and "RacePostFx" in rd("Assets/APEX/Scripts/Gameplay/RaceBootstrap.cs")
        apex_refs = json.loads(rd("Assets/APEX/Scripts/Apex.asmdef"))["references"]
        ed_refs = json.loads(rd("Assets/APEX/Scripts/Editor/Apex.Editor.asmdef"))["references"]
        ok = ok and "Unity.RenderPipelines.Universal.Runtime" in apex_refs
        ok = ok and "Unity.RenderPipelines.Universal.Runtime" in ed_refs
        ok = ok and "Unity.RenderPipelines.Core.Runtime" in apex_refs
        ok = ok and "Unity.RenderPipelines.Core.Runtime" in ed_refs
        check("systems:post", ok, "urp rescue + volumes + postfx + trauma + refs")
    except Exception as ex:
        check("systems:post", False, str(ex))

    # 5b. Procedural audio bank (#18): every consumer-facing clip exists,
    # the synth renders 22.05kHz mono, event stings subscribe, and the engine
    # loop builds after car data loads (Start, not Awake).
    try:
        synth = rd("Assets/APEX/Scripts/Audio/SynthEngine.cs")
        mgr = rd("Assets/APEX/Scripts/Audio/AudioManager.cs")
        eng = rd("Assets/APEX/Scripts/Vehicle/EngineAudio.cs")
        bank = ["EngineLoop", "SkidLoop", "WindLoop", "NitroLoop", "Thud(",
                "WinSting", "LoseSting", "Chime", "DropSting", "MenuMusic", "RaceMusic",
                "RaceMusic2", "BossMusic", "VictoryMusic", "GarageMusic"]
        ok = all(b in synth for b in bank)
        ok = ok and "Rate = 22050" in synth and "len, 1, Rate, false" in synth
        ok = ok and "PROC_" not in mgr and "PROC_" not in eng
        subs = ["CountdownTickEvent", "RaceFinishedEvent", "EliminationEvent", "LapEvent"]
        ok = ok and all(s in mgr for s in subs)
        ok = ok and "SynthEngine.EngineLoop" in eng.split("void Start")[1]
        check("audio:synth-bank", ok, "15 voices, 22.05kHz mono, 4 event subs, per-car loops")
    except Exception as ex:
        check("audio:synth-bank", False, str(ex))

    # 5c. Free-licensed asset pack (#19): fonts + SFX present with license
    # texts, manager resolves via Resources, UI defaults to the OFL font.
    try:
        fonts = os.listdir(os.path.join(ROOT, "Assets/APEX/Resources/Fonts"))
        sfx = os.listdir(os.path.join(ROOT, "Assets/APEX/Resources/Audio/SFX"))
        ok = sum(1 for f in fonts if f.endswith(".ttf")) == 2 and "OFL.txt" in fonts
        ok = ok and sum(1 for f in sfx if f.endswith(".wav")) == 17
        ok = ok and sum(1 for f in sfx if f.endswith(".mp3")) == 5
        ok = ok and "LICENSE-CC0-afgs" in sfx and "LICENSE-npm-game-sound-effects" in sfx
        mgr = rd("Assets/APEX/Scripts/Audio/AudioManager.cs")
        ui = rd("Assets/APEX/Scripts/UI/UiFactory.cs")
        ok = ok and "Audio/SFX/" in mgr and "Audio/Music/" in mgr
        ok = ok and "Fonts/ChakraPetch-Bold" in ui and "Fonts/ChakraPetch-SemiBold" in ui
        check("assets:free-pack", ok, "2 fonts + 22 sfx + 3 licenses, wired")
    except Exception as ex:
        check("assets:free-pack", False, str(ex))

    # 5d. Test assemblies must reference the game assembly (else CS0234) and
    # the PlayMode suite must NOT be Editor-only (else it runs as EditMode).
    try:
        edit = json.loads(rd("Assets/Tests/EditMode/Apex.EditModeTests.asmdef"))
        play = json.loads(rd("Assets/Tests/PlayMode/Apex.PlayModeTests.asmdef"))
        check("tests:asmdef-refs",
              "Apex" in edit.get("references", []) and "Apex" in play.get("references", []))
        check("tests:playmode-platforms",
              "Editor" not in play.get("includePlatforms", []),
              f"include={play.get('includePlatforms', [])}")
    except Exception as ex:
        check("tests:asmdef-refs", False, str(ex))
        check("tests:playmode-platforms", False, str(ex))

    # 6. CI mentions required pieces + proven-licence guardrails
    try:
        ci = rd(".github/workflows/ci.yml")
        ok = all(s in ci for s in ["ci_probe_image.sh", "unity_entrypoint.sh",
                                   "validate.py", "Android", "runTests"])
        check("ci:jobs", ok)
        ci_code = "\n".join(
            line for line in ci.splitlines()
            if not line.strip().startswith("#"))
        check("ci:proven-licence-recipe",
              "unity-builder" not in ci_code and "unity-test-runner" not in ci_code
              and "UNITY_LICENSE" not in ci_code
              and "cancel-in-progress: false" in ci,
              "direct docker, no game-ci actions, no UNITY_LICENSE, never-cancel")
        # -quit is documented-unsupported with -runTests (runs 5-14: no XML);
        # it must appear ONLY on non-test invocations: 2 player builds +
        # 3 data imports (#6). Never beside -runTests.
        check("ci:no-quit-on-runtests", ci_code.count("-quit") == 5,
              f"{ci_code.count('-quit')} -quit flags (expect 5: 2 builds + 3 imports)")
        # Zero .assets are versioned, so every Unity job must import data
        # first or no race can start (missing VehicleDatabase). Exactly 3
        # import invocations: test, android, windows.
        check("ci:import-data", ci_code.count("DataImporter.ImportAll") == 3,
              f"{ci_code.count('DataImporter.ImportAll')} import steps (expect 3)")
        # Release must pass assets space-safely and pin the tag to the built
        # commit (run 16: word-splitting on "APEX World Tour.exe" failed it).
        check("ci:release-assets-safe",
              '"${ASSETS[@]}"' in ci_code and "--target" in ci_code
              and "*.zip" in ci_code,
              "space-safe assets, pinned target, windows ships as zip")
        # The failure reporter must cover the release job too (run 17: the
        # needs edit was lost, release failed silently with no issue filed).
        check("ci:report-covers-release",
              "needs: [test, build-android, build-windows, verify-android, release]" in ci_code)
        # Tests must BLOCK releases: job-level continue-on-error masked a
        # real PlayMode failure in run 18. Exactly 2 survive (the docker
        # steps, so both modes always run and capture diagnostics).
        check("ci:tests-blocking",
              ci_code.count("continue-on-error: true") == 2,
              f"{ci_code.count('continue-on-error: true')} (expect 2, docker steps only)")
        # Run 24: compile errors produced a zero-test XML that a failures-only
        # gate passed. The gate must require >=1 test ran + no CS errors.
        check("ci:test-gate-detects-compile-errors",
              'testcasecount="[1-9]' in ci_code and "error CS[0-9]+" in ci_code,
              "zero-test and CS-error gate present")
        check("ci:apk-size-budget", "1073741824" in ci and "OVER 1GB BUDGET" in ci,
              "verify-android fails past 1GB")
        for script in ["Tools/unity_entrypoint.sh", "Tools/ci_probe_image.sh"]:
            fp = os.path.join(ROOT, script)
            check(f"ci:script-{os.path.basename(script)}",
                  os.path.isfile(fp) and os.access(fp, os.X_OK),
                  "exists + executable")
    except Exception as ex:
        check("ci:jobs", False, str(ex))
        check("ci:proven-licence-recipe", False, str(ex))

    # Report
    print("=" * 64)
    print("APEX repo validator")
    print("=" * 64)
    failed = 0
    for name, status, detail in results:
        mark = "ok " if status == PASS else "FAIL"
        print(f"[{mark}] {name}" + (f" — {detail}" if detail else ""))
        if status == FAIL:
            failed += 1
    print("=" * 64)
    print(f"{len(results) - failed}/{len(results)} checks passed")
    return 1 if failed else 0


if __name__ == "__main__":
    sys.exit(main())
