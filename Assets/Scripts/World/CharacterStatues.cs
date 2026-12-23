using UnityEngine;
using LastLift.Core;

namespace LastLift.World
{
    /// <summary>
    /// The birthday-shrine statue pair: a real Doraemon model (CC-BY-4.0,
    /// credited in Assets/CREDITS.md) beside a code-built Nobita statue, both on
    /// lit plinths. Spawned on floors 47 (first thing the player sees) and 52
    /// (the apartment birthday from Chapter 1).
    /// </summary>
    public static class CharacterStatues
    {
        public static void SpawnPair(Transform parent, Vector3 origin, float rotY = 0f)
        {
            var root = new GameObject("character_statues");
            root.transform.SetParent(parent, false);
            root.transform.position = origin;
            root.transform.rotation = Quaternion.Euler(0f, rotY, 0f);

            Plinth(root.transform, new Vector3(-0.95f, 0f, 0f));
            Plinth(root.transform, new Vector3(0.95f, 0f, 0f));

            // Doraemon — real GLB model (see CREDITS.md for attribution).
            GLBLoader.Spawn("doraemon", root.transform,
                new Vector3(-0.95f, 0.44f, 0f), 180f, 0.42f);

            // Nobita — procedural, glossy statue finish.
            BuildNobita(root.transform, new Vector3(0.95f, 0.42f, 0f));
        }

        static void Plinth(Transform parent, Vector3 pos)
        {
            var concrete = MaterialKit.Concrete();
            var trim = MaterialKit.Flat("statue_trim", new Color(0.62f, 0.58f, 0.50f), 0.75f);
            MeshKit.Spawn("plinth_base", MeshKit.Box(new Vector3(0.90f, 0.38f, 0.90f)),
                concrete, parent, pos + new Vector3(0f, 0.19f, 0f), default, false);
            MeshKit.Spawn("plinth_top", MeshKit.Box(new Vector3(1.00f, 0.05f, 1.00f)),
                trim, parent, pos + new Vector3(0f, 0.405f, 0f), default, false);
        }

        static void BuildNobita(Transform parent, Vector3 basePos)
        {
            var f = new GameObject("nobita_statue").transform;
            f.SetParent(parent, false);
            f.localPosition = basePos;

            var skin = MaterialKit.Flat("nobita_skin", new Color(0.96f, 0.82f, 0.66f), 0.55f);
            var yellow = MaterialKit.Flat("nobita_shirt", new Color(0.98f, 0.84f, 0.16f), 0.65f);
            var blue = MaterialKit.Flat("nobita_shorts", new Color(0.16f, 0.32f, 0.78f), 0.65f);
            var black = MaterialKit.Flat("nobita_hair", new Color(0.05f, 0.05f, 0.055f), 0.75f);
            var lens = MaterialKit.Flat("nobita_lens", new Color(0.94f, 0.96f, 0.98f), 0.85f);
            var shoe = MaterialKit.Flat("nobita_shoe", new Color(0.88f, 0.90f, 0.92f), 0.6f);

            // legs, shorts, shoes
            Part(MeshKit.Cylinder(0.052f, 0.28f), skin, f, new Vector3(-0.072f, 0.14f, 0f));
            Part(MeshKit.Cylinder(0.052f, 0.28f), skin, f, new Vector3(0.072f, 0.14f, 0f));
            Part(MeshKit.Box(new Vector3(0.29f, 0.15f, 0.185f)), blue, f, new Vector3(0f, 0.345f, 0f));
            Part(MeshKit.Box(new Vector3(0.105f, 0.055f, 0.16f)), shoe, f, new Vector3(-0.072f, 0.028f, -0.02f));
            Part(MeshKit.Box(new Vector3(0.105f, 0.055f, 0.16f)), shoe, f, new Vector3(0.072f, 0.028f, -0.02f));

            // yellow shirt torso + collar
            Part(MeshKit.Box(new Vector3(0.33f, 0.36f, 0.195f)), yellow, f, new Vector3(0f, 0.60f, 0f));
            Part(MeshKit.Box(new Vector3(0.14f, 0.05f, 0.14f)), white_(0.93f, 0.94f, 0.95f), f, new Vector3(0f, 0.79f, 0f));

            // arms (angled out) + hands
            Part(MeshKit.Cylinder(0.043f, 0.33f), yellow, f, new Vector3(-0.205f, 0.66f, 0f), new Vector3(0f, 0f, 18f));
            Part(MeshKit.Cylinder(0.043f, 0.33f), yellow, f, new Vector3(0.205f, 0.66f, 0f), new Vector3(0f, 0f, -18f));
            Part(MeshKit.Sphere(0.055f, 12), skin, f, new Vector3(-0.25f, 0.49f, 0f));
            Part(MeshKit.Sphere(0.055f, 12), skin, f, new Vector3(0.25f, 0.49f, 0f));

            // head + iconic black bowl-cut (back/top cap)
            Part(MeshKit.Sphere(0.165f, 20), skin, f, new Vector3(0f, 0.97f, 0f));
            Part(MeshKit.Sphere(0.176f, 20), black, f, new Vector3(0f, 1.005f, 0.030f));

            // round glasses (face towards -Z, the incoming player)
            Part(MeshKit.Cylinder(0.062f, 0.012f, 18), black, f, new Vector3(-0.072f, 0.975f, -0.135f), new Vector3(90f, 0f, 0f));
            Part(MeshKit.Cylinder(0.062f, 0.012f, 18), black, f, new Vector3(0.072f, 0.975f, -0.135f), new Vector3(90f, 0f, 0f));
            Part(MeshKit.Cylinder(0.050f, 0.014f, 18), lens, f, new Vector3(-0.072f, 0.975f, -0.140f), new Vector3(90f, 0f, 0f));
            Part(MeshKit.Cylinder(0.050f, 0.014f, 18), lens, f, new Vector3(0.072f, 0.975f, -0.140f), new Vector3(90f, 0f, 0f));
            Part(MeshKit.Box(new Vector3(0.045f, 0.012f, 0.012f)), black, f, new Vector3(0f, 0.975f, -0.140f));

            // mouth line
            Part(MeshKit.Box(new Vector3(0.075f, 0.010f, 0.010f)), black, f, new Vector3(0f, 0.905f, -0.150f));
        }

        static Material white_(float r, float g, float b)
        {
            return MaterialKit.Flat("nobita_collar", new Color(r, g, b), 0.6f);
        }

        static void Part(Mesh mesh, Material mat, Transform p, Vector3 pos, Vector3 euler)
        {
            var go = MeshKit.Spawn(mesh.name, mesh, mat, p, pos, euler, false);
            if (go == null) return;
        }

        static void Part(Mesh mesh, Material mat, Transform p, Vector3 pos)
        {
            Part(mesh, mat, p, pos, Vector3.zero);
        }
    }
}
