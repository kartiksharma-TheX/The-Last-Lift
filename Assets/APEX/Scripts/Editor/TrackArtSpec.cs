using System;
using UnityEngine;
using Apex.Physics;

namespace Apex.Editor
{
    /// <summary>
    /// Theme specification for one track (#20). Tokyo's preset reproduces the
    /// original #7 constants exactly; the other seven are distinct themes —
    /// no reskins (banner, palette, props, tunnel, lighting all differ).
    /// </summary>
    [Flags]
    public enum PropSet
    {
        None = 0,
        Skyline = 1 << 0,
        Palms = 1 << 1,
        Pines = 1 << 2,
        Rocks = 1 << 3,
        Containers = 1 << 4,
        Warehouses = 1 << 5,
        Grandstands = 1 << 6,
        Sakura = 1 << 7,
    }

    [Serializable]
    public struct TrackArtSpec
    {
        public string TrackId;
        public string Banner;
        public Color BannerColor;
        public Color Asphalt;
        public float AsphaltSmooth;
        public Color Concrete;
        public Color ConcreteDark;
        public Color Building;
        public Color Marking;
        public float MarkingGlow;
        public Color Gate;
        public float GateGlow;
        public Color CrownL;
        public Color CrownR;
        public float CrownGlow;
        public bool EdgeGlow;
        public bool Dashes;
        public bool Tunnel;
        public float TunnelStartF;
        public float TunnelEndF;
        public bool Lamps;
        public float LampSpacing;
        public PropSet Props;
        public int PropSeed;
        public float PropSpacing;
        public bool SkyGlow;
        public Color Ground;
        public SurfaceType GroundSurface;
        public float GroundRibbonHalf;
        public bool SkipGroundRibbon;
        public bool Water;
        public Color WaterColor;
        public float WaterLevel;
        public Vector3 SunAngles;
        public string DefaultWeather;
        public float BloomStrength;
        public float VignetteStrength;

        public static TrackArtSpec Tokyo()
        {
            return new TrackArtSpec
            {
                TrackId = "MAP01",
                Banner = "TOKYO NEON GP",
                BannerColor = new Color(0.4f, 1f, 1f),
                Asphalt = new Color(0.10f, 0.10f, 0.13f),
                AsphaltSmooth = 0.25f,
                Concrete = new Color(0.16f, 0.16f, 0.19f),
                ConcreteDark = new Color(0.07f, 0.07f, 0.10f),
                Building = new Color(0.045f, 0.055f, 0.09f),
                Marking = new Color(1f, 0.85f, 0.6f),
                MarkingGlow = 2f,
                Gate = new Color(1f, 0.45f, 0.1f),
                GateGlow = 2.5f,
                CrownL = new Color(0.2f, 0.9f, 1f),
                CrownR = new Color(1f, 0.2f, 0.8f),
                CrownGlow = 3f,
                EdgeGlow = true,
                Dashes = true,
                Tunnel = true,
                TunnelStartF = 0.44f,
                TunnelEndF = 0.53f,
                Lamps = true,
                LampSpacing = 25f,
                Props = PropSet.Skyline | PropSet.Sakura,
                PropSeed = 1337,
                PropSpacing = 25f,
                SkyGlow = true,
                Ground = new Color(0.03f, 0.035f, 0.06f),
                GroundSurface = SurfaceType.Asphalt,
                GroundRibbonHalf = 120f,
                SkipGroundRibbon = true, // flat scene plane already grounds Tokyo
                Water = false,
                WaterColor = Color.black,
                WaterLevel = -2f,
                SunAngles = new Vector3(50f, -30f, 0f),
                DefaultWeather = "clear_night",
                BloomStrength = 0.75f,
                VignetteStrength = 0.32f,
            };
        }

        public static TrackArtSpec Dubai()
        {
            var s = Tokyo();
            s.TrackId = "MAP02";
            s.SkipGroundRibbon = false; // ribbon grounds the road (#27)
            s.Banner = "DUBAI DESERT GP";
            s.BannerColor = new Color(1f, 0.9f, 0.6f);
            s.Asphalt = new Color(0.16f, 0.15f, 0.14f);
            s.Concrete = new Color(0.45f, 0.38f, 0.28f);
            s.ConcreteDark = new Color(0.3f, 0.24f, 0.17f);
            s.Building = new Color(0.5f, 0.42f, 0.3f);
            s.Marking = new Color(0.95f, 0.93f, 0.85f);
            s.MarkingGlow = 0.2f;
            s.Gate = new Color(1f, 0.85f, 0.4f);
            s.GateGlow = 0.6f;
            s.CrownL = new Color(0.9f, 0.8f, 0.6f);
            s.CrownR = new Color(0.9f, 0.8f, 0.6f);
            s.CrownGlow = 0.4f;
            s.EdgeGlow = false;
            s.Tunnel = false;
            s.Lamps = false;
            s.Props = PropSet.Skyline | PropSet.Palms | PropSet.Rocks;
            s.PropSeed = 2002;
            s.SkyGlow = false;
            s.Ground = new Color(0.55f, 0.45f, 0.3f);
            s.GroundSurface = SurfaceType.Sand;
            s.SunAngles = new Vector3(60f, -30f, 0f);
            s.DefaultWeather = "clear_day";
            s.BloomStrength = 0.4f;
            s.VignetteStrength = 0.22f;
            return s;
        }

