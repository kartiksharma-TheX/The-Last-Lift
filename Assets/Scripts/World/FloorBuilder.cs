using System.Collections.Generic;
using UnityEngine;
using LastLift.Core;
using LastLift.Audio;

namespace LastLift.World
{
    /// <summary>
    /// Builds the landing that sits outside the lift doors and re-dresses it per
    /// floor. Only the active floor's dressing is instantiated — the 72-storey
    /// tower never exists in memory at once.
    /// </summary>
    public class FloorBuilder : MonoBehaviour
    {
        public static FloorBuilder Instance { get; private set; }

        public int ActiveFloor { get; private set; } = 47;

        Transform _root;
        readonly List<GameObject> _dressing = new List<GameObject>();
        Light _corridorLight;
        Material _floorMat;
        Material _wallMat;

        static readonly int[] KnownFloors = { 72, 64, 52, 47, 39, 33, 19, -4 };

        public static FloorBuilder Build(Transform parent, Vector3 origin)
        {
            var go = new GameObject("FloorLanding");
            go.transform.SetParent(parent, false);
            go.transform.position = origin;
            var fb = go.AddComponent<FloorBuilder>();
            fb._root = go.transform;
            fb.BuildShell();
            fb.Dress(47);
            Instance = fb;
            return fb;
        }

        void BuildShell()
        {
            _wallMat = MaterialKit.PaintedWall();
            _floorMat = MaterialKit.Concrete();

            const float w = 3.6f, h = 2.75f, d = 9.0f;
            float z0 = 1.40f; // just outside the door plane

            var floor = MeshKit.Spawn("landing_floor", MeshKit.Plane(w, d, new Vector2(4f, 8f)),
                _floorMat, _root, new Vector3(0f, -0.02f, z0 + d * 0.5f), default, false);
            MeshKit.AddBoxCollider(floor, new Vector3(w, 0.06f, d));

            var ceil = MeshKit.Spawn("landing_ceiling", MeshKit.Plane(w, d, new Vector2(4f, 8f)),
                MaterialKit.Ceiling(), _root, new Vector3(0f, h, z0 + d * 0.5f), new Vector3(180f, 0f, 0f), false);
            MeshKit.AddBoxCollider(ceil, new Vector3(w, 0.06f, d));

            Wall("landing_wall_l", new Vector3(0.1f, h, d), new Vector3(-w * 0.5f, h * 0.5f, z0 + d * 0.5f));
            Wall("landing_wall_r", new Vector3(0.1f, h, d), new Vector3(w * 0.5f, h * 0.5f, z0 + d * 0.5f));
            Wall("landing_wall_end", new Vector3(w, h, 0.1f), new Vector3(0f, h * 0.5f, z0 + d));

            // the tower wall the lift is set into, with the door opening left clear
            Wall("landing_wall_lift_l", new Vector3((w - 1.3f) * 0.5f, h, 0.1f),
                new Vector3(-(1.3f * 0.5f + (w - 1.3f) * 0.25f), h * 0.5f, z0 - 0.06f));
            Wall("landing_wall_lift_r", new Vector3((w - 1.3f) * 0.5f, h, 0.1f),
                new Vector3(1.3f * 0.5f + (w - 1.3f) * 0.25f, h * 0.5f, z0 - 0.06f));
            Wall("landing_wall_lift_h", new Vector3(1.3f, h - 2.15f, 0.1f),
                new Vector3(0f, 2.15f + (h - 2.15f) * 0.5f, z0 - 0.06f));

            // corridor fluorescent
            var lgo = new GameObject("Light_Corridor");
            lgo.transform.SetParent(_root, false);
            lgo.transform.localPosition = new Vector3(0f, h - 0.15f, z0 + 3.2f);
            _corridorLight = lgo.AddComponent<Light>();
            _corridorLight.type = LightType.Point;
            _corridorLight.range = 9f;
            _corridorLight.intensity = 1.1f;
            _corridorLight.color = new Color(0.82f, 0.86f, 0.78f);
            _corridorLight.shadows = LightShadows.Soft;
            _corridorLight.shadowStrength = 0.5f;

            MeshKit.Spawn("corridor_lamp", MeshKit.Plane(1.2f, 0.3f),
                MaterialKit.Emissive("corridorLamp", new Color(0.85f, 0.90f, 0.80f)), _root,
                new Vector3(0f, h - 0.05f, z0 + 3.2f), new Vector3(180f, 0f, 0f), false);
        }

        void Wall(string name, Vector3 size, Vector3 pos)
        {
            var go = MeshKit.Spawn(name, MeshKit.Box(size, new Vector2(3f, 3f)), _wallMat, _root, pos, default, false);
            MeshKit.AddBoxCollider(go, size);
        }

