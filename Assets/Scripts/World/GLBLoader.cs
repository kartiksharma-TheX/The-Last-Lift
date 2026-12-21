// THE LAST LIFT — GLBLoader: minimal glTF2 binary (.glb) reader for the
// photoreal prop library in Resources/Models. Zero packages, zero manifest
// changes — just JsonUtility + URP Lit. Models come from CC0 sources
// (Poly Haven via Un96/home-3d-models, Khronos glTF-Sample-Assets) with
// attribution in Assets/CREDITS.md.
//
// GLB layout:12-byte header (magic/version/length) + JSON chunk + BIN chunk.
// All primitives are TRIANGLES; nodes are TRS or matrix; images are PNG/JPEG.
//
// Mirrored coordinates: positions/negated X, rotations (x,-y,-z,w) — the
// standard glTF→Unity handedness conversion, with triangle winding reversed.

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace LastLift.World
{
    public static class GLBLoader
    {
        // ---------- glTF JSON model (JsonUtility) ----------

        [Serializable] class Gltf
        {
            public GltfBuffer[] buffers;
            public GltfBufferView[] bufferViews;
            public GltfAccessor[] accessors;
            public GltfImage[] images;
            public GltfSampler[] samplers;
            public GltfTexture[] textures;
            public GltfMaterial[] materials;
            public GltfMesh[] meshes;
            public GltfNode[] nodes;
            public GltfScene[] scenes;
            public int scene;
        }

        [Serializable] class GltfBuffer { public int byteLength; }

        [Serializable] class GltfBufferView
        {
            public int buffer;
            public int byteOffset;
            public int byteLength;
            public int byteStride;
            public int target;
        }

        [Serializable] class GltfAccessor
        {
            public int bufferView = -1;
            public int byteOffset;
            public int componentType;
            public int count;
            public string type;
            public bool normalized;
            public float[] min;
            public float[] max;
        }

        [Serializable] class GltfImage
        {
            public string name;
            public string mimeType;
            public int bufferView = -1;
        }

        [Serializable] class GltfSampler
        {
            public int wrapS = 10497;
            public int wrapT = 10497;
        }

        [Serializable] class GltfTexture
        {
            public int sampler = -1;
            public int source = -1;
        }

        [Serializable] class TexRef { public int index = -1; public float scale = 1f; public int texCoord; }

        [Serializable] class GltfPBR
        {
            public float[] baseColorFactor;
            public TexRef baseColorTexture;
            public float metallicFactor = 1f;
            public float roughnessFactor = 1f;
            public TexRef metallicRoughnessTexture;
        }

        [Serializable] class GltfMaterial
        {
            public string name;
            public GltfPBR pbrMetallicRoughness;
            public TexRef normalTexture;
            public TexRef occlusionTexture;
            public TexRef emissiveTexture;
            public float[] emissiveFactor;
            public string alphaMode;
            public float alphaCutoff = 0.5f;
            public bool doubleSided;
        }

        [Serializable] class GltfMesh { public string name; public GltfPrimitive[] primitives; }

        [Serializable] class GltfPrimitive
        {
            public GltfAttrs attributes;
            public int indices = -1;
            public int material = -1;
            public int mode = 4;
        }

        [Serializable] class GltfAttrs
        {
            public int POSITION = -1;
            public int NORMAL = -1;
            public int TEXCOORD_0 = -1;
            public int TANGENT = -1;
            public int COLOR_0 = -1;
        }

        [Serializable] class GltfNode
        {
            public string name;
            public int mesh = -1;
            public int[] children;
            public float[] translation;
            public float[] rotation;
            public float[] scale;
            public float[] matrix;
        }

        [Serializable] class GltfScene { public int[] nodes; }

        // ---------- public API ----------

        public static GameObject Spawn(string resourceName, Transform parent, Vector3 worldPos, float rotY,
            float scale = 1f, bool ground = true)
        {
            var go = Spawn(resourceName, parent);
            if (go == null) return null;
            go.transform.position = worldPos;
            go.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
            go.transform.localScale = Vector3.one * scale;
            if (ground) GroundAt(go, worldPos.y);
            return go;
        }

        /// <summary>Lift/lower the built model so its lowest point sits exactly on
        /// worldPos.y — compensates for unknown glTF origin conventions.</summary>
        static void GroundAt(GameObject go, float targetY)
        {
            var rends = go.GetComponentsInChildren<Renderer>();
            if (rends == null || rends.Length == 0) return;
            Bounds b = rends[0].bounds;
            for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
            float dy = targetY - b.min.y;
            if (Mathf.Abs(dy) > 0.0005f)
                go.transform.position += Vector3.up * dy;
        }

        // Build-once cache: floor re-dressing re-spawns the same props, and
        // re-parsing GLB JSON/BIN every arrival would hitch.
        static readonly Dictionary<string, GameObject> _templates =
            new Dictionary<string, GameObject>();

        // PC builds ship the full PhotoLibrary in StreamingAssets (see
        // windows.yml staging step) — standalone players can spawn any of the
        // 600+ library models by file name even though only19 live in
        // Resources for Android. Android never reaches this path (jar URLs).
        static Dictionary<string, string> _streamIndex;

        static byte[] LoadFromStreamingAssets(string name)
        {
            try
            {
                switch (Application.platform)
                {
                    case RuntimePlatform.WindowsPlayer:
                    case RuntimePlatform.WindowsEditor:
                    case RuntimePlatform.LinuxPlayer:
                    case RuntimePlatform.LinuxEditor:
                    case RuntimePlatform.OSXPlayer:
                    case RuntimePlatform.OSXEditor:
                        break;
                    default:
                        return null;
                }
                string root = System.IO.Path.Combine(Application.streamingAssetsPath, "PhotoLibrary");
                if (!System.IO.Directory.Exists(root)) return null;
                if (_streamIndex == null)
                {
                    _streamIndex = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                    foreach (var f in System.IO.Directory.GetFiles(
                                 root, "*.glb", System.IO.SearchOption.AllDirectories))
                        _streamIndex[System.IO.Path.GetFileNameWithoutExtension(f)] = f;
                }
                if (_streamIndex.TryGetValue(name, out var path))
                    return System.IO.File.ReadAllBytes(path);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[GLBLoader] streaming fallback failed: " + e.Message);
            }
            return null;
        }

        static Transform TemplateRoot()
        {
            var existing = GameObject.Find("GLB_Templates");
            if (existing != null) return existing.transform;
            var go = new GameObject("GLB_Templates");
            UnityEngine.Object.DontDestroyOnLoad(go);
            return go.transform;
        }

        /// <summary>Load Resources/Models/&lt;resourceName&gt; as a GLB and return the root GameObject.</summary>
        public static GameObject Spawn(string resourceName, Transform parent)
        {
            if (_templates.TryGetValue(resourceName, out var tpl) && tpl != null)
            {
                var reuse = UnityEngine.Object.Instantiate(tpl);
                reuse.name = resourceName;
                reuse.hideFlags = HideFlags.None;
                reuse.SetActive(true);
                if (parent != null) reuse.transform.SetParent(parent, false);
                reuse.AddComponent<LastLift.Core.PropLOD>();
                return reuse;
            }

            byte[] bytes = null;
            var ta = Resources.Load<TextAsset>("Models/" + resourceName);
            if (ta != null) bytes = ta.bytes;
            else bytes = LoadFromStreamingAssets(resourceName); // PC full-library path
            if (bytes == null)
            {
                Debug.LogWarning("[GLBLoader] missing model: " + resourceName);
                return null;
            }

            var root = new GameObject(resourceName);
            if (parent != null) root.transform.SetParent(parent, false);

            try
            {
                Build(bytes, root);

                // stash an inactive master for future spawns, then use a clone
                root.SetActive(false);
                root.hideFlags = HideFlags.HideAndDontSave;
                root.transform.SetParent(TemplateRoot(), true);
                _templates[resourceName] = root;

                var clone = UnityEngine.Object.Instantiate(root);
                clone.name = resourceName;
                clone.hideFlags = HideFlags.None;
                clone.SetActive(true);
                if (parent != null) clone.transform.SetParent(parent, false);
                clone.AddComponent<LastLift.Core.PropLOD>();
                return clone;
            }
            catch (Exception e)
            {
                Debug.LogError("[GLBLoader] failed to build '" + resourceName + "': " + e);
                root.name = resourceName + " (broken)";
                return root;
            }
        }

        // ---------- parsing ----------

        static void Build(byte[] data, GameObject root)
        {
            if (data.Length < 20) throw new Exception("too small");
            uint magic = BitConverter.ToUInt32(data, 0);
            if (magic != 0x46546C67u) throw new Exception("not a GLB");

            string json = null;
            byte[] bin = null;
            int pos = 12;
            while (pos + 8 <= data.Length)
            {
                int len = (int)BitConverter.ToUInt32(data, pos);
                int type = (int)BitConverter.ToUInt32(data, pos + 4);
                pos += 8;
                if (type == 0x4E4F534A) // JSON
                    json = System.Text.Encoding.UTF8.GetString(data, pos, len);
                else if (type == 0x004E4942) // BIN
                {
                    bin = new byte[len];
                    Array.Copy(data, pos, bin, 0, len);
                }
                pos += len + (len % 4 == 0 ? 0 : 4 - len % 4);
            }
            if (json == null) throw new Exception("no JSON chunk");
            if (bin == null) bin = new byte[0];

            var gltf = JsonUtility.FromJson<Gltf>(json);
            if (gltf == null) throw new Exception("bad JSON");

            var ctx = new Ctx { g = gltf, bin = bin, root = root.transform };
            LoadMaterials(ctx);
            LoadMeshes(ctx);
            LoadNodes(ctx);
        }

        class Ctx
        {
            public Gltf g;
            public byte[] bin;
            public Transform root;
            public readonly Dictionary<int, Mesh> meshes = new Dictionary<int, Mesh>();
            public readonly Dictionary<int, Material> mats = new Dictionary<int, Material>();
            public readonly Dictionary<int, List<SubMesh>> subMats = new Dictionary<int, List<SubMesh>>();
            public readonly Dictionary<int, Texture2D> albedo = new Dictionary<int, Texture2D>();
            public readonly Dictionary<int, Texture2D> normal = new Dictionary<int, Texture2D>();
        }

        // ---------- buffers / accessors ----------

        static int CompBytes(int compType) =>
            compType == 5120 || compType == 5121 ? 1 :
            compType == 5122 || compType == 5123 ? 2 : 4;

        static void ReadAccessor(Ctx ctx, int accIdx, float[] outFloats, int floatsPerElem, int count)
        {
            if (accIdx < 0 || ctx.g.accessors == null || accIdx >= ctx.g.accessors.Length) return;
            var acc = ctx.g.accessors[accIdx];
            if (acc.bufferView < 0 || ctx.g.bufferViews == null) return;
            var bv = ctx.g.bufferViews[acc.bufferView];
            int elemBytes = floatsPerElem * CompBytes(acc.componentType);
            int stride = bv.byteStride > 0 ? bv.byteStride : elemBytes;
            int baseOff = bv.byteOffset + acc.byteOffset;
            int nComp = floatsPerElem;
            var buf = ctx.bin;

            for (int i = 0; i < count; i++)
            {
                int o = baseOff + i * stride;
                for (int c = 0; c < nComp; c++)
                {
                    int co = o + c * CompBytes(acc.componentType);
                    if (co + CompBytes(acc.componentType) > buf.Length) return;
                    float v;
                    switch (acc.componentType)
                    {
                        case 5126: v = BitConverter.ToSingle(buf, co); break;
                        case 5123: v = BitConverter.ToUInt16(buf, co); break;
                        case 5125: v = BitConverter.ToUInt32(buf, co); break;
                        case 5121: v = buf[co]; break;
                        case 5122: v = BitConverter.ToInt16(buf, co); break;
                        case 5120: v = (sbyte)buf[co]; break;
                        default: v = 0f; break;
                    }
                    if (acc.normalized)
                    {
                        if (acc.componentType == 5123) v /= 65535f;
                        else if (acc.componentType == 5121) v /= 255f;
                        else if (acc.componentType == 5122) v = Mathf.Max(v / 32767f, -1f);
                        else if (acc.componentType == 5120) v = Mathf.Max(v / 127f, -1f);
                    }
                    outFloats[i * nComp + c] = v;
                }
            }
        }

        static int[] ReadIndices(Ctx ctx, int accIdx)
        {
            if (accIdx < 0 || ctx.g.accessors == null) return null;
            var acc = ctx.g.accessors[accIdx];
            if (acc.bufferView < 0) return null;
            var bv = ctx.g.bufferViews[acc.bufferView];
            int stride = bv.byteStride > 0 ? bv.byteStride : CompBytes(acc.componentType);
            int baseOff = bv.byteOffset + acc.byteOffset;
            var outIdx = new int[acc.count];
            var buf = ctx.bin;
            for (int i = 0; i < acc.count; i++)
            {
                int o = baseOff + i * stride;
                if (o + CompBytes(acc.componentType) > buf.Length) return null;
                switch (acc.componentType)
                {
                    case 5125: outIdx[i] = (int)BitConverter.ToUInt32(buf, o); break;
                    case 5123: outIdx[i] = BitConverter.ToUInt16(buf, o); break;
                    default: outIdx[i] = buf[o]; break;
                }
            }
            return outIdx;
        }

        // ---------- textures ----------

        static TextureWrapMode Wrap(int w) =>
            w == 33071 ? TextureWrapMode.Clamp :
            w == 33648 ? TextureWrapMode.Mirror : TextureWrapMode.Repeat;

        static Texture2D GetImage(Ctx ctx, int imgIdx, bool linear)
        {
            if (ctx.g.images == null || imgIdx < 0 || imgIdx >= ctx.g.images.Length) return null;
            int key = linear ? -(imgIdx + 1) : imgIdx;
            var cache = linear ? ctx.normal : ctx.albedo;
            if (cache.TryGetValue(key, out var existing) && existing != null) return existing;

            var img = ctx.g.images[imgIdx];
            if (img.bufferView < 0 || ctx.g.bufferViews == null) return null;
            var bv = ctx.g.bufferViews[img.bufferView];
            if (bv.byteOffset + bv.byteLength > ctx.bin.Length) return null;
            var bytes = new byte[bv.byteLength];
            Array.Copy(ctx.bin, bv.byteOffset, bytes, 0, bv.byteLength);

            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false, linear)
            {
                name = string.IsNullOrEmpty(img.name) ? "glb_img" + imgIdx : img.name,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Repeat
            };
            tex.LoadImage(bytes, false);

            if (ctx.g.textures != null && imgIdx < ctx.g.textures.Length)
            {
                int smp = ctx.g.textures[imgIdx].sampler;
                if (ctx.g.samplers != null && smp >= 0 && smp < ctx.g.samplers.Length)
                {
                    tex.wrapModeU = Wrap(ctx.g.samplers[smp].wrapS);
                    tex.wrapModeV = Wrap(ctx.g.samplers[smp].wrapT);
                }
            }
            cache[key] = tex;
            return tex;
        }

        // ---------- materials ----------

        static void LoadMaterials(Ctx ctx)
        {
            var g = ctx.g;
            if (g.materials == null) return;
            for (int i = 0; i < g.materials.Length; i++)
            {
                var src = g.materials[i];
                var m = new Material(Shader.Find("Universal Render Pipeline/Lit"))
                {
                    name = "M_Glb_" + (string.IsNullOrEmpty(src.name) ? i : src.name)
                };

                var pbr = src.pbrMetallicRoughness;
                Color tint = Color.white;
                if (pbr != null && pbr.baseColorFactor != null && pbr.baseColorFactor.Length >= 3)
                {
                    tint = new Color(pbr.baseColorFactor[0], pbr.baseColorFactor[1], pbr.baseColorFactor[2],
                        pbr.baseColorFactor.Length > 3 ? pbr.baseColorFactor[3] : 1f);
                }
                m.SetColor("_BaseColor", tint);
                m.SetFloat("_Metallic", pbr != null ? pbr.metallicFactor : 0f);
                m.SetFloat("_Smoothness", 1f - (pbr != null ? pbr.roughnessFactor : 0.7f));

                if (pbr != null && pbr.baseColorTexture != null && pbr.baseColorTexture.index >= 0)
                {
                    var t = GetImage(ctx, pbr.baseColorTexture.index, false);
                    if (t != null) m.SetTexture("_BaseMap", t);
                }

                if (src.normalTexture != null && src.normalTexture.index >= 0)
                {
                    var n = GetImage(ctx, src.normalTexture.index, true);
                    if (n != null)
                    {
                        m.SetTexture("_BumpMap", n);
                        m.SetFloat("_BumpScale", src.normalTexture.scale <= 0f ? 1f : src.normalTexture.scale);
                        m.EnableKeyword("_NORMALMAP");
                    }
                }

                if (src.emissiveTexture != null && src.emissiveTexture.index >= 0 &&
                    src.emissiveFactor != null && src.emissiveFactor.Length >= 3)
                {
                    var e = GetImage(ctx, src.emissiveTexture.index, false);
                    if (e != null)
                    {
                        m.SetTexture("_EmissionMap", e);
                        m.SetColor("_EmissionColor",
                            new Color(src.emissiveFactor[0], src.emissiveFactor[1], src.emissiveFactor[2]));
                        m.EnableKeyword("_EMISSION");
                        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                    }
                }

                bool transparent = src.alphaMode == "BLEND";
                m.SetFloat("_Surface", transparent ? 1f : 0f);
                m.SetFloat("_ZWrite", transparent ? 0f : 1f);
                m.renderQueue = transparent ? 3000 : -1;
                if (transparent)
                {
                    m.SetOverrideTag("RenderType", "Transparent");
                    m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                    m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                    m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                }
                else
                {
                    m.SetOverrideTag("RenderType", "Opaque");
                    m.SetFloat("_SrcBlend", (float)BlendMode.One);
                    m.SetFloat("_DstBlend", (float)BlendMode.Zero);
                }
                // winding safety net: render both sides
                m.SetFloat("_Cull", 0f);

                ctx.mats[i] = m;
            }
        }

        // ---------- meshes ----------

        class SubMesh
        {
            public Vector3[] verts;
            public Vector3[] normals;
            public Vector2[] uvs;
            public int[] tris;
            public int baseV;
            public int matIdx;
        }

        static void LoadMeshes(Ctx ctx)
        {
            var g = ctx.g;
            if (g.meshes == null) return;
            for (int mi = 0; mi < g.meshes.Length; mi++)
            {
                var src = g.meshes[mi];
                if (src.primitives == null || src.primitives.Length == 0) continue;

                var subs = new List<SubMesh>();
                int totalVerts = 0;

                for (int pi = 0; pi < src.primitives.Length; pi++)
                {
                    var prim = src.primitives[pi];
                    if (prim.attributes == null || prim.attributes.POSITION < 0) continue;
                    if (prim.mode != 4) continue; // TRIANGLES only
                    if (prim.attributes.POSITION >= g.accessors.Length) continue;

                    int vCount = g.accessors[prim.attributes.POSITION].count;
                    if (vCount <= 0) continue;

                    var pos = new float[vCount * 3];
                    ReadAccessor(ctx, prim.attributes.POSITION, pos, 3, vCount);

                    var nrm = new float[vCount * 3];
                    if (prim.attributes.NORMAL >= 0) ReadAccessor(ctx, prim.attributes.NORMAL, nrm, 3, vCount);

                    var uv = new float[vCount * 2];
                    if (prim.attributes.TEXCOORD_0 >= 0) ReadAccessor(ctx, prim.attributes.TEXCOORD_0, uv, 2, vCount);

                    int[] tris = ReadIndices(ctx, prim.indices);
                    if (tris == null || tris.Length < 3) continue;

                    // handedness: mirror X on positions and normals, reverse winding
                    for (int v = 0; v < vCount; v++)
                    {
                        pos[v * 3] = -pos[v * 3];
                        nrm[v * 3] = -nrm[v * 3];
                    }
                    for (int t = 0; t + 2 < tris.Length; t += 3)
                    {
                        int tmp = tris[t + 1];
                        tris[t + 1] = tris[t + 2];
                        tris[t + 2] = tmp;
                    }

                    var verts = new Vector3[vCount];
                    var norms = new Vector3[vCount];
                    var uvs = new Vector2[vCount];
                    for (int v = 0; v < vCount; v++)
                    {
                        verts[v] = new Vector3(pos[v * 3], pos[v * 3 + 1], pos[v * 3 + 2]);
                        var nv = new Vector3(nrm[v * 3], nrm[v * 3 + 1], nrm[v * 3 + 2]);
                        norms[v] = nv.sqrMagnitude > 1e-8f ? nv.normalized : Vector3.up;
                        uvs[v] = new Vector2(uv[v * 2], uv[v * 2 + 1]);
                    }

                    subs.Add(new SubMesh
                    {
                        verts = verts, normals = norms, uvs = uvs, tris = tris,
                        baseV = totalVerts, matIdx = prim.material
                    });
                    totalVerts += vCount;
                }

                if (subs.Count == 0 || totalVerts == 0) continue;

                var mesh = new Mesh
                {
                    name = string.IsNullOrEmpty(src.name) ? "glb_mesh" + mi : src.name
                };
                // indexFormat MUST be set before assigning triangles
                if (totalVerts > 65535) mesh.indexFormat = IndexFormat.UInt32;

                var allV = new Vector3[totalVerts];
                var allN = new Vector3[totalVerts];
                var allUV = new Vector2[totalVerts];
                foreach (var sd in subs)
                {
                    Array.Copy(sd.verts, 0, allV, sd.baseV, sd.verts.Length);
                    Array.Copy(sd.normals, 0, allN, sd.baseV, sd.normals.Length);
                    Array.Copy(sd.uvs, 0, allUV, sd.baseV, sd.uvs.Length);
                }
                mesh.vertices = allV;
                mesh.normals = allN;
                mesh.uv = allUV;
                mesh.subMeshCount = subs.Count;
                for (int s = 0; s < subs.Count; s++)
                    mesh.SetTriangles(subs[s].tris, s, false);
                mesh.RecalculateTangents();
                mesh.RecalculateBounds();

                ctx.meshes[mi] = mesh;
                // stash submesh material mapping on the mesh name-keyed side table
                ctx.subMats[mi] = subs;
            }
        }

        // ---------- scene graph ----------

        static void LoadNodes(Ctx ctx)
        {
            var g = ctx.g;
            if (g.nodes == null || g.nodes.Length == 0) return;

            var roots = new List<int>();
            if (g.scenes != null && g.scenes.Length > 0)
            {
                int sceneIdx = Mathf.Clamp(g.scene, 0, g.scenes.Length - 1);
                if (g.scenes[sceneIdx].nodes != null)
                    roots.AddRange(g.scenes[sceneIdx].nodes);
            }
            if (roots.Count == 0)
            {
                // fallback: parentless nodes
                var hasParent = new bool[g.nodes.Length];
                foreach (var n in g.nodes)
                    if (n.children != null)
                        foreach (var c in n.children)
                            if (c >= 0 && c < hasParent.Length) hasParent[c] = true;
                for (int i = 0; i < g.nodes.Length; i++)
                    if (!hasParent[i]) roots.Add(i);
            }

            var visited = new HashSet<int>();
            foreach (int n in roots)
                BuildNode(ctx, n, ctx.root, visited);
        }

        static void BuildNode(Ctx ctx, int nodeIdx, Transform parent, HashSet<int> visited)
        {
            if (nodeIdx < 0 || nodeIdx >= ctx.g.nodes.Length || visited.Contains(nodeIdx)) return;
            visited.Add(nodeIdx);

            var n = ctx.g.nodes[nodeIdx];
            var go = new GameObject(string.IsNullOrEmpty(n.name) ? "node" + nodeIdx : n.name);
            go.transform.SetParent(parent, false);

            // --- transform conversion into mirrored space ---
            if (n.matrix != null && n.matrix.Length == 16)
            {
                // column-major glTF matrix. Conjugate by S=diag(-1,1,1):
                // translation (-tx,ty,tz); columns1,2 flip x; column0 flips y,z;
                // scale magnitudes unchanged.
                var m = n.matrix;
                var c1 = new Vector3(-m[4], m[5], m[6]);
                var c2 = new Vector3(-m[8], m[9], m[10]);
                float sx = new Vector3(m[0], m[1], m[2]).magnitude;
                float sy = c1.magnitude;
                float sz = c2.magnitude;
                Quaternion q = Quaternion.identity;
                if (sx > 1e-8f && sy > 1e-8f && sz > 1e-8f)
                    q = Quaternion.LookRotation(c2 / sz, c1 / sy);
                go.transform.localPosition = new Vector3(-m[12], m[13], m[14]);
                go.transform.localRotation = q;
                go.transform.localScale = new Vector3(sx, sy, sz);
            }
            else
            {
                var t = n.translation != null && n.translation.Length == 3
                    ? new Vector3(-n.translation[0], n.translation[1], n.translation[2])
                    : Vector3.zero;
                var q = Quaternion.identity;
                if (n.rotation != null && n.rotation.Length == 4)
                {
                    // glTF (x,y,z,w) → mirrored (x,-y,-z,w)
                    q = new Quaternion(n.rotation[0], -n.rotation[1], -n.rotation[2], n.rotation[3]);
                }
                var s = n.scale != null && n.scale.Length == 3
                    ? new Vector3(n.scale[0], n.scale[1], n.scale[2])
                    : Vector3.one;
                go.transform.localPosition = t;
                go.transform.localRotation = q;
                go.transform.localScale = s;
            }

            if (n.mesh >= 0 && ctx.meshes.TryGetValue(n.mesh, out var mesh))
            {
                var mf = go.AddComponent<MeshFilter>();
                mf.sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.shadowCastingMode = ShadowCastingMode.On;
                mr.receiveShadows = true;

                int subCount = mesh.subMeshCount;
                var mats = new Material[subCount];
                ctx.subMats.TryGetValue(n.mesh, out var subs);
                for (int s = 0; s < subCount; s++)
                {
                    int matIdx = subs != null && s < subs.Count ? subs[s].matIdx : -1;
                    if (matIdx >= 0 && ctx.mats.TryGetValue(matIdx, out var mm) && mm != null)
                        mats[s] = mm;
                    else
                        mats[s] = FallbackMat();
                }
                mr.sharedMaterials = mats;

                // simple collision so props are solid
                var bc = go.AddComponent<BoxCollider>();
                bc.center = mesh.bounds.center;
                bc.size = mesh.bounds.size;
            }

            if (n.children != null)
                foreach (int c in n.children)
                    BuildNode(ctx, c, go.transform, visited);
        }

        static Material fallback;
        static Material FallbackMat()
        {
            if (fallback == null)
            {
                fallback = new Material(Shader.Find("Universal Render Pipeline/Lit"))
                {
                    name = "M_Glb_default",
                    color = new Color(0.7f, 0.7f, 0.7f)
                };
                fallback.SetFloat("_Smoothness", 0.35f);
            }
            return fallback;
        }
    }
}