        public static TrackArtSpec Alpine()
        {
            var s = Tokyo();
            s.TrackId = "MAP03";
            s.SkipGroundRibbon = false; // ribbon grounds the road (#27)
            s.Banner = "ALPINE SUMMIT CLIMB";
            s.BannerColor = new Color(1f, 0.25f, 0.2f);
            s.Asphalt = new Color(0.12f, 0.12f, 0.14f);
            s.Concrete = new Color(0.3f, 0.3f, 0.32f);
            s.ConcreteDark = new Color(0.15f, 0.15f, 0.17f);
            s.Marking = new Color(0.9f, 0.9f, 0.9f);
            s.MarkingGlow = 0.2f;
            s.Gate = new Color(0.9f, 0.1f, 0.1f);
            s.GateGlow = 0.8f;
            s.CrownL = new Color(0.9f, 0.93f, 1f);
            s.CrownR = new Color(0.9f, 0.93f, 1f);
            s.CrownGlow = 0.3f;
            s.EdgeGlow = false;
            s.Tunnel = true;
            s.TunnelStartF = 0.3f;
            s.TunnelEndF = 0.38f;
            s.Lamps = false;
            s.Props = PropSet.Pines | PropSet.Rocks;
            s.PropSeed = 3003;
            s.PropSpacing = 30f;
            s.SkyGlow = false;
            s.Ground = new Color(0.85f, 0.88f, 0.95f);
            s.GroundSurface = SurfaceType.Snow;
            s.SunAngles = new Vector3(55f, 20f, 0f);
            s.DefaultWeather = "snow";
            s.BloomStrength = 0.45f;
            s.VignetteStrength = 0.24f;
            return s;
        }

        public static TrackArtSpec Miami()
        {
            var s = Tokyo();
            s.TrackId = "MAP04";
            s.SkipGroundRibbon = false; // ribbon grounds the road (#27)
            s.Banner = "MIAMI OCEAN DRIVE";
            s.BannerColor = new Color(1f, 0.6f, 0.85f);
            s.Asphalt = new Color(0.11f, 0.10f, 0.12f);
            s.Concrete = new Color(0.25f, 0.22f, 0.25f);
            s.ConcreteDark = new Color(0.12f, 0.1f, 0.13f);
            s.Marking = new Color(1f, 0.9f, 0.75f);
            s.MarkingGlow = 1f;
            s.Gate = new Color(1f, 0.5f, 0.6f);
            s.GateGlow = 1.5f;
            s.CrownL = new Color(0.2f, 0.9f, 1f);
            s.CrownR = new Color(1f, 0.4f, 0.7f);
            s.CrownGlow = 1.5f;
            s.EdgeGlow = true;
            s.Tunnel = false;
            s.Lamps = true;
            s.LampSpacing = 30f;
            s.Props = PropSet.Palms | PropSet.Rocks;
            s.PropSeed = 4004;
            s.Ground = new Color(0.6f, 0.5f, 0.35f);
            s.GroundSurface = SurfaceType.Sand;
            s.Water = true;
            s.WaterColor = new Color(0.05f, 0.2f, 0.35f);
            s.WaterLevel = -2f;
            s.SunAngles = new Vector3(15f, -60f, 0f);
            s.DefaultWeather = "sunset";
            s.BloomStrength = 0.55f;
            s.VignetteStrength = 0.26f;
            return s;
        }