        /// <summary>Swaps the landing dressing. Cheap: destroys then rebuilds ~10 objects.</summary>
        public void Dress(int floor)
        {
            ActiveFloor = floor;
            foreach (var g in _dressing) if (g != null) Destroy(g);
            _dressing.Clear();

            float z0 = 1.40f;
            var doorMat = MaterialKit.Flat("aptDoor", new Color(0.24f, 0.20f, 0.17f), 0.28f);

            switch (floor)
            {
                case 47:
                    AddApartmentDoors(z0, doorMat, 3, new Color(0.42f, 0.40f, 0.36f));
                    AddProps(new Vector3(2.4f, 0f, z0 + 5.5f), "plant");
                    if (_corridorLight) { _corridorLight.color = new Color(0.85f, 0.87f, 0.80f); _corridorLight.intensity = 1.15f; }
                    break;

                case 52:
                    AddApartmentDoors(z0, doorMat, 3, new Color(0.48f, 0.44f, 0.40f));
                    AddProps(new Vector3(-2.6f, 0f, z0 + 4.2f), "party");
                    AddProps(new Vector3(2.6f, 0f, z0 + 6.4f), "balloon");
                    if (_corridorLight) { _corridorLight.color = new Color(0.95f, 0.82f, 0.62f); _corridorLight.intensity = 0.85f; }
                    break;

                case 39:
                    AddApartmentDoors(z0, MaterialKit.Flat("medDoor", new Color(0.72f, 0.74f, 0.72f), 0.45f), 2, new Color(0.62f, 0.68f, 0.66f));
                    if (_corridorLight) { _corridorLight.color = new Color(0.80f, 0.92f, 0.95f); _corridorLight.intensity = 1.35f; }
                    break;

                case 33:
                    AddApartmentDoors(z0, doorMat, 2, new Color(0.30f, 0.32f, 0.34f));
                    AddProps(new Vector3(2.5f, 0f, z0 + 3.0f), "monitor");
                    if (_corridorLight) { _corridorLight.color = new Color(0.55f, 0.65f, 0.80f); _corridorLight.intensity = 0.55f; }
                    break;

                case 19:
                    AddProps(new Vector3(-2.4f, 0f, z0 + 4.0f), "scaffold");
                    AddProps(new Vector3(2.5f, 0f, z0 + 6.0f), "scaffold");
                    if (_corridorLight) { _corridorLight.color = new Color(0.75f, 0.70f, 0.55f); _corridorLight.intensity = 0.45f; }
                    break;

                case -4:
                    AddProps(new Vector3(0f, 0f, z0 + 5.0f), "puddle");
                    if (_corridorLight) { _corridorLight.color = new Color(0.45f, 0.60f, 0.72f); _corridorLight.intensity = 0.40f; }
                    break;

                default:
                    // Floors that "were never built": bare, wrong, unlit.
                    if (_corridorLight) { _corridorLight.color = new Color(0.60f, 0.10f, 0.10f); _corridorLight.intensity = 0.30f; }
                    break;
            }

            AudioDirector.Instance?.PlayAt("lift_arrive", _root.position + Vector3.forward * 2f, 0.4f);
        }

        void AddApartmentDoors(float z0, Material doorMat, int count, Color wallTint)
        {
            for (int i = 0; i < count; i++)
            {
                float side = (i % 2 == 0) ? -1f : 1f;
                float z = z0 + 1.8f + (i / 2) * 2.4f;
                var door = MeshKit.Spawn("apt_door_" + i, MeshKit.Box(new Vector3(0.06f, 2.05f, 0.92f)),
                    doorMat, _root, new Vector3(side * 1.74f, 1.03f, z), default, false);
                MeshKit.AddBoxCollider(door, new Vector3(0.06f, 2.05f, 0.92f));
                _dressing.Add(door);

                var plate = MeshKit.Spawn("apt_plate_" + i, MeshKit.Box(new Vector3(0.02f, 0.12f, 0.30f)),
                    MaterialKit.Emissive("plate" + i, new Color(0.55f, 0.48f, 0.30f)), _root,
                    new Vector3(side * 1.70f, 1.62f, z), default, false);
                _dressing.Add(plate);
            }
        }

        void AddProps(Vector3 pos, string kind)
        {
            GameObject go = null;
            switch (kind)
            {
                case "plant":
                    go = MeshKit.Spawn("prop_plant", MeshKit.Cylinder(0.20f, 0.55f, 10),
                        MaterialKit.Plastic("pot", new Color(0.26f, 0.18f, 0.14f)), _root, pos, default, false);
                    break;
                case "party":
                    go = MeshKit.Spawn("prop_table", MeshKit.Box(new Vector3(1.1f, 0.06f, 0.7f)),
                        MaterialKit.Flat("table", new Color(0.40f, 0.32f, 0.24f), 0.35f), _root,
                        pos + Vector3.up * 0.72f, default, false);
                    break;
                case "balloon":
                    go = MeshKit.Spawn("prop_balloon", MeshKit.Cylinder(0.16f, 0.22f, 10),
                        MaterialKit.Plastic("balloon", new Color(0.72f, 0.18f, 0.22f)), _root,
                        pos + Vector3.up * 1.35f, default, false);
                    break;
                case "monitor":
                    go = MeshKit.Spawn("prop_monitor", MeshKit.Box(new Vector3(0.62f, 0.42f, 0.05f)),
                        MaterialKit.Emissive("monitor", new Color(0.25f, 0.45f, 0.55f)), _root,
                        pos + Vector3.up * 1.45f, new Vector3(0f, -25f, 0f), false);
                    break;
                case "scaffold":
                    go = MeshKit.Spawn("prop_scaffold", MeshKit.Box(new Vector3(0.08f, 2.4f, 0.08f)),
                        MaterialKit.SteelDark(), _root, pos + Vector3.up * 1.2f, default, false);
                    break;
                case "puddle":
                    go = MeshKit.Spawn("prop_puddle", MeshKit.Plane(2.6f, 3.4f),
                        MaterialKit.Glass(), _root, pos + Vector3.up * 0.012f, default, false);
                    break;
            }
            if (go != null) _dressing.Add(go);
        }

        public static void OnArrived(int floor)
        {
            if (Instance != null) Instance.Dress(floor);
        }

        public static int[] Floors => KnownFloors;
    }
}
