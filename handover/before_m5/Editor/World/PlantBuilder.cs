using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.Collections;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Sapuwa.EditorTools
{
    /// <summary>
    /// Grass: 5,400 tufts become a few patches, each one mesh with its baked light inside, so a meadow is a handful of
    /// draw calls. Far trees: one mesh of cards with pictures of the real trees. Run after the light is baked.
    /// </summary>
    public static class PlantBuilder
    {
        const float Cell = 9f;
        const string Gen = WorldBuilder.Gen;

        [MenuItem("Sapuwa/5 Grass and far trees")]
        public static void Run()
        {
            WorldBuilder.TurnProbes(0f);
            var scene = EditorSceneManager.OpenScene(WorldBuilder.Scene);
            var world = scene.GetRootGameObjects().First(o => o.name == "World").transform;
            foreach (string n in new[] { "Grass", "FarTrees" }) if (world.Find(n)) Object.DestroyImmediate(world.Find(n).gameObject);
            var l = new Layout();
            Grass(l, world);
            Far(l, world);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            WorldBuilder.Leaves();
            WorldBuilder.SkyProbes();
        }

        /// only the grass, after a change of where it may grow. What hides what has to be baked again afterwards.
        public static void GrassAgain()
        {
            WorldBuilder.TurnProbes(0f);
            var scene = EditorSceneManager.OpenScene(WorldBuilder.Scene);
            var world = scene.GetRootGameObjects().First(o => o.name == "World").transform;
            if (world.Find("Grass")) Object.DestroyImmediate(world.Find("Grass").gameObject);
            Grass(new Layout(), world);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            WorldBuilder.SkyProbes();
        }

        // --- grass ----------------------------------------------------------------------------------

        struct Tuft { public Layout.Surface s; public Matrix4x4 at; public float order; }

        static void Grass(Layout l, Transform world)
        {
            var root = new GameObject("Grass").transform;
            root.SetParent(world, false);
            var kinds = new Dictionary<string, Layout.Surface>();
            var cells = new Dictionary<(string mat, int x, int z), List<Tuft>>();
            var dice = new System.Random(7);
            foreach (var j in l.Json["multi"].Where(m => ((string)m["path"]).StartsWith("Grass")))
            {
                string id = (string)j["mesh"];
                if (!kinds.TryGetValue(id, out var s)) kinds[id] = s = l.Mesh(id)[0];
                foreach (var x in j["xf"])
                {
                    Layout.Place(Layout.F(x), out var p, out var r, out var k);
                    float order = (float)dice.NextDouble();
                    if (Layout.Bare(p.x, p.z) > 0.25f) continue;                   // trodden away
                    var key = (s.mat, Mathf.FloorToInt(p.x / Cell), Mathf.FloorToInt(p.z / Cell));
                    if (!cells.TryGetValue(key, out var c)) cells[key] = c = new List<Tuft>();
                    c.Add(new Tuft { s = s, at = Matrix4x4.TRS(p, r, k), order = order });
                }
            }
            foreach (string f in Directory.GetFiles(Gen, "grass_*.asset")) AssetDatabase.DeleteAsset(f);
            int verts = 0, tris = 0;
            foreach (var (key, list) in cells)
            {
                list.Sort((a, b) => a.order.CompareTo(b.order));
                string name = $"{key.mat}_{key.x}_{key.z}";
                var centre = new Vector3((key.x + 0.5f) * Cell, 0, (key.z + 0.5f) * Cell);
                var o = new GameObject(name);
                o.transform.SetParent(root, false);
                o.transform.position = centre;
                var levels = new List<LOD>();
                var g = o.AddComponent<LODGroup>();
                // every tuft near, every second one further away; the shader lets the last metres sink into the ground
                foreach (var (part, metres) in new[] { (1f, 17f), (0.5f, 42f) })
                {
                    var m = Patch(list.Take(Mathf.Max(1, Mathf.CeilToInt(list.Count * part))).ToList(), centre);
                    verts += m.vertexCount; tris += (int)m.GetIndexCount(0) / 3;
                    var part_ = new GameObject(part >= 1f ? "all" : "half");
                    part_.transform.SetParent(o.transform, false);
                    part_.AddComponent<MeshFilter>().sharedMesh = WorldBuilder.Keep(m, $"grass_{name}_{(part >= 1f ? 0 : 1)}");
                    var r = part_.AddComponent<MeshRenderer>();
                    r.sharedMaterial = MaterialBuilder.Get(key.mat);
                    r.shadowCastingMode = ShadowCastingMode.Off;
                    r.lightProbeUsage = LightProbeUsage.Off;
                    r.reflectionProbeUsage = ReflectionProbeUsage.Off;
                    GameObjectUtility.SetStaticEditorFlags(part_, StaticEditorFlags.OccludeeStatic);
                    levels.Add(new LOD(0.5f / (levels.Count + 1), new Renderer[] { r }));
                }
                g.SetLODs(levels.ToArray());
                g.RecalculateBounds();
                g.size = Cell;                                                        // the same distances for full and for thin patches
                g.SetLODs(new[] { new LOD(WorldBuilder.HeightAt(g, 17f), levels[0].renderers), new LOD(WorldBuilder.HeightAt(g, 42f), levels[1].renderers) });
            }
            Debug.Log($"PLANTS {cells.Count} grass patches, {verts} vertices, {tris} triangles");
        }

        struct Vertex { public ushort x, y, z, high; public sbyte nx, ny, nz, nw; public Color32 light; public ushort u, v; }

        static Mesh Patch(List<Tuft> tufts, Vector3 centre)
        {
            var v = new List<Vertex>();
            var ix = new List<int>();
            var lo = Vector3.one * 1e9f; var hi = -lo;
            foreach (var t in tufts)
            {
                Vector3 foot = t.at.GetColumn(3);
                Color32 light = Baked(foot + Vector3.up * 0.25f);
                var map = new Dictionary<(Vector3, Vector2), int>();
                foreach (int q in t.s.i)
                {
                    var key = (t.s.v[q], t.s.uv[q]);
                    if (!map.TryGetValue(key, out int w))
                    {
                        map[key] = w = v.Count;
                        Vector3 p = t.at.MultiplyPoint3x4(t.s.v[q]);
                        // blades light up like the ground they stand on, not like small mirrors in all directions
                        Vector3 n = Vector3.Lerp(t.at.MultiplyVector(t.s.n[q]).normalized, Vector3.up, 0.35f).normalized;
                        lo = Vector3.Min(lo, p - centre); hi = Vector3.Max(hi, p - centre);
                        v.Add(new Vertex
                        {
                            x = Mathf.FloatToHalf(p.x - centre.x), y = Mathf.FloatToHalf(p.y - centre.y), z = Mathf.FloatToHalf(p.z - centre.z),
                            high = Mathf.FloatToHalf(Mathf.Max(p.y - foot.y, 0f)),
                            nx = (sbyte)(n.x * 127), ny = (sbyte)(n.y * 127), nz = (sbyte)(n.z * 127), light = light,
                            u = Mathf.FloatToHalf(t.s.uv[q].x), v = Mathf.FloatToHalf(t.s.uv[q].y),
                        });
                    }
                    ix.Add(w);
                }
            }
            var m = new Mesh { indexFormat = v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            m.SetVertexBufferParams(v.Count, new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float16, 4),
                new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.SNorm8, 4), new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float16, 2));
            m.SetVertexBufferData(v.ToArray(), 0, 0, v.Count);
            m.SetIndices(ix, MeshTopology.Triangles, 0, false);
            hi += Vector3.one * 0.15f; lo -= new Vector3(0.15f, 0.6f, 0.15f);                 // room for the wind
            m.bounds = new Bounds((lo + hi) / 2f, hi - lo);
            m.UploadMeshData(false);
            return m;
        }

        /// bounced light and sky at a place, square root and halved to fit 8 bits; alpha = how much sun the baked shadow leaves
        static Color32 Baked(Vector3 at)
        {
            var sh = new SphericalHarmonicsL2[1];
            var occ = new Vector4[1];
            LightProbes.CalculateInterpolatedLightAndOcclusionProbes(new[] { at }, sh, occ);
            var c = new Color[1];
            sh[0].Evaluate(new[] { Vector3.up }, c);
            var side = new Color[4];
            sh[0].Evaluate(new[] { Vector3.left, Vector3.right, Vector3.forward, Vector3.back }, side);
            Color mean = c[0] * 0.5f + (side[0] + side[1] + side[2] + side[3]) * 0.125f;
            byte B(float f) => (byte)Mathf.RoundToInt(Mathf.Sqrt(Mathf.Clamp01(Mathf.Max(f, 0f) / 2f)) * 255f);
            return new Color32(B(mean.r), B(mean.g), B(mean.b), (byte)Mathf.RoundToInt(Mathf.Clamp01(occ[0].x) * 255f));
        }

        // --- far trees ------------------------------------------------------------------------------

        // row in the picture: which mesh, and how it is turned, so that the most common tree has two faces
        static readonly (string mesh, float turn)[] Rows = { ("far_tree_peepal_small", 0), ("far_tree_peepal_small", 130), ("far_tree_peepal_tall", 0), ("far_palm_c", 0) };
        const float NearEdge = 22f;                      // trees within this many metres of the walkable ground get a real model too

        static void Far(Layout l, Transform world)
        {
            var root = new GameObject("FarTrees").transform;
            root.SetParent(world, false);
            var meshes = new Dictionary<string, (Mesh m, Material[] mats)>();
            foreach (string id in Rows.Select(r => r.mesh).Distinct())
            {
                var s = l.Mesh(id);
                var parts = s.Select(x => new CombineInstance { mesh = Layout.Plain(id, x), transform = Matrix4x4.identity }).ToArray();
                var m = new Mesh();
                m.CombineMeshes(parts, false, false);
                meshes[id] = (WorldBuilder.Keep(m, id), s.Select(x => MaterialBuilder.Get(x.mat)).ToArray());
            }
            Vector2[] size = Photograph(meshes);

            var feet = new List<Vector3>(); var corner = new List<Vector2>(); var what = new List<Vector4>(); var ix = new List<int>();
            var real = new List<Renderer>(); var at = new List<Vector3>();
            int n = 0;
            foreach (var j in l.Json["multi"].Where(m => ((string)m["path"]).StartsWith("FarTrees")))
                foreach (var x in j["xf"])
                {
                    Layout.Place(Layout.F(x), out var p, out _, out var k);
                    string id = (string)j["mesh"];
                    int row = System.Array.FindIndex(Rows, r => r.mesh == id);
                    if (row == 0 && n++ % 2 == 1) row = 1;
                    float away = new Vector2(Mathf.Max(Mathf.Abs(p.x) - 24f, 0f), Mathf.Max(-14f - p.z, 0f, p.z - 48f)).magnitude;
                    bool near = away < NearEdge;
                    int b = feet.Count;
                    foreach (var c in new[] { new Vector2(-1, 0), new Vector2(-1, 1), new Vector2(1, 1), new Vector2(1, 0) })
                    {
                        feet.Add(p); corner.Add(c);
                        what.Add(new Vector4(size[row].x * k.x, size[row].y * k.y, row, near ? 1 : 0));
                    }
                    ix.AddRange(new[] { b, b + 1, b + 2, b, b + 2, b + 3 });
                    if (!near) continue;
                    var o = new GameObject(id);
                    o.transform.SetParent(root, false);
                    o.transform.SetPositionAndRotation(p, Quaternion.Euler(0, Rows[row].turn, 0));
                    o.transform.localScale = k;
                    o.AddComponent<MeshFilter>().sharedMesh = meshes[id].m;
                    var r = o.AddComponent<MeshRenderer>();
                    r.sharedMaterials = meshes[id].mats;
                    r.shadowCastingMode = ShadowCastingMode.Off;
                    r.reflectionProbeUsage = ReflectionProbeUsage.Off;
                    GameObjectUtility.SetStaticEditorFlags(o, StaticEditorFlags.OccludeeStatic);
                    real.Add(r); at.Add(p);
                }
            var mesh = new Mesh { indexFormat = IndexFormat.UInt16 };
            mesh.SetVertices(feet); mesh.SetUVs(0, corner); mesh.SetUVs(1, what);
            mesh.SetTriangles(ix, 0);
            var box = mesh.bounds; box.Expand(new Vector3(16, 40, 16)); mesh.bounds = box;
            var cards = new GameObject("Cards");
            cards.transform.SetParent(root, false);
            cards.AddComponent<MeshFilter>().sharedMesh = WorldBuilder.Keep(mesh, "far_tree_cards");
            var mr = cards.AddComponent<MeshRenderer>();
            var mat = CardMaterial();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.lightProbeUsage = LightProbeUsage.Off;
            mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
            var f = root.gameObject.AddComponent<FarTrees>();
            f.cards = mat; f.real = real.ToArray(); f.feet = at.ToArray();
            Debug.Log($"PLANTS {feet.Count / 4} far trees in one mesh, {real.Count} with a real model");
        }

        /// the photographs of the far trees again through the import rules
        public static void Photos()
        {
            AssetDatabase.ImportAsset(Gen + "far_trees_BaseColor.png", ImportAssetOptions.ForceUpdate);
            var t = AssetDatabase.LoadAssetAtPath<Texture2D>(Gen + "far_trees_BaseColor.png");
            Debug.Log($"PLANTS photographs {t.width}x{t.height} {t.format}, streaming {t.streamingMipmaps}");
        }

        static Material CardMaterial()
        {
            string p = "Assets/_Game/Materials/far_tree_cards.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (!m) { m = new Material(Shader.Find("Sapuwa/FarTree")); AssetDatabase.CreateAsset(m, p); }
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Gen + "far_trees_BaseColor.png"));
            m.SetFloat("_Bright", 2f);
            m.SetFloat("_Near", 24f);
            EditorUtility.SetDirty(m);
            return m;
        }

        /// takes the pictures: 4 trees from 8 sides, with the light of the evening. Returns half width and height of each frame
        static Vector2[] Photograph(Dictionary<string, (Mesh m, Material[] mats)> meshes)
        {
            const int W = 512, H = 512;
            var size = new Vector2[Rows.Length];
            var atlas = new Texture2D(W * 8, H * Rows.Length, TextureFormat.RGBA32, false);
            bool fog = RenderSettings.fog;
            RenderSettings.fog = false;
            var o = new GameObject("photo tree") { layer = 31 };
            var filter = o.AddComponent<MeshFilter>();
            var r = o.AddComponent<MeshRenderer>();
            r.lightProbeUsage = LightProbeUsage.CustomProvided;
            var block = new MaterialPropertyBlock();
            // open field: the light of the probe furthest from the houses
            var sh = new SphericalHarmonicsL2[1]; var occ = new Vector4[1];
            LightProbes.CalculateInterpolatedLightAndOcclusionProbes(new[] { new Vector3(0, 12, 105) }, sh, occ);
            block.CopySHCoefficientArraysFrom(sh);
            block.CopyProbeOcclusionArrayFrom(new[] { Vector4.one });
            r.SetPropertyBlock(block);
            var cam = new GameObject("photo camera").AddComponent<Camera>();
            cam.orthographic = true;
            cam.cullingMask = 1 << 31;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.nearClipPlane = 0.1f; cam.farClipPlane = 60f;
            var data = cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = false;
            data.antialiasing = AntialiasingMode.None;
            var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear) { antiAliasing = 1 };
            cam.targetTexture = rt;
            var foot = new Vector3(0, 300, 0);
            for (int row = 0; row < Rows.Length; row++)
            {
                var (m, mats) = meshes[Rows[row].mesh];
                filter.sharedMesh = m;
                r.sharedMaterials = mats;
                o.transform.SetPositionAndRotation(foot, Quaternion.Euler(0, Rows[row].turn, 0));
                float half = 0f;
                foreach (var v in m.vertices) half = Mathf.Max(half, new Vector2(v.x, v.z).magnitude);
                float high = m.bounds.max.y;
                size[row] = new Vector2(half, high);
                cam.orthographicSize = high / 2f;
                cam.aspect = half * 2f / high;
                for (int n = 0; n < 8; n++)
                {
                    float a = n * Mathf.PI / 4f;
                    Vector3 to = new(Mathf.Sin(a), 0, Mathf.Cos(a));
                    cam.transform.SetPositionAndRotation(foot + to * 25f + Vector3.up * high / 2f, Quaternion.LookRotation(-to));
                    Color[] dark = Shoot(cam, rt, Color.black), light = Shoot(cam, rt, Color.white);
                    atlas.SetPixels(n * W, row * H, W, H, Cut(dark, light, W, H));
                }
            }
            RenderSettings.fog = fog;
            Object.DestroyImmediate(o); Object.DestroyImmediate(cam.gameObject);
            atlas.Apply();
            string path = Gen + "far_trees_BaseColor.png";
            File.WriteAllBytes(path, atlas.EncodeToPNG());
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            return size;
        }

        static Color[] Shoot(Camera cam, RenderTexture rt, Color back)
        {
            cam.backgroundColor = back;
            cam.Render();
            RenderTexture.active = rt;
            var t = new Texture2D(rt.width, rt.height, TextureFormat.RGBAFloat, false, true);
            t.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            RenderTexture.active = null;
            var c = t.GetPixels();
            Object.DestroyImmediate(t);
            return c;
        }

        /// alpha = where black and white backgrounds give the same colour; the colour is halved, because sunlit leaves are brighter than 1
        static Color[] Cut(Color[] dark, Color[] light, int w, int h)
        {
            var c = new Color[dark.Length];
            Color sum = Color.clear; int n = 0;
            for (int i = 0; i < c.Length; i++)
            {
                float a = 1f - Mathf.Clamp01((light[i].r - dark[i].r + light[i].g - dark[i].g + light[i].b - dark[i].b) / 3f);
                c[i] = new Color(Mathf.LinearToGammaSpace(Mathf.Clamp01(dark[i].r * 0.5f)), Mathf.LinearToGammaSpace(Mathf.Clamp01(dark[i].g * 0.5f)), Mathf.LinearToGammaSpace(Mathf.Clamp01(dark[i].b * 0.5f)), a > 0.5f ? 1f : 0f);
                if (a > 0.5f) { sum += c[i]; n++; }
            }
            sum /= Mathf.Max(n, 1); sum.a = 0f;
            for (int i = 0; i < c.Length; i++) if (c[i].a < 0.5f) c[i] = sum;          // no black edges in the smaller versions
            return c;
        }
    }
}