        public static TrackArtSpec London()
        {
            var s = Tokyo();
            s.TrackId = "MAP05";
            s.SkipGroundRibbon = false; // ribbon grounds the road (#27)
            s.Banner = "LONDON NIGHT GP";
            s.BannerColor = new Color(1f, 0.85f, 0.55f);
            s.Asphalt = new Color(0.05f, 0.05f, 0.07f);
            s.AsphaltSmooth = 0.6f;
            s.Concrete = new Color(0.12f, 0.10f, 0.12f);
            s.ConcreteDark = new Color(0.05f, 0.045f, 0.06f);
            s.Building = new Color(0.06f, 0.05f, 0.07f);
            s.Marking = new Color(1f, 0.85f, 0.6f);
            s.MarkingGlow = 1.5f;
            s.Gate = new Color(1f, 0.7f, 0.35f);
            s.GateGlow = 2f;
            s.CrownL = new Color(1f, 0.8f, 0.5f);
            s.CrownR = new Color(1f, 0.8f, 0.5f);
            s.CrownGlow = 1.5f;
            s.EdgeGlow = true;
            s.Tunnel = true;
            s.TunnelStartF = 0.55f;
            s.TunnelEndF = 0.65f;
            s.Lamps = true;
            s.LampSpacing = 20f;
            s.Props = PropSet.Skyline;
            s.PropSeed = 5005;
            s.SkyGlow = true;
            s.Ground = new Color(0.04f, 0.04f, 0.06f);
            s.GroundSurface = SurfaceType.Wet;
            s.SunAngles = new Vector3(50f, -30f, 0f);
            s.DefaultWeather = "rain_night";
            return s;
        }

        public static TrackArtSpec Amalfi()
        {
            var s = Tokyo();
            s.TrackId = "MAP06";
            s.SkipGroundRibbon = false; // ribbon grounds the road (#27)
            s.Banner = "AMALFI CLIFF RUN";
            s.BannerColor = new Color(0.3f, 0.8f, 0.5f);
            s.Asphalt = new Color(0.13f, 0.12f, 0.12f);
            s.Concrete = new Color(0.4f, 0.36f, 0.3f);
            s.ConcreteDark = new Color(0.2f, 0.18f, 0.15f);
            s.Marking = new Color(0.95f, 0.95f, 0.9f);
            s.MarkingGlow = 0.2f;
            s.Gate = new Color(0.95f, 0.95f, 0.9f);
            s.GateGlow = 0.4f;
            s.CrownL = new Color(0.85f, 0.82f, 0.75f);
            s.CrownR = new Color(0.85f, 0.82f, 0.75f);
            s.CrownGlow = 0.3f;
            s.EdgeGlow = false;
            s.Tunnel = true;
            s.TunnelStartF = 0.4f;
            s.TunnelEndF = 0.47f;
            s.Lamps = false;
            s.Props = PropSet.Pines | PropSet.Rocks | PropSet.Palms;
            s.PropSeed = 6006;
            s.PropSpacing = 30f;
            s.SkyGlow = false;
            s.Ground = new Color(0.35f, 0.4f, 0.25f);
            s.GroundSurface = SurfaceType.Grass;
            s.Water = true;
            s.WaterColor = new Color(0.05f, 0.25f, 0.4f);
            s.WaterLevel = -2f;
            s.SunAngles = new Vector3(35f, -40f, 0f);
            s.DefaultWeather = "golden_hour";
            s.BloomStrength = 0.55f;
            s.VignetteStrength = 0.26f;
            return s;
        }

        public static TrackArtSpec Rotterdam()
        {
            var s = Tokyo();
            s.TrackId = "MAP07";
            s.SkipGroundRibbon = false; // ribbon grounds the road (#27)
            s.Banner = "ROTTERDAM YARD RUN";
            s.BannerColor = new Color(1f, 0.8f, 0.2f);
            s.Asphalt = new Color(0.09f, 0.09f, 0.10f);
            s.Concrete = new Color(0.14f, 0.14f, 0.15f);
            s.ConcreteDark = new Color(0.06f, 0.06f, 0.07f);
            s.Building = new Color(0.08f, 0.08f, 0.09f);
            s.Marking = new Color(1f, 0.85f, 0.5f);
            s.MarkingGlow = 1.2f;
            s.Gate = new Color(0.95f, 0.75f, 0.1f);
            s.GateGlow = 1.5f;
            s.CrownL = new Color(0.95f, 0.75f, 0.1f);
            s.CrownR = new Color(0.95f, 0.75f, 0.1f);
            s.CrownGlow = 1f;
            s.EdgeGlow = false;
            s.Tunnel = false;
            s.Lamps = true;
            s.LampSpacing = 40f;
            s.Props = PropSet.Containers | PropSet.Warehouses;
            s.PropSeed = 7007;
            s.PropSpacing = 35f;
            s.SkyGlow = false;
            s.Ground = new Color(0.10f, 0.10f, 0.11f);
            s.GroundSurface = SurfaceType.Concrete;
            s.SunAngles = new Vector3(50f, -30f, 0f);
            s.DefaultWeather = "clear_night";
            return s;
        }

