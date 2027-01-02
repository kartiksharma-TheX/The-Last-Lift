using System.Collections.Generic;
using UnityEngine;

namespace Apex.Editor
{
    /// <summary>
    /// Canonical waypoint layouts for all 8 tracks (#20). Verified offline
    /// against the TrackPath Chaikin smoother: loop gaps under 40m, smoothed
    /// corners 130+ degrees (AI-safe), lengths 1-4km. Scenes bake these via
    /// BuildRaceScene; tests validate them without a scene.
    /// </summary>
    public static class TrackLayouts
    {
        public struct Layout
        {
            public string TrackId;
            public string Scene;
            public bool IsLoop;
            public float HalfWidth;
            public Vector3[] Points;
        }

        private static readonly Dictionary<string, Layout> Layouts = new Dictionary<string, Layout>
        {
            ["MAP01"] = new Layout
            {
                TrackId = "MAP01", Scene = "Race_TokyoNeon", IsLoop = true, HalfWidth = 9f,
                Points = new[]
                {
                    new Vector3(0f, 0f, -160f), new Vector3(120f, 0f, -140f),
                    new Vector3(180f, 0f, -40f), new Vector3(150f, 0f, 80f),
                    new Vector3(40f, 0f, 150f), new Vector3(-80f, 0f, 140f),
                    new Vector3(-170f, 0f, 60f), new Vector3(-150f, 0f, -80f),
                },
            },
            ["MAP02"] = new Layout
            {
                TrackId = "MAP02", Scene = "Race_DubaiDesert", IsLoop = true, HalfWidth = 9f,
                Points = new[]
                {
                    new Vector3(0f, 0f, -588f), new Vector3(168f, 0f, -576.8f),
                    new Vector3(350f, 0f, -560f), new Vector3(588f, 0f, -392f),
                    new Vector3(658f, 0f, -112f), new Vector3(532f, 0f, 140f),
                    new Vector3(588f, 0f, 392f), new Vector3(420f, 0f, 588f),
                    new Vector3(112f, 0f, 616f), new Vector3(-196f, 0f, 532f),
                    new Vector3(-252f, 0f, 308f), new Vector3(-448f, 0f, 252f),
                    new Vector3(-630f, 0f, 56f), new Vector3(-602f, 0f, -252f),
                    new Vector3(-392f, 0f, -448f), new Vector3(-210f, 0f, -553f),
                    new Vector3(-84f, 0f, -581f),
                },
            },
            ["MAP03"] = new Layout
            {
                TrackId = "MAP03", Scene = "Race_AlpinePass", IsLoop = false, HalfWidth = 7f,
                Points = new[]
                {
                    new Vector3(0f, 0f, 0f), new Vector3(180f, 18f, -120f),
                    new Vector3(60f, 36f, -260f), new Vector3(240f, 54f, -400f),
                    new Vector3(120f, 72f, -540f), new Vector3(300f, 90f, -680f),
                    new Vector3(180f, 108f, -820f), new Vector3(360f, 126f, -960f),
                    new Vector3(240f, 144f, -1100f), new Vector3(420f, 162f, -1240f),
                    new Vector3(300f, 180f, -1380f), new Vector3(480f, 198f, -1520f),
                    new Vector3(360f, 216f, -1660f), new Vector3(540f, 234f, -1800f),
                    new Vector3(420f, 252f, -1940f), new Vector3(600f, 270f, -2080f),
                    new Vector3(480f, 288f, -2220f), new Vector3(660f, 306f, -2360f),
                },
            },
            ["MAP04"] = new Layout
            {
                TrackId = "MAP04", Scene = "Race_MiamiCoast", IsLoop = true, HalfWidth = 9f,
                Points = new[]
                {
                    new Vector3(0f, 0f, -462f), new Vector3(140f, 0f, -450.8f),
                    new Vector3(280f, 0f, -434f), new Vector3(462f, 0f, -266f),
                    new Vector3(490f, 0f, -28f), new Vector3(392f, 0f, 196f),
                    new Vector3(448f, 0f, 420f), new Vector3(252f, 0f, 560f),
                    new Vector3(0f, 0f, 532f), new Vector3(-168f, 0f, 588f),
                    new Vector3(-364f, 0f, 462f), new Vector3(-490f, 0f, 266f),
                    new Vector3(-462f, 0f, 28f), new Vector3(-364f, 0f, -196f),
                    new Vector3(-196f, 0f, -364f), new Vector3(-98f, 0f, -420f),
                },
            },
            ["MAP05"] = new Layout
            {
                TrackId = "MAP05", Scene = "Race_LondonNight", IsLoop = true, HalfWidth = 8f,
                Points = new[]
                {
                    new Vector3(-390f, 0f, -286f), new Vector3(-234f, 0f, -286f),
                    new Vector3(390f, 0f, -286f), new Vector3(390f, 0f, -78f),
                    new Vector3(156f, 0f, -78f), new Vector3(156f, 0f, 182f),
                    new Vector3(390f, 0f, 182f), new Vector3(390f, 0f, 390f),
                    new Vector3(-130f, 0f, 390f), new Vector3(-130f, 0f, 182f),
                    new Vector3(-390f, 0f, 182f), new Vector3(-390f, 0f, 104f),
                    new Vector3(-390f, 0f, -26f), new Vector3(-390f, 0f, -156f),
                },
            },
            ["MAP06"] = new Layout
            {
                TrackId = "MAP06", Scene = "Race_ItalianCoast", IsLoop = false, HalfWidth = 7.5f,
                Points = new[]
                {
                    new Vector3(0f, 0f, 0f), new Vector3(270f, 8f, -324f),
                    new Vector3(216f, 20f, -684f), new Vector3(504f, 35f, -936f),
                    new Vector3(468f, 50f, -1296f), new Vector3(756f, 45f, -1584f),
                    new Vector3(720f, 30f, -1944f), new Vector3(1008f, 25f, -2232f),
                    new Vector3(972f, 40f, -2592f), new Vector3(1260f, 60f, -2880f),
                    new Vector3(1224f, 80f, -3240f), new Vector3(1512f, 70f, -3564f),
                },
            },
            ["MAP07"] = new Layout
            {
                TrackId = "MAP07", Scene = "Race_IndustrialNight", IsLoop = true, HalfWidth = 8f,
                Points = new[]
                {
                    new Vector3(-297f, 0f, -243f), new Vector3(-135f, 0f, -243f),
                    new Vector3(243f, 0f, -243f), new Vector3(243f, 0f, -54f),
                    new Vector3(81f, 0f, -54f), new Vector3(81f, 0f, 108f),
                    new Vector3(297f, 0f, 108f), new Vector3(297f, 0f, 297f),
                    new Vector3(-54f, 0f, 297f), new Vector3(-54f, 0f, 135f),
                    new Vector3(-297f, 0f, 135f), new Vector3(-297f, 0f, -13.5f),
                    new Vector3(-297f, 0f, -135f),
                },
            },
            ["MAP08"] = new Layout
            {
                TrackId = "MAP08", Scene = "Race_HyperloopGP", IsLoop = true, HalfWidth = 10f,
                Points = new[]
                {
                    new Vector3(0f, 0f, -600f), new Vector3(180f, 0f, -591.6f),
                    new Vector3(360f, 0f, -576f), new Vector3(624f, 0f, -360f),
                    new Vector3(672f, 0f, -48f), new Vector3(540f, 0f, 216f),
                    new Vector3(624f, 0f, 456f), new Vector3(420f, 0f, 624f),
                    new Vector3(144f, 0f, 576f), new Vector3(72f, 0f, 360f),
                    new Vector3(-96f, 0f, 456f), new Vector3(-336f, 0f, 384f),
                    new Vector3(-504f, 0f, 168f), new Vector3(-456f, 0f, -96f),
                    new Vector3(-576f, 0f, -336f), new Vector3(-360f, 0f, -504f),
                    new Vector3(-144f, 0f, -456f), new Vector3(-72f, 0f, -540f),
                },
            },
        };

        public static Layout For(string trackId)
        {
            if (Layouts.TryGetValue(trackId, out var layout)) return layout;
            return Layouts["MAP01"];
        }

        public static IEnumerable<string> TrackIds => Layouts.Keys;
    }
}
