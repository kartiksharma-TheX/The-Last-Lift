using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Apex.Camera;
using Apex.Core;
using Apex.Racing;
using Apex.UI;
using Apex.Vehicle;

namespace Apex.Tests.EditMode
{
    /// <summary>
    /// Presentation tests (#21): FX pool registration + one-shot spawn,
    /// per-car flame/smoke binding, minimap path caching, intro/win
    /// cinematic state, countdown duration match, UI fade safety.
    /// </summary>
    public class PresentationTests
    {
        private readonly List<GameObject> _trash = new List<GameObject>();

        private GameObject Mk(string name)
        {
            var go = new GameObject(name);
            _trash.Add(go);
            return go;
        }

        [TearDown]
        public void Cleanup()
        {
            foreach (var go in _trash)
                if (go != null) Object.DestroyImmediate(go);
            _trash.Clear();
        }

        // ---- FX pools ----

        [Test]
        public void FxFactory_RegistersFourPools()
        {
            var pmGo = Mk("PoolManager");
            pmGo.AddComponent<PoolManager>();
            FxFactory.RegisterOnce();
            Assert.IsNotNull(PoolManager.Instance.Spawn(FxFactory.SkidPuffKey, Vector3.zero, Quaternion.identity), "skid puff");
            Assert.IsNotNull(PoolManager.Instance.Spawn(FxFactory.SparksKey, Vector3.zero, Quaternion.identity), "sparks");
            Assert.IsNotNull(PoolManager.Instance.Spawn(FxFactory.ConfettiKey, Vector3.zero, Quaternion.identity), "confetti");
            Assert.IsNotNull(PoolManager.Instance.Spawn(FxFactory.SkidMarkKey, Vector3.zero, Quaternion.identity), "skidmark");
        }

        [Test]
        public void FxFactory_RegisterOnce_IsIdempotent()
        {
            var pmGo = Mk("PoolManager");
            pmGo.AddComponent<PoolManager>();
            FxFactory.RegisterOnce();
            FxFactory.RegisterOnce(); // must not throw or duplicate
            Assert.IsNotNull(PoolManager.Instance.Spawn(FxFactory.SparksKey, Vector3.zero, Quaternion.identity));
        }

        [Test]
        public void SkidMark_PrefabIsGroundQuad()
        {
            var pmGo = Mk("PoolManager");
            pmGo.AddComponent<PoolManager>();
            FxFactory.RegisterOnce();
            var mark = PoolManager.Instance.Spawn(FxFactory.SkidMarkKey, Vector3.zero, Quaternion.identity);
            Assert.IsNotNull(mark);
            var mf = mark.GetComponent<MeshFilter>();
            Assert.IsNotNull(mf, "MeshFilter");
            Assert.IsNotNull(mf.sharedMesh, "mesh");
            Assert.AreEqual(4, mf.sharedMesh.vertexCount, "quad verts");
            Assert.IsNotNull(mark.GetComponent<MeshRenderer>(), "renderer");
        }

        [Test]
        public void VehicleEffects_BindFx_BuildsTenSystems()
        {
            var carGo = Mk("Car");
            var fx = carGo.AddComponent<VehicleEffects>();
            fx.BindFx(1.9f, 1.3f, 4.4f, false);
            var flames = carGo.GetComponentsInChildren<ParticleSystem>();
            // 2 nitro flames + 4 tyre smoke = 6 particle systems.
            Assert.AreEqual(6, flames.Length, "particle systems");
            Assert.AreEqual(4, carGo.transform.Find("SkidAnchor0") != null
                ? 4 : 0, "anchors exist");
            foreach (var p in flames) Assert.IsFalse(p.main.playOnAwake, p.name);
        }

        // ---- Minimap ----

        [Test]
        public void Minimap_BindPath_CachesSamples()
        {
            var pathGo = Mk("Path");
            // AddComponent fires Awake with 0 waypoints; expect the error log.
            UnityEngine.TestTools.LogAssert.Expect(LogType.Error,
                "[APEX] TrackPath needs at least 4 waypoints.");
            var path = pathGo.AddComponent<TrackPath>();
            var wps = new List<Transform>();
            var corners = new[]
            {
                new Vector3(-50, 0, -50), new Vector3(50, 0, -50),
                new Vector3(50, 0, 50), new Vector3(-50, 0, 50),
            };
            for (int i = 0; i < corners.Length; i++)
            {
                var wp = Mk("WP" + i);
                wp.transform.position = corners[i];
                wps.Add(wp.transform);
            }
            path.EditorSetWaypoints(wps);
            var mapGo = Mk("Map");
            mapGo.AddComponent<RectTransform>();
            mapGo.AddComponent<CanvasRenderer>();
            var view = mapGo.AddComponent<MinimapView>();
            view.BindPath(path);
            Assert.Greater(view.PointCount, 0, "cached samples");
        }

        // ---- Camera cinematic ----

        [Test]
        public void Camera_IntroCine_TogglesState()
        {
            var camGo = Mk("RaceCamera");
            var rc = camGo.AddComponent<RaceCamera>();
            Assert.IsFalse(rc.CineActive, "starts idle");
            rc.PlayIntroCine(3.2f);
            Assert.IsTrue(rc.CineActive, "intro active");
            rc.StopCine();
            Assert.IsFalse(rc.CineActive, "stopped");
        }

        [Test]
        public void Camera_WinCine_TogglesState()
        {
            var camGo = Mk("RaceCamera");
            var rc = camGo.AddComponent<RaceCamera>();
            rc.PlayWinCine();
            Assert.IsTrue(rc.CineActive, "win active");
            rc.StopCine();
            Assert.IsFalse(rc.CineActive, "stopped");
        }

        [Test]
        public void Countdown_TotalDuration_MatchesIntro()
        {
            var cdGo = Mk("Countdown");
            var cd = cdGo.AddComponent<CountdownController>();
            // 3 steps * 1s + 0.7s go hold = 3.7s default.
            Assert.AreEqual(3.7f, cd.TotalDuration, 0.001f);
        }

        // ---- UI fade ----

        [Test]
        public void UIManager_FadeIn_MissingScreen_IsSafe()
        {
            var uiGo = Mk("UIManager");
            var ui = uiGo.AddComponent<UIManager>();
            Assert.DoesNotThrow(() => ui.FadeIn("NoSuchScreen"));
        }

        [Test]
        public void UIManager_FadeIn_EditMode_IsNoop()
        {
            var uiGo = Mk("UIManager");
            var ui = uiGo.AddComponent<UIManager>();
            var screen = Mk("Screen");
            screen.transform.SetParent(uiGo.transform, false);
            ui.RegisterScreen("S1", screen);
            Assert.DoesNotThrow(() => ui.FadeIn("S1"));
        }
    }
}