        public static TrackArtSpec Hyperloop()
        {
            var s = Tokyo();
            s.TrackId = "MAP08";
            s.SkipGroundRibbon = false; // ribbon grounds the road (#27)
            s.Banner = "HYPERLOOP GRAND PRIX";
            s.BannerColor = new Color(0.3f, 0.9f, 1f);
            s.Asphalt = new Color(0.10f, 0.10f, 0.12f);
            s.Concrete = new Color(0.7f, 0.7f, 0.72f);
            s.ConcreteDark = new Color(0.35f, 0.35f, 0.37f);
            s.Marking = new Color(0.95f, 0.95f, 0.95f);
            s.MarkingGlow = 0.2f;
            s.Gate = new Color(0.2f, 0.8f, 1f);
            s.GateGlow = 1f;
            s.CrownL = new Color(0.2f, 0.8f, 1f);
            s.CrownR = new Color(0.2f, 0.8f, 1f);
            s.CrownGlow = 1f;
            s.EdgeGlow = true;
            s.Tunnel = false;
            s.Lamps = false;
            s.Props = PropSet.Grandstands | PropSet.Pines;
            s.PropSeed = 8008;
            s.PropSpacing = 40f;
            s.SkyGlow = false;
            s.Ground = new Color(0.15f, 0.35f, 0.15f);
            s.GroundSurface = SurfaceType.Grass;
            s.SunAngles = new Vector3(60f, -30f, 0f);
            s.DefaultWeather = "clear_day";
            s.BloomStrength = 0.4f;
            s.VignetteStrength = 0.22f;
            return s;
        }

        public static TrackArtSpec Nordic()
        {
            var s = Tokyo();
            s.TrackId = "MAP09";
            s.SkipGroundRibbon = false;
            s.Banner = "NORDIC AURORA GP";
            s.BannerColor = new Color(0.4f, 1f, 0.7f);
            s.Asphalt = new Color(0.09f, 0.10f, 0.14f);
            s.Concrete = new Color(0.22f, 0.24f, 0.30f);
            s.ConcreteDark = new Color(0.10f, 0.11f, 0.15f);
            s.Building = new Color(0.08f, 0.10f, 0.16f);
            s.Marking = new Color(0.85f, 0.95f, 1f);
            s.MarkingGlow = 0.8f;
            s.Gate = new Color(0.3f, 1f, 0.6f);
            s.GateGlow = 2f;
            s.CrownL = new Color(0.3f, 1f, 0.6f);
            s.CrownR = new Color(0.7f, 0.4f, 1f);
            s.CrownGlow = 2.5f;
            s.EdgeGlow = true;
            s.Tunnel = false;
            s.Lamps = true;
            s.LampSpacing = 40f;
            s.Props = PropSet.Pines | PropSet.Rocks;
            s.PropSeed = 9009;
            s.PropSpacing = 30f;
            s.SkyGlow = true;
            s.Ground = new Color(0.55f, 0.62f, 0.75f);
            s.GroundSurface = SurfaceType.Snow;
            s.SunAngles = new Vector3(50f, -30f, 0f);
            s.DefaultWeather = "clear_night";
            return s;
        }

        public static TrackArtSpec Amazon()
        {
            var s = Tokyo();
            s.TrackId = "MAP10";
            s.SkipGroundRibbon = false;
            s.Banner = "AMAZON RAINFOREST RUSH";
            s.BannerColor = new Color(0.7f, 1f, 0.4f);
            s.Asphalt = new Color(0.13f, 0.14f, 0.11f);
            s.Concrete = new Color(0.30f, 0.32f, 0.22f);
            s.ConcreteDark = new Color(0.16f, 0.17f, 0.12f);
            s.Building = new Color(0.10f, 0.20f, 0.10f);
            s.Marking = new Color(0.95f, 0.95f, 0.80f);
            s.MarkingGlow = 0.2f;
            s.Gate = new Color(0.8f, 1f, 0.3f);
            s.GateGlow = 0.8f;
            s.CrownL = new Color(0.4f, 0.8f, 0.3f);
            s.CrownR = new Color(1f, 0.85f, 0.3f);
            s.CrownGlow = 0.5f;
            s.EdgeGlow = false;
            s.Tunnel = false;
            s.Lamps = false;
            s.Props = PropSet.Palms | PropSet.Pines | PropSet.Rocks;
            s.PropSeed = 1010;
            s.PropSpacing = 22f;
            s.SkyGlow = false;
            s.Ground = new Color(0.12f, 0.30f, 0.12f);
            s.GroundSurface = SurfaceType.Grass;
            s.Water = true;
            s.WaterColor = new Color(0.05f, 0.25f, 0.20f);
            s.WaterLevel = -4f;
            s.SunAngles = new Vector3(65f, -20f, 0f);
            s.DefaultWeather = "fog";
            s.BloomStrength = 0.45f;
            s.VignetteStrength = 0.24f;
            return s;
        }

