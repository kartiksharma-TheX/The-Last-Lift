using PhoenixDynasty.Core;
using UnityEngine;

namespace PhoenixDynasty.Vehicle
{
    /// <summary>
    /// Builds the car body from primitives, shaped like a mid-engined supercar:
    /// low wedge nose, wide arches, glass canopy, side intakes, diffuser and a
    /// wing on two posts. Everything is procedural, so the build ships no models.
    /// </summary>
    public static class CarBuilder
    {
        public static GameObject Build(Vector3 position, Quaternion rotation, Color bodyColor,
                                       bool player, out Transform[] wheels)
        {
            var root = new GameObject(player ? "PlayerCar" : "RivalCar");
            root.transform.position = position;
            root.transform.rotation = rotation;

            var bodyMat = MaterialKit.Surface(bodyColor, 0.78f, 0.35f);
            var darkMat = MaterialKit.Surface(bodyColor * 0.45f, 0.55f, 0.40f);
            var glassMat = MaterialKit.Surface(new Color(0.05f, 0.08f, 0.11f), 0.93f, 0.15f);
            var trimMat = MaterialKit.Surface(new Color(0.06f, 0.06f, 0.07f), 0.30f, 0.45f);
            var carbonMat = MaterialKit.Surface(new Color(0.10f, 0.10f, 0.11f), 0.45f, 0.30f);
            var tyreMat = MaterialKit.Surface(new Color(0.045f, 0.045f, 0.05f), 0.14f);
            var rimMat = MaterialKit.Surface(new Color(0.62f, 0.64f, 0.68f), 0.80f, 0.85f);

            var visual = new GameObject("Visual").transform;
            visual.SetParent(root.transform, false);

            // ---------------------------------------------------------------- hull
            // Three stacked slabs read as a wedge from behind: wide sill, waist, deck.
            MeshKit.Block("Sill", visual, new Vector3(0f, 0.46f, 0f), new Vector3(2.00f, 0.30f, 4.20f),
                          Quaternion.identity, bodyMat);
            MeshKit.Block("Waist", visual, new Vector3(0f, 0.70f, -0.10f), new Vector3(1.92f, 0.26f, 3.70f),
                          Quaternion.identity, bodyMat);
            MeshKit.Block("Deck", visual, new Vector3(0f, 0.88f, -1.35f), new Vector3(1.78f, 0.22f, 1.55f),
                          Quaternion.identity, bodyMat);

            // nose drops away from the waist, like a supercar bonnet
            MeshKit.Block("Bonnet", visual, new Vector3(0f, 0.80f, 1.28f), new Vector3(1.66f, 0.16f, 1.45f),
                          Quaternion.Euler(6f, 0f, 0f), bodyMat);
            MeshKit.Block("Nose", visual, new Vector3(0f, 0.56f, 2.02f), new Vector3(1.50f, 0.26f, 0.80f),
                          Quaternion.Euler(-10f, 0f, 0f), bodyMat);

            // ------------------------------------------------------------- canopy
            MeshKit.Block("Windscreen", visual, new Vector3(0f, 1.02f, 0.42f), new Vector3(1.40f, 0.42f, 1.10f),
                          Quaternion.Euler(-26f, 0f, 0f), glassMat);
            MeshKit.Block("Roof", visual, new Vector3(0f, 1.20f, -0.34f), new Vector3(1.26f, 0.08f, 0.86f),
                          Quaternion.identity, bodyMat);
            MeshKit.Block("RearGlass", visual, new Vector3(0f, 1.06f, -1.10f), new Vector3(1.34f, 0.36f, 0.70f),
                          Quaternion.Euler(28f, 0f, 0f), glassMat);

            // ----------------------------------------------------- intakes, arches
            for (int s = -1; s <= 1; s += 2)
            {
                // side intake ahead of the rear wheel
                MeshKit.Block("SideIntake", visual, new Vector3(s * 0.96f, 0.74f, -0.72f),
                              new Vector3(0.10f, 0.26f, 1.00f), Quaternion.identity, trimMat);

                // wheel arch flares
                MeshKit.Block("ArchF", visual, new Vector3(s * 0.98f, 0.66f, 1.34f),
                              new Vector3(0.16f, 0.30f, 1.05f), Quaternion.identity, darkMat);
                MeshKit.Block("ArchR", visual, new Vector3(s * 1.00f, 0.70f, -1.36f),
                              new Vector3(0.18f, 0.34f, 1.15f), Quaternion.identity, darkMat);

                // mirrors on thin stalks
                MeshKit.Block("Mirror", visual, new Vector3(s * 0.94f, 1.04f, 0.62f),
                              new Vector3(0.26f, 0.09f, 0.13f), Quaternion.identity, darkMat);

                // rear quarter light
                MeshKit.Block("QuarterGlass", visual, new Vector3(s * 0.80f, 1.02f, -0.62f),
                              new Vector3(0.10f, 0.24f, 0.55f), Quaternion.Euler(18f, 0f, 0f), glassMat);
            }

            // -------------------------------------------------------- aero, rear
            MeshKit.Block("Splitter", visual, new Vector3(0f, 0.32f, 2.24f), new Vector3(2.04f, 0.06f, 0.52f),
                          Quaternion.identity, carbonMat);

            // wing blade and its two posts
            MeshKit.Block("Wing", visual, new Vector3(0f, 1.20f, -2.02f), new Vector3(1.92f, 0.07f, 0.52f),
                          Quaternion.Euler(7f, 0f, 0f), carbonMat);
            for (int s = -1; s <= 1; s += 2)
                MeshKit.Block("WingPost", visual, new Vector3(s * 0.72f, 1.02f, -1.98f),
                              new Vector3(0.08f, 0.30f, 0.18f), Quaternion.identity, carbonMat);

            // diffuser fins under the tail
            for (int i = -1; i <= 1; i++)
                MeshKit.Block("Diffuser", visual, new Vector3(i * 0.42f, 0.28f, -2.02f),
                              new Vector3(0.06f, 0.22f, 0.60f), Quaternion.identity, carbonMat);

            // quad exhaust tips, like the reference car
            for (int i = 0; i < 4; i++)
            {
                var tip = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                tip.name = "Exhaust" + i;
                Object.Destroy(tip.GetComponent<Collider>());
                tip.transform.SetParent(visual, false);
                tip.transform.localPosition = new Vector3(-0.30f + i * 0.20f, 0.62f, -2.10f);
                tip.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                tip.transform.localScale = new Vector3(0.11f, 0.06f, 0.11f);
                tip.GetComponent<MeshRenderer>().sharedMaterial = rimMat;
            }

            // ----------------------------------------------------------------- wheels
            wheels = new Transform[4];
            float[][] layout =
            {
                new[] { -0.94f, 0.36f, 1.34f, 0.36f },
                new[] {  0.94f, 0.36f, 1.34f, 0.36f },
                new[] { -0.98f, 0.39f, -1.38f, 0.39f },
                new[] {  0.98f, 0.39f, -1.38f, 0.39f }
            };

            for (int i = 0; i < 4; i++)
            {
                float x = layout[i][0], y = layout[i][1], z = layout[i][2], r = layout[i][3];

                var wheel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                wheel.name = "Wheel" + i;
                Object.Destroy(wheel.GetComponent<Collider>());
                wheel.transform.SetParent(visual, false);
                wheel.transform.localPosition = new Vector3(x, y, z);
                wheel.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                wheel.transform.localScale = new Vector3(r * 2f, i < 2 ? 0.22f : 0.28f, r * 2f);
                wheel.GetComponent<MeshRenderer>().sharedMaterial = tyreMat;

                // rim disc so the wheel is not a flat black disc when it spins
                var rim = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                rim.name = "Rim" + i;
                Object.Destroy(rim.GetComponent<Collider>());
                rim.transform.SetParent(wheel.transform, false);
                rim.transform.localPosition = new Vector3(0f, 0.52f, 0f);
                rim.transform.localScale = new Vector3(0.66f, 0.06f, 0.66f);
                rim.GetComponent<MeshRenderer>().sharedMaterial = rimMat;

                wheels[i] = wheel.transform;
            }

            // ----------------------------------------------------------------- lights
            var headMat = MaterialKit.Glow(new Color(1f, 0.94f, 0.80f), 1.8f);
            var tailMat = MaterialKit.Glow(new Color(1f, 0.12f, 0.08f), 1.5f);
            var slim = ShapeKit.QuadXY(0.52f, 0.10f);
            var headQuad = ShapeKit.QuadXY(0.40f, 0.12f);

            for (int s = -1; s <= 1; s += 2)
            {
                var head = MeshKit.MeshObject("Headlight", headQuad, headMat, visual);
                head.transform.localPosition = new Vector3(s * 0.56f, 0.70f, 2.20f);
                head.transform.localRotation = Quaternion.Euler(-8f, 0f, 0f);

                var tail = MeshKit.MeshObject("Taillight", slim, tailMat, visual);
                tail.transform.localPosition = new Vector3(s * 0.58f, 0.86f, -2.10f);
                tail.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            }

            // ---------------------------------------------------------------- physics
            var rb = root.AddComponent<Rigidbody>();
            rb.mass = 1150f;

            var box = root.AddComponent<BoxCollider>();
            box.size = new Vector3(1.96f, 0.95f, 4.30f);
            box.center = new Vector3(0f, 0.62f, 0f);
            // low, grippy contact: keeps the wedge from tipping onto its nose
            var physMat = new PhysicsMaterial("CarGrip")
            {
                dynamicFriction = 0.55f,
                staticFriction = 0.6f,
                frictionCombine = PhysicsMaterialCombine.Maximum,
                bounciness = 0f
            };
            box.material = physMat;

            return root;
        }
    }
}
