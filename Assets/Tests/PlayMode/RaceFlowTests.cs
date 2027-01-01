using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Apex.Racing;
using Apex.Vehicle;

namespace Apex.Tests.PlayMode
{
    /// <summary>
    /// PlayMode smoke tests: track projection, nitro math, countdown flow.
    /// Build minimal in-memory objects (no scenes required).
    /// </summary>
    public class RaceFlowTests
    {
        private TrackPath BuildOvalPath()
        {
            var root = new GameObject("TestPath");
            // AddComponent fires Awake synchronously while the waypoint list
            // is still empty, so TrackPath logs its <4-waypoint validation
            // error once before EditorSetWaypoints below fixes it. Expect it
            // or the runner fails the test on the unhandled error log.
            LogAssert.Expect(LogType.Error,
                "[APEX] TrackPath needs at least 4 waypoints.");
            var path = root.AddComponent<TrackPath>();
            var wps = new System.Collections.Generic.List<Transform>();
            Vector3[] oval =
            {
                new Vector3(0, 0, -100), new Vector3(100, 0, -60),
                new Vector3(100, 0, 60), new Vector3(0, 0, 100),
                new Vector3(-100, 0, 60), new Vector3(-100, 0, -60),
            };
            foreach (var p in oval)
            {
                var wp = new GameObject("WP").transform;
                wp.SetParent(root.transform);
                wp.position = p;
                wps.Add(wp);
            }
            path.EditorSetWaypoints(wps);
            return path;
        }

        [UnityTest]
        public IEnumerator TrackPath_Projection_Is_Continuous()
        {
            var path = BuildOvalPath();
            Assert.Greater(path.TotalLength, 200f);

            float prev = 0f;
            for (int i = 0; i <= 40; i++)
            {
                float d = path.TotalLength * i / 40f;
                Vector3 p = path.GetPointAtDistance(d);
                var proj = path.Project(p + Vector3.right * 2f);
                Assert.AreEqual(2f, Mathf.Abs(proj.Lateral), 1.5f, $"lateral at {d:F0}m");
                if (i > 0) Assert.GreaterOrEqual(proj.Distance, prev - 1f);
                prev = proj.Distance;
            }
            Object.Destroy(path.gameObject);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Nitro_Burns_And_Recharges()
        {
            var data = ScriptableObject.CreateInstance<VehicleData>();
            data.NitroCapacity = 100f;
            data.NitroBurnPerSec = 25f;
            data.NitroPowerMultiplier = 1.5f;
            data.NitroRechargeDrift = 14f;
            data.NitroRechargeAir = 18f;
            data.PerfectNitroWindow = 0.6f;
            data.PerfectNitroBonus = 1.35f;
            data.ShockwaveMultiplier = 2f;
            data.ShockwaveDuration = 2.5f;

            var go = new GameObject("NitroCar");
            var nitro = go.AddComponent<NitroSystem>();
            nitro.Configure(data, 0);
            float start = nitro.Amount;

            Assert.IsTrue(nitro.Activate());
            nitro.Tick(1f, false, false, 30f);
            Assert.Less(nitro.Amount, start, "burning must drain");
            Assert.Greater(nitro.CurrentMultiplier, 1f);

            nitro.Release();
            float afterBurn = nitro.Amount;
            nitro.Tick(1f, true, false, 30f); // drifting recharges
            Assert.Greater(nitro.Amount, afterBurn, "drift must recharge");

            Object.Destroy(go);
            Object.Destroy(data);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Nitro_Shockwave_Requires_Full_Meter()
        {
            var data = ScriptableObject.CreateInstance<VehicleData>();
            data.NitroCapacity = 100f;
            data.NitroBurnPerSec = 25f;
            data.NitroPowerMultiplier = 1.5f;
            data.ShockwaveMultiplier = 2f;
            data.ShockwaveDuration = 2.5f;
            data.PerfectNitroWindow = 0.6f;
            data.PerfectNitroBonus = 1.35f;

            var go = new GameObject("NitroCar2");
            var nitro = go.AddComponent<NitroSystem>();
            nitro.Configure(data, 0);
            Assert.IsFalse(nitro.TryShockwave(), "partial meter must not shockwave");

            nitro.EditorSetAmount(100f);
            Assert.IsTrue(nitro.TryShockwave());
            Assert.IsTrue(nitro.IsShockwave);
            nitro.Tick(3f, false, false, 40f);
            Assert.IsFalse(nitro.IsShockwave, "shockwave must end after duration");

            Object.Destroy(go);
            Object.Destroy(data);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Countdown_Fires_3_2_1_Go()
        {
            var go = new GameObject("Countdown");
            var cd = go.AddComponent<CountdownController>();
            int ticks = 0;
            bool goFired = false;
            void Handler(Apex.Core.CountdownTickEvent e)
            {
                ticks++;
                if (e.IsGo) goFired = true;
            }
            Apex.Core.EventBus.Subscribe<Apex.Core.CountdownTickEvent>(Handler);
            cd.Begin(null);
            float t = 0f;
            while (!goFired && t < 8f) { t += Time.deltaTime; yield return null; }
            Apex.Core.EventBus.Unsubscribe<Apex.Core.CountdownTickEvent>(Handler);
            Assert.IsTrue(goFired, "GO must fire");
            Assert.AreEqual(4, ticks, "3,2,1,GO = 4 ticks");
            Object.Destroy(go);
        }
    }
}
