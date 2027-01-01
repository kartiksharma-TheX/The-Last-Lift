using System.Collections.Generic;
using UnityEngine;
using Apex.Core;

namespace Apex.Customization
{
    /// <summary>
    /// Applies per-car visual customization to a spawned vehicle using a
    /// documented naming convention (no hard prefab dependency):
    /// Body, Glass, Wheel_FL/FR/RL/RR, Rim_*, Caliper_*, Spoiler_*,
    /// Kit_*, Decal_*, Underglow. Missing parts are skipped safely.
    /// </summary>
    public class CustomizationManager : Singleton<CustomizationManager>
    {
        [Header("Paint Catalogue")]
        [SerializeField] private List<PaintOption> _paints = new List<PaintOption>();

        [System.Serializable]
        public class PaintOption
        {
            public string Id = "stock_black";
            public string Name = "Eclipse Black";
            public Color Color = Color.black;
            public float Metallic = 0.9f;
            public float Smoothness = 0.85f;
            public int Price;
        }

        private readonly Dictionary<string, PaintOption> _paintById =
            new Dictionary<string, PaintOption>();

        protected override void OnSingletonAwake()
        {
            _paintById.Clear();
            foreach (var p in _paints) _paintById[p.Id] = p;
            if (_paintById.Count == 0) SeedDefaultPaints();
        }

        private void SeedDefaultPaints()
        {
            AddPaint("stock_black", "Eclipse Black", new Color(0.02f, 0.02f, 0.03f), 0.9f, 0.85f, 0);
            AddPaint("crimson", "Crimson Rush", new Color(0.55f, 0.02f, 0.03f), 0.85f, 0.8f, 800);
            AddPaint("arctic", "Arctic White", new Color(0.92f, 0.93f, 0.95f), 0.4f, 0.7f, 800);
            AddPaint("azure", "Azure Storm", new Color(0.02f, 0.18f, 0.55f), 0.85f, 0.8f, 1200);
            AddPaint("gold", "Champagne Gold", new Color(0.72f, 0.55f, 0.25f), 1f, 0.9f, 2500);
            AddPaint("matte_graphite", "Graphite Matte", new Color(0.12f, 0.12f, 0.13f), 0.2f, 0.35f, 1500);
        }

        private void AddPaint(string id, string name, Color c, float met, float smooth, int price)
            => _paintById[id] = new PaintOption { Id = id, Name = name, Color = c, Metallic = met, Smoothness = smooth, Price = price };

        public IReadOnlyList<PaintOption> Paints => _paints;

        public void ApplyToCar(GameObject carRoot, OwnedVehicleData owned)
        {
            if (carRoot == null || owned == null) return;

            // Paint + finish on Body.
            var body = FindChild(carRoot.transform, "Body");
            if (body != null)
            {
                var rend = body.GetComponent<Renderer>();
                if (rend != null && _paintById.TryGetValue(owned.PaintId, out var paint))
                {
                    var mat = rend.material;
                    mat.SetColor("_BaseColor", paint.Color);
                    bool matte = owned.Finish == "matte";
                    mat.SetFloat("_Metallic", matte ? paint.Metallic * 0.3f : paint.Metallic);
                    mat.SetFloat("_Smoothness", matte ? Mathf.Min(paint.Smoothness, 0.4f) : paint.Smoothness);
                }
            }

            // Rims + calipers.
            ApplyColorSet(carRoot.transform, "Rim_", owned.RimColor, "_BaseColor");
            ApplyColorSet(carRoot.transform, "Caliper_", owned.CaliperColor, "_BaseColor");

            // Swappable variant sets: enable matching id, disable the rest.
            ApplyVariantSet(carRoot.transform, "Spoiler_", owned.SpoilerId);
            ApplyVariantSet(carRoot.transform, "Kit_", owned.KitId);
            ApplyVariantSet(carRoot.transform, "Decal_", owned.DecalId);
            ApplyVariantSet(carRoot.transform, "WheelDesign_", owned.WheelId);

            // Underglow.
            var glow = FindChild(carRoot.transform, "Underglow");
            if (glow != null)
            {
                bool on = owned.Underglow != null && owned.Underglow != "none";
                glow.gameObject.SetActive(on);
                if (on && ColorUtility.TryParseHtmlString(owned.Underglow, out var gc))
                {
                    var r = glow.GetComponent<Renderer>();
                    if (r != null) r.material.SetColor("_EmissionColor", gc * 2f);
                }
            }
        }

        public bool SetPaint(OwnedVehicleData owned, string paintId)
        {
            if (!_paintById.TryGetValue(paintId, out var paint)) return false;
            var prog = Progression.ProgressionManager.Instance;
            int price = paint.Price;
            if (price > 0 && (prog == null || !prog.SpendCredits(price))) return false;
            owned.PaintId = paintId;
            SaveSystem.Save();
            return true;
        }

        public void SetFinish(OwnedVehicleData owned, string finish)
        {
            owned.Finish = finish;
            SaveSystem.Save();
        }

        public void SetColors(OwnedVehicleData owned, string rims, string calipers, string glow)
        {
            owned.RimColor = rims;
            owned.CaliperColor = calipers;
            owned.Underglow = glow;
            SaveSystem.Save();
        }

        // ---- Helpers ----

        private static Transform FindChild(Transform root, string name)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
            return null;
        }

        private static void ApplyColorSet(Transform root, string prefix, string html, string prop)
        {
            if (!ColorUtility.TryParseHtmlString(html, out var c)) return;
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (!t.name.StartsWith(prefix)) continue;
                var r = t.GetComponent<Renderer>();
                if (r != null) r.material.SetColor(prop, c);
            }
        }

        private static void ApplyVariantSet(Transform root, string prefix, string activeId)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (!t.name.StartsWith(prefix)) continue;
                string id = t.name.Substring(prefix.Length).ToLowerInvariant();
                t.gameObject.SetActive(id == (activeId ?? "stock").ToLowerInvariant()
                    || (activeId == "none" && false));
            }
        }
    }
}
