using System.Collections.Generic;
using PhoenixDynasty.Core;
using UnityEngine;

namespace PhoenixDynasty.Vehicle
{
    /// <summary>
    /// Builds a low-poly car out of primitives: chassis, cabin, splitter, wing,
    /// four steerable wheels, headlight and taillight glow cards.
    /// </summary>
    public static class CarBuilder
    {
        public static GameObject Build(Vector3 position, Quaternion rotation, Color bodyColor,
                                       bool player, out Transform[] wheels)
        {
            var root = new GameObject(player ? "PlayerCar" : "RivalCar");
            root.transform.position = position;
            root.transform.rotation = rotation;

            var bodyMat = MaterialKit.Surface(bodyColor, 0.72f, 0.25f);
            var glassMat = MaterialKit.Surface(new Color(0.06f, 0.10f, 0.14f), 0.90f, 0.10f);
            var trimMat = MaterialKit.Surface(new Color(0.08f, 0.08f, 0.09f), 0.35f, 0.35f);
            var tyreMat = MaterialKit.Surface(new Color(0.05f, 0.05f, 0.05f), 0.20f);

            var visual = new GameObject("Visual").transform;
            visual.SetParent(root.transform, false);

            // chassis + nose + cabin
            MeshKit.Block("Chassis", visual, new Vector3(0f, 0.55f, 0f), new Vector3(1.85f, 0.48f, 4.1f),
                          Quaternion.identity, bodyMat);
            MeshKit.Block("Nose", visual, new Vector3(0f, 0.42f, 1.92f), new Vector3(1.72f, 0.26f, 0.9f),
                          Quaternion.Euler(-6f, 0f, 0f), bodyMat);
            MeshKit.Block("Cabin", visual, new Vector3(0f, 0.94f, -0.22f), new Vector3(1.52f, 0.5f, 1.85f),
                          Quaternion.identity, glassMat);
            MeshKit.Block("Spoiler", visual, new Vector3(0f, 0.92f, -2.0f), new Vector3(1.75f, 0.09f, 0.42f),
                          Quaternion.Euler(8f, 0f, 0f), trimMat);
            MeshKit.Block("Splitter", visual, new Vector3(0f, 0.24f, 2.28f), new Vector3(1.95f, 0.07f, 0.5f),
                          Quaternion.identity, trimMat);
            MeshKit.Block("MirrorL", visual, new Vector3(-0.92f, 0.95f, 0.55f), new Vector3(0.28f, 0.10f, 0.12f),
                          Quaternion.identity, trimMat);
            MeshKit.Block("MirrorR", visual, new Vector3(0.92f, 0.95f, 0.55f), new Vector3(0.28f, 0.10f, 0.12f),
                          Quaternion.identity, trimMat);

            // wheels: front two steer visually
            wheels = new Transform[4];
            float[][] layout =
            {
                new[] { -0.92f, 0.34f, 1.32f },
                new[] {  0.92f, 0.34f, 1.32f },
                new[] { -0.92f, 0.34f, -1.36f },
                new[] {  0.92f, 0.34f, -1.36f }
            };

            for (int i = 0; i < 4; i++)
            {
                var wheel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                wheel.name = "Wheel" + i;
                wheel.transform.SetParent(visual, false);
                wheel.transform.localPosition = new Vector3(layout[i][0], layout[i][1], layout[i][2]);
                wheel.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                wheel.transform.localScale = new Vector3(0.72f, 0.20f, 0.72f);

                var col = wheel.GetComponent<Collider>();
                if (col != null) Object.Destroy(col);

                var mr = wheel.GetComponent<MeshRenderer>();
                mr.sharedMaterial = tyreMat;
                wheels[i] = wheel.transform;
            }

            // lights
            var headMat = MaterialKit.Glow(new Color(1f, 0.92f, 0.75f), 1.6f);
            var tailMat = MaterialKit.Glow(new Color(1f, 0.16f, 0.10f), 1.2f);
            var glowMesh = ShapeKit.QuadXY(0.42f, 0.18f);

            for (int s = -1; s <= 1; s += 2)
            {
                var head = MeshKit.MeshObject("Headlight", glowMesh, headMat, visual);
                head.transform.localPosition = new Vector3(s * 0.62f, 0.50f, 2.12f);

                var tail = MeshKit.MeshObject("Taillight", glowMesh, tailMat, visual);
                tail.transform.localPosition = new Vector3(s * 0.66f, 0.62f, -2.06f);
                tail.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            }

            // physics
            var rb = root.AddComponent<Rigidbody>();
            rb.mass = 1150f;

            var box = root.AddComponent<BoxCollider>();
            box.size = new Vector3(1.9f, 1.15f, 4.3f);
            box.center = new Vector3(0f, 0.62f, 0f);

            return root;
        }
    }
}