        public static TrackArtSpec NewYork()
        {
            var s = Tokyo();
            s.TrackId = "MAP11";
            s.SkipGroundRibbon = false;
            s.Banner = "NY DAWN EXPRESS";
            s.BannerColor = new Color(1f, 0.7f, 0.4f);
            s.Asphalt = new Color(0.12f, 0.11f, 0.11f);
            s.Concrete = new Color(0.42f, 0.36f, 0.32f);
            s.ConcreteDark = new Color(0.22f, 0.18f, 0.16f);
            s.Building = new Color(0.35f, 0.25f, 0.20f);
            s.Marking = new Color(0.95f, 0.93f, 0.88f);
            s.MarkingGlow = 0.3f;
            s.Gate = new Color(1f, 0.6f, 0.25f);
            s.GateGlow = 1f;
            s.CrownL = new Color(1f, 0.6f, 0.25f);
            s.CrownR = new Color(0.95f, 0.93f, 0.88f);
            s.CrownGlow = 0.6f;
            s.EdgeGlow = false;
            s.Tunnel = true;
            s.TunnelStartF = 0.30f;
            s.TunnelEndF = 0.40f;
            s.Lamps = true;
            s.LampSpacing = 35f;
            s.Props = PropSet.Skyline | PropSet.Containers;
            s.PropSeed = 1111;
            s.PropSpacing = 35f;
            s.SkyGlow = false;
            s.Ground = new Color(0.25f, 0.27f, 0.20f);
            s.GroundSurface = SurfaceType.Concrete;
            s.SunAngles = new Vector3(25f, -70f, 0f);
            s.DefaultWeather = "golden_hour";
            s.BloomStrength = 0.55f;
            s.VignetteStrength = 0.26f;
            return s;
        }

        public static TrackArtSpec Volcano()
        {
            var s = Tokyo();
            s.TrackId = "MAP12";
            s.SkipGroundRibbon = false;
            s.Banner = "VOLCANO ISLAND GP";
            s.BannerColor = new Color(1f, 0.4f, 0.1f);
            s.Asphalt = new Color(0.06f, 0.05f, 0.05f);
            s.Concrete = new Color(0.15f, 0.10f, 0.10f);
            s.ConcreteDark = new Color(0.08f, 0.05f, 0.05f);
            s.Building = new Color(0.10f, 0.06f, 0.06f);
            s.Marking = new Color(1f, 0.5f, 0.1f);
            s.MarkingGlow = 1.5f;
            s.Gate = new Color(1f, 0.3f, 0.05f);
            s.GateGlow = 2.5f;
            s.CrownL = new Color(1f, 0.25f, 0.05f);
            s.CrownR = new Color(1f, 0.55f, 0.1f);
            s.CrownGlow = 2f;
            s.EdgeGlow = true;
            s.Tunnel = true;
            s.TunnelStartF = 0.50f;
            s.TunnelEndF = 0.62f;
            s.Lamps = false;
            s.Props = PropSet.Rocks;
            s.PropSeed = 1212;
            s.PropSpacing = 30f;
            s.SkyGlow = true;
            s.Ground = new Color(0.12f, 0.08f, 0.08f);
            s.GroundSurface = SurfaceType.Gravel;
            s.Water = true;
            s.WaterColor = new Color(0.9f, 0.25f, 0.05f);
            s.WaterLevel = -6f;
            s.SunAngles = new Vector3(45f, -30f, 0f);
            s.DefaultWeather = "clear_night";
            return s;
        }

        public static TrackArtSpec For(string trackId)
        {
            switch (trackId)
            {
                case "MAP02": return Dubai();
                case "MAP03": return Alpine();
                case "MAP04": return Miami();
                case "MAP05": return London();
                case "MAP06": return Amalfi();
                case "MAP07": return Rotterdam();
                case "MAP08": return Hyperloop();
                case "MAP09": return Nordic();
                case "MAP10": return Amazon();
                case "MAP11": return NewYork();
                case "MAP12": return Volcano();
                default: return Tokyo();
            }
        }
    }
}
