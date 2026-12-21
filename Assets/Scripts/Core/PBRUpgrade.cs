using System.Collections.Generic;
using UnityEngine;

namespace LastLift.Core
{
    /// <summary>
    /// Runtime material upgrade pass: swaps the session-1 procedural materials
    /// (M_Steel, M_PaintedWall, M_Concrete…) for the photographic PBR sets in
    /// Resources/Textures — brushed steel in the lift, plaster in the corridors,
    /// terrazzo floors, ceiling tiles, walnut doors, rubber cabin mat, woven
    /// fabric on passengers. Runs after the world builds and after every floor
    /// dressing swap, without touching any of the original builders.
    /// </summary>
    public static class PBRUpgrade
    {
        struct Spec
        {
            public string Tex;
            public Color Tint;
            public float Smooth;
            public float Metal;
            public Vector2 Tile;
            public float NStr;

            public Spec(string tex, Color tint, float smooth, float metal, Vector2 tile, float nstr)
            {
                Tex = tex; Tint = tint; Smooth = smooth; Metal = metal; Tile = tile; NStr = nstr;
            }
        }

        static readonly Dictionary<string, Spec> Map = new Dictionary<string, Spec>
        {
            // elevator cabin: brushed stainless walls/doors, dark panels, rubber mat
            ["M_Steel"]      = new Spec("brushed_steel", Color.white, 0.62f, 0.85f, new Vector2(2f, 2f), 2.2f),
            ["M_SteelDark"]  = new Spec("brushed_steel", new Color(0.44f, 0.46f, 0.48f), 0.55f, 0.80f, new Vector2(2f, 2f), 2.2f),
            ["M_Rubber"]     = new Spec("rubber_floor", Color.white, 0.14f, 0f, Vector2.one, 3.0f),

            // shell: corridor walls, floors, ceilings on every floor
            ["M_PaintedWall"] = new Spec("plaster_wall", Color.white, 0.12f, 0f, Vector2.one, 2.6f),
            ["M_Concrete"]    = new Spec("hall_floor", Color.white, 0.30f, 0f, Vector2.one, 2.2f),
            ["M_Ceiling"]     = new Spec("ceiling_tile", Color.white, 0.10f, 0f, Vector2.one, 2.2f),

            // doors and furniture
            ["M_Flat_aptDoor"] = new Spec("wood_door", Color.white, 0.42f, 0f, Vector2.one, 2.0f),
            ["M_Flat_aptWood"] = new Spec("hardwood2_diffuse", Color.white, 0.38f, 0f, Vector2.one, 1.8f),
            ["M_Flat_table"]   = new Spec("hardwood2_diffuse", new Color(0.92f, 0.86f, 0.78f), 0.36f, 0f, Vector2.one, 1.8f),
            ["M_Flat_medDoor"] = new Spec("painted_metal", new Color(0.84f, 0.87f, 0.85f), 0.50f, 0.25f, Vector2.one, 2.0f),

            // people and props that read up close
            ["M_Flat_paxCloth"] = new Spec("fabric", Color.white, 0.24f, 0f, Vector2.one, 2.6f),
            ["M_Flat_tablecloth"] = new Spec("fabric", new Color(0.95f, 0.93f, 0.88f), 0.30f, 0f, Vector2.one, 2.4f),
        };

        static readonly HashSet<Renderer> _done = new HashSet<Renderer>();

        public static void UpgradeAll()
        {
            if (Map.Count == 0) return;

            if (_done.Count > 500) _done.RemoveWhere(r => r == null);

            Renderer[] renderers;
            try
            {
                renderers = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None);
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[PBRUpgrade] renderer sweep failed: " + e.Message);
                return;
            }

            int swapped = 0;
            foreach (var r in renderers)
            {
                if (r == null || _done.Contains(r)) continue;
                _done.Add(r);

                var mat = r.sharedMaterial;
                if (mat == null || mat.name.StartsWith("M_Photo_")) continue;
                if (!Map.TryGetValue(mat.name, out var s)) continue;
                if (!PhotoKit.Has(s.Tex)) continue;

                r.sharedMaterial = PhotoKit.Surface(s.Tex, s.Tint, s.Smooth, s.Metal, s.Tile,
                    "upg_" + mat.name, s.NStr);
                swapped++;
            }

            if (swapped > 0)
                Debug.Log("[PBRUpgrade] photographic materials applied to " + swapped + " renderers.");
        }
    }
}
