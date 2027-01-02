using UnityEngine;

namespace Apex.Vehicle
{
    /// <summary>
    /// Licensed-mesh car bodies (#27): Kenney Car Kit (CC0) bodies + wheels
    /// from Resources/CarMeshes, scaled to the class silhouette so physics,
    /// FX anchors and wheel pivots match the procedural cars exactly.
    /// Missing meshes return an empty build and the caller falls back.
    /// </summary>
    public static class ExternalCarBody
    {
        public static bool Available(string meshId)
        {
            if (string.IsNullOrEmpty(meshId)) return false;
            return Resources.Load<GameObject>("CarMeshes/" + meshId) != null;
        }

        public static CarModelBuilder.BuiltCar Build(Transform root, Transform tilt,
            BodySpec spec, string meshId, string wheelMeshId)
        {
            var built = new CarModelBuilder.BuiltCar();
            var bodyPrefab = Resources.Load<GameObject>("CarMeshes/" + meshId);
            if (bodyPrefab == null) return built;

            var body = Object.Instantiate(bodyPrefab, tilt);
            body.name = "Body";

            // Uniform scale: match the class length (Kenney kits are ~2.6m).
            var renderers = body.GetComponentsInChildren<Renderer>();
            var bounds = new Bounds(body.transform.position, Vector3.zero);
            bool hasBounds = false;
            foreach (var r in renderers)
            {
                if (r == null) continue;
                if (!hasBounds) { bounds = r.bounds; hasBounds = true; }
                else bounds.Encapsulate(r.bounds);
            }
            if (hasBounds && bounds.size.z > 0.01f)
            {
                float s = CarModelBuilder.SpecLength(spec) / bounds.size.z;
                body.transform.localScale = Vector3.one * s;
            }

            // Wheels: Kenney pivots are centered, axle along X — same as ours.
            string[] ids = { "FL", "FR", "RL", "RR" };
            Vector3[] pos =
            {
                new Vector3(-spec.TrackHalf, spec.WheelRadius, spec.WheelZFront),
                new Vector3(spec.TrackHalf, spec.WheelRadius, spec.WheelZFront),
                new Vector3(-spec.TrackHalf, spec.WheelRadius, spec.WheelZRear),
                new Vector3(spec.TrackHalf, spec.WheelRadius, spec.WheelZRear),
            };
            var wheelPrefab = string.IsNullOrEmpty(wheelMeshId)
                ? null : Resources.Load<GameObject>("CarMeshes/" + wheelMeshId);
            var pivots = new Transform[4];
            for (int i = 0; i < 4; i++)
            {
                var carrier = new GameObject("Carrier_" + ids[i]).transform;
                carrier.SetParent(root);
                carrier.localPosition = pos[i];
                var pivot = new GameObject("Wheel_" + ids[i]).transform;
                pivot.SetParent(carrier);
                pivot.localPosition = Vector3.zero;
                if (wheelPrefab != null)
                {
                    var wheel = Object.Instantiate(wheelPrefab, pivot);
                    wheel.name = "Rim_" + ids[i];
                    // Kenney racing wheel is 0.6m tall; match class radius.
                    float ws = spec.WheelRadius * 2f / 0.6f;
                    wheel.transform.localScale = Vector3.one * ws;
                    foreach (var c in wheel.GetComponentsInChildren<Collider>())
                        Object.Destroy(c);
                }
                pivots[i] = pivot;
            }
            built.WheelPivots = pivots;
            built.BrakeLight = null; // kit bodies carry baked lights
            built.Underglow = null;
            return built;
        }
    }
}
