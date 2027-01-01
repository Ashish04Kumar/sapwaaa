using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Sapuwa.EditorTools
{
    /// <summary>
    /// Builds everything in the village that does not move: Assets/_Game/Scenes/Village.unity, root "World".
    /// Order: Build, BakeLight, Plants (grass and far trees use the baked light), Occlusion.
    /// </summary>
    public static class WorldBuilder
    {
        public const string Scene = "Assets/_Game/Scenes/Village.unity", Gen = "Assets/_Game/Art/Generated/";
        const string Art = "Assets/_Game/Art/";
        const StaticEditorFlags Still = StaticEditorFlags.ContributeGI | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic;

        // small things that need not be drawn from far away: metres
        static readonly Dictionary<string, float> Near = new()
        {
            { "Charpai", 45 }, { "Matka", 35 }, { "Jute_Sack", 35 }, { "Hand_Pump", 45 }, { "Thela", 55 }, { "Bicycle", 45 }, { "Letter_Box", 40 },
            { "Hay_Stack", 60 }, { "Tea_Boiler", 25 }, { "Banana_Plant", 60 }, { "Shop_Goods", 30 }, { "Electric_Pole", 90 },
        };
        // these are built by the cast builder, because they live
        static readonly HashSet<string> Cast = new() { "Bull", "auto_rickshaw" };

        [MenuItem("Sapuwa/3 Build the village")]
        public static void Build()
        {
            Directory.CreateDirectory(Gen);
            var scene = File.Exists(Scene) ? EditorSceneManager.OpenScene(Scene) : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            foreach (var old in scene.GetRootGameObjects().Where(o => o.name == "World")) Object.DestroyImmediate(old);
            var world = new GameObject("World").transform;
            var l = new Layout();
            Ground(l, Group("Ground", world));
            Walls(l, Group("Walls", world));
            Things(l, world);
            Solids(l, Group("Solid", world));
            Light(world);
            Physics.SyncTransforms();
            Probes(Group("Probes", world));
            EditorSceneManager.SaveScene(scene, Scene);
            AssetDatabase.SaveAssets();
            Debug.Log("WORLD built");
        }

        static Transform Group(string n, Transform p)
        {
            var t = new GameObject(n).transform;
            t.SetParent(p, false);
            return t;
        }

        /// keeps the asset (and so every reference to it) when a mesh is built again
        public static Mesh Keep(Mesh m, string name)
        {
            string path = Gen + name + ".asset";
            m.name = name;
            m.RecalculateUVDistributionMetrics();       // how large the picture lies on the shape: without it streaming loads too small a picture and all looks soft
            var old = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (!old) { AssetDatabase.CreateAsset(m, path); return m; }
            EditorUtility.CopySerialized(m, old);
            Object.DestroyImmediate(m);
            return old;
        }

        static GameObject Draw(string name, Mesh m, Material mat, Transform p, StaticEditorFlags flags, float lightmap = 1f, bool shadow = true)
        {
            var o = new GameObject(name);
            o.transform.SetParent(p, false);
            o.AddComponent<MeshFilter>().sharedMesh = m;
            var r = o.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
            GameObjectUtility.SetStaticEditorFlags(o, flags);
            Light(r, lightmap);
            return o;
        }

        static void Light(MeshRenderer r, float lightmap)
        {
            r.receiveGI = lightmap > 0f ? ReceiveGI.Lightmaps : ReceiveGI.LightProbes;
            r.scaleInLightmap = Mathf.Max(lightmap, 0f);
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;       // one sky for all, nothing to look up per object
        }

        // --- ground ---------------------------------------------------------------------------------

        /// the ground in tiles, so that what is behind the camera costs nothing; fine baked light only where people walk
        static void Ground(Layout l, Transform p)
        {
            var s = l.Mesh("ground")[0];
            var tiles = new Dictionary<Vector2Int, List<int>>();
            for (int k = 0; k < s.i.Length; k += 3)
            {
                Vector3 c = (s.v[s.i[k]] + s.v[s.i[k + 1]] + s.v[s.i[k + 2]]) / 3f;
                bool inside = c.x > -30 && c.x < 30 && c.z > -20 && c.z < 55;
                var id = inside ? new Vector2Int(Mathf.FloorToInt((c.x + 30) / 20f), Mathf.FloorToInt((c.z + 20) / 18.75f)) : new Vector2Int(c.x < 0 ? 100 : 101, c.z < 17 ? 0 : 1);
                if (!tiles.TryGetValue(id, out var t)) tiles[id] = t = new List<int>();
                t.Add(s.i[k]); t.Add(s.i[k + 1]); t.Add(s.i[k + 2]);
            }
            var mat = MaterialBuilder.Get("ground");
            foreach (var (id, tri) in tiles)
            {
                var map = new Dictionary<int, int>();
                List<Vector3> v = new(), n = new(); List<Color32> c = new(); List<Vector4> g = new();
                var ix = new int[tri.Count];
                for (int k = 0; k < ix.Length; k++)
                {
                    int q = tri[k];
                    if (!map.TryGetValue(q, out int w))
                    {
                        map[q] = w = v.Count;
                        v.Add(s.v[q]); n.Add(s.n[q]);
                        c.Add(Ground(s, q));
                        Vector3 t = Vector3.ProjectOnPlane(Vector3.right, s.n[q]).normalized;
                        g.Add(new Vector4(t.x, t.y, t.z, -1));
                    }
                    ix[k] = w;
                }
                var m = new Mesh();
                m.SetVertices(v); m.SetNormals(n); m.SetTangents(g); m.SetColors(c);
                m.SetTriangles(ix, 0);
                m.RecalculateBounds();
                var b = m.bounds;
                float wide = Mathf.Max(b.size.x, b.size.z);
                m.SetUVs(1, v.Select(x => new Vector2((x.x - b.min.x) / wide, (x.z - b.min.z) / wide)).ToList());
                m.Optimize();
                bool near = id.x < 100;
                Draw($"Ground_{id.x}_{id.y}", Keep(m, $"ground_{id.x}_{id.y}"), mat, p, Still, near ? 0.8f : 0.12f, false);
            }
        }

        static Color32 Ground(Layout.Surface s, int q) => Layout.Trodden(s.v[q], new Color(s.c[q].r, s.c[q].g, Mathf.Clamp01(s.c[q].b * 0.5f), 1));

        /// only the colours of the ground again (lane, grass); shape and baked light stay
        public static void PaintGround()
        {
            var s = new Layout().Mesh("ground")[0];
            Vector3Int Key(Vector3 p) => Vector3Int.RoundToInt(p * 100f);
            var at = new Dictionary<Vector3Int, int>();
            for (int q = 0; q < s.v.Length; q++) at[Key(s.v[q])] = q;
            int n = 0, lost = 0;
            foreach (string f in Directory.GetFiles(Gen, "ground_*.asset"))
            {
                var m = AssetDatabase.LoadAssetAtPath<Mesh>(f);
                var v = m.vertices; var c = m.colors32;
                for (int k = 0; k < v.Length; k++)
                {
                    if (!at.TryGetValue(Key(v[k]), out int q)) { lost++; continue; }
                    Color32 now = Ground(s, q);
                    if (now.r != c[k].r || now.g != c[k].g) { c[k] = now; n++; }
                }
                m.colors32 = c;
                EditorUtility.SetDirty(m);
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"WORLD {n} points of the ground have a new colour, {lost} not found");
        }

        // --- walls, wires ---------------------------------------------------------------------------

        static void Walls(Layout l, Transform p)
        {
            foreach (var j in l.Json["mesh_nodes"])
            {
                string id = (string)j["mesh"];
                if (id == "ground") continue;
                var s = l.Mesh(id)[0];
                var m = Layout.Plain(id, s);
                bool wires = id == "wires";
                if (!wires) Unwrapping.GenerateSecondaryUVSet(m);
                var o = Draw((string)j["name"], Keep(m, id), MaterialBuilder.Get(s.mat), p, wires ? StaticEditorFlags.OccludeeStatic : Still, wires ? 0f : 1f, !wires);
                Layout.Place(o.transform, Layout.F(j["xf"]), false);
            }
        }

        // --- houses, things, trees ------------------------------------------------------------------

        static void Things(Layout l, Transform world)
        {
            var groups = new Dictionary<string, Transform>();
            foreach (var j in l.Json["instances"])
            {
                string name = (string)j["name"], path = (string)j["path"], file = (string)j["file"];
                if (Cast.Contains(name)) continue;
                if (file.EndsWith("charpai.tscn")) file = "world/props/Charpai/Charpai.fbx";
                if (file.EndsWith("hand_pump.tscn")) file = "world/props/Hand_Pump/Hand_Pump.fbx";
                string g = path.Split('/')[0];
                if (!groups.TryGetValue(g, out var t)) groups[g] = t = Group(g, world);
                string asset = Art + file.Replace("world/props/", "Props/");
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(asset);
                if (!model) { Debug.LogError("WORLD no model " + asset); continue; }
                var o = (GameObject)PrefabUtility.InstantiatePrefab(model, t);
                o.name = name;
                Layout.Place(o.transform, Layout.F(j["xf"]), true);
                string kind = Path.GetFileNameWithoutExtension(file);
                bool house = g == "Houses", tree = g == "Trees", pump = kind == "Hand_Pump";
                foreach (var r in o.GetComponentsInChildren<MeshRenderer>())
                {
                    var flags = house ? Still : StaticEditorFlags.ContributeGI | StaticEditorFlags.OccludeeStatic;
                    if (pump && r.name.StartsWith("Pump_")) flags = 0;           // the lever moves
                    var mesh = r.GetComponent<MeshFilter>().sharedMesh;
                    if (mesh.lodCount <= 1 && !tree && flags != 0) flags |= StaticEditorFlags.BatchingStatic;
                    GameObjectUtility.SetStaticEditorFlags(r.gameObject, flags);
                    Light(r, house ? 1f : 0f);
                }
                if (Near.TryGetValue(kind, out float metres)) CullAt(o, metres);
            }
        }

        /// one distance level that ends at so many metres (seen with the walking camera, 56 degrees)
        public static void CullAt(GameObject o, float metres)
        {
            var g = o.GetComponent<LODGroup>();
            if (!g) g = o.AddComponent<LODGroup>();
            g.SetLODs(new[] { new LOD(0.01f, o.GetComponentsInChildren<Renderer>()) });
            g.RecalculateBounds();
            g.SetLODs(new[] { new LOD(HeightAt(g, metres), o.GetComponentsInChildren<Renderer>()) });
        }

        public static float HeightAt(LODGroup g, float metres)
        {
            Vector3 s = g.transform.lossyScale;
            float size = g.size * Mathf.Max(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z));
            return Mathf.Clamp(size / (2f * metres * Mathf.Tan(28f * Mathf.Deg2Rad)), 0.0005f, 0.99f);
        }

        // --- colliders ------------------------------------------------------------------------------

        /// the shape of the ground or a house for the physics; corners closer than a millimetre are one
        static Mesh SolidMesh(JToken j)
        {
            string name = (string)j["name"];
            Vector3[] v = Layout.V3(Layout.F(j["faces"]));
            var at = new Dictionary<Vector3, int>();
            var all = new List<Vector3>();
            var ix = new List<int>();
            for (int k = 0; k < v.Length; k += 3)
                for (int q = k; q < k + 3; q++)
                {
                    Vector3 r = new(Mathf.Round(v[q].x * 1000) / 1000, Mathf.Round(v[q].y * 1000) / 1000, Mathf.Round(v[q].z * 1000) / 1000);
                    if (!at.TryGetValue(r, out int w)) { at[r] = w = all.Count; all.Add(r); }
                    ix.Add(w);
                }
            var m = new Mesh();
            m.SetVertices(all);
            m.SetTriangles(ix, 0);
            m.RecalculateBounds();
            if (ix.Count == 0) throw new System.InvalidOperationException("no triangles to stand on: " + name);
            return Keep(m, "solid_" + name);
        }

        /// One probe for a whole tree lies inside its crown, where it is dark. Leaves are lit by the open sky, as in Godot.
        public static void Leaves()
        {
            var scene = EditorSceneManager.OpenScene(Scene);
            int n = 0;
            foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include))
                if (r.sharedMaterials.Any(m => m && m.shader.name == "Sapuwa/Foliage") && r.lightProbeUsage != LightProbeUsage.Off) { r.lightProbeUsage = LightProbeUsage.Off; n++; }
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"WORLD {n} times leaves under the open sky");
        }

        /// Repairs the shapes that exist already, without a new bake: picture sizes for streaming, and the wires.
        public static void Shapes()
        {
            var l = new Layout();
            Keep(Layout.Plain("wires", l.Mesh("wires")[0]), "wires");
            int n = 0;
            foreach (string g in AssetDatabase.FindAssets("t:Mesh", new[] { Gen.TrimEnd('/') }))
                foreach (var m in AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath(g)).OfType<Mesh>())
                {
                    if (m.uv.Length == 0) continue;
                    m.RecalculateUVDistributionMetrics();
                    EditorUtility.SetDirty(m);
                    n++;
                }
            AssetDatabase.SaveAssets();
            var w = AssetDatabase.LoadAssetAtPath<Mesh>(Gen + "wires.asset");
            Debug.Log($"WORLD {n} shapes know their picture size, wires {w.GetIndexCount(0) / 3} triangles");
        }

        const string BakedProbes = "Assets/_Game/Editor/World/probes_baked.bytes";

        /// Light for all that moves. The bake gives them the warm light thrown back by the ground; in the Godot version their
        /// shaded side was lit by the blue sky, which shows the folds of the white shirt. This keeps how bright each place is
        /// and turns the colour towards the sky. The numbers of the bake are kept, so it can be run any number of times.
        public static void SkyProbes() => TurnProbes(0.6f);

        /// Sky 0 gives back exactly what was baked; grass and far trees want that, they stand on the ground
        public static void TurnProbes(float Sky)
        {
            var scene = EditorSceneManager.OpenScene(Scene);
            var probes = LightmapSettings.lightProbes;
            var sh = probes.bakedProbes;
            if (!File.Exists(BakedProbes) || new FileInfo(BakedProbes).Length != sh.Length * 27L * 4)
            {
                using var w = new BinaryWriter(File.Create(BakedProbes));
                foreach (var p in sh) for (int c = 0; c < 3; c++) for (int k = 0; k < 9; k++) w.Write(p[c, k]);
            }
            float Bright(SphericalHarmonicsL2 p) => 0.2126f * p[0, 0] + 0.7152f * p[1, 0] + 0.0722f * p[2, 0];
            var sky = RenderSettings.ambientProbe;
            float of = Bright(sky);
            if (of <= 0f) { Debug.LogError("WORLD the sky gives no light"); return; }
            Vector3 was = default, now = default;
            using (var r = new BinaryReader(File.OpenRead(BakedProbes)))
                for (int i = 0; i < sh.Length; i++)
                {
                    var p = new SphericalHarmonicsL2();
                    for (int c = 0; c < 3; c++) for (int k = 0; k < 9; k++) p[c, k] = r.ReadSingle();
                    was += new Vector3(p[0, 0], p[1, 0], p[2, 0]);
                    sh[i] = p * (1f - Sky) + sky * (Sky * Bright(p) / of);
                    now += new Vector3(sh[i][0, 0], sh[i][1, 0], sh[i][2, 0]);
                }
            probes.bakedProbes = sh;
            EditorUtility.SetDirty(probes);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log($"WORLD {sh.Length} probes, sky {Sky}: mean {was / sh.Length:F3} -> {now / sh.Length:F3}");
        }

        /// only the shapes for the physics, light and scene stay as they are
        public static void Collisions()
        {
            foreach (var j in new Layout().Json["solids"].Where(j => j["faces"] != null))
            {
                var m = SolidMesh(j);
                Debug.Log($"WORLD {m.name}: {m.triangles.Length / 3} triangles, {m.bounds.size}");
            }
            AssetDatabase.SaveAssets();
        }

        static void Solids(Layout l, Transform p)
        {
            foreach (var j in l.Json["solids"])
            {
                string name = (string)j["name"];
                if ((string)j["path"] == "Bull/Solid") continue;
                var o = new GameObject(name.StartsWith("@") ? "Edge" : name);
                o.transform.SetParent(p, false);
                Layout.Place(o.transform, Layout.F(j["xf"]), false);
                o.layer = ((int)j["layer"] & 2) != 0 ? Layers.SolidAndCamera : Layers.Solid;
                if (j["box"] != null) { float[] b = Layout.F(j["box"]); o.AddComponent<BoxCollider>().size = new Vector3(b[0], b[1], b[2]); }
                else if (j["cylinder"] != null)
                {
                    float[] c = Layout.F(j["cylinder"]);
                    var k = o.AddComponent<CapsuleCollider>();
                    k.radius = c[0]; k.height = c[1] + c[0] * 2f;                  // round ends lie under and over the straight part
                }
                else if (j["plane"] != null)
                {
                    float[] n = Layout.F(j["plane"]);
                    var b = o.AddComponent<BoxCollider>();
                    b.size = Mathf.Abs(n[0]) > 0.5f ? new Vector3(2, 30, 200) : new Vector3(200, 30, 2);
                    b.center = new Vector3(-n[0], 0, n[2]);
                }
                else
                {
                    o.AddComponent<MeshCollider>().sharedMesh = SolidMesh(j);
                }
                GameObjectUtility.SetStaticEditorFlags(o, 0);
            }
        }

        // --- light ----------------------------------------------------------------------------------

        static void Light(Transform world)
        {
            var s = new GameObject("Sun").AddComponent<Light>();
            s.transform.SetParent(world, false);
            s.type = LightType.Directional;
            // Godot: 24 degrees down, turned -58 degrees. The sun shines along its forward axis in both
            s.transform.rotation = Quaternion.Euler(24f, 58f, 0f);
            s.color = new Color(1f, 0.78f, 0.53f);
            s.intensity = 2.6f;
            s.lightmapBakeType = LightmapBakeType.Mixed;
            s.shadows = LightShadows.Soft;
            s.shadowStrength = 1f;
            s.bounceIntensity = 1f;
            RenderSettings.sun = s;
            var sky = MaterialBuilder.Get("sky_evening");
            sky.SetFloat("_Exposure", 0.72f);
            sky.SetFloat("_Rotation", SkyRotation);
            sky.SetColor("_Tint", new Color(0.5f, 0.5f, 0.5f, 0.5f));
            EditorUtility.SetDirty(sky);
            RenderSettings.skybox = sky;
            RenderSettings.ambientMode = AmbientMode.Skybox;
            RenderSettings.ambientIntensity = 0.76f;                        // Godot: ambient 0.55 against the sky's 0.72
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
            RenderSettings.defaultReflectionResolution = 128;
            RenderSettings.reflectionIntensity = 0.76f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogDensity = 0.0016f;
            RenderSettings.fogColor = new Color(0.86f, 0.76f, 0.64f);

            string path = "Assets/_Game/Settings/Evening_Look.asset";
            var look = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            bool first = !look;
            if (!look) { look = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(look, path); }
            T Part<T>() where T : VolumeComponent
            {
                if (look.TryGet<T>(out var c)) return c;
                c = look.Add<T>(true);
                AssetDatabase.AddObjectToAsset(c, look);
                return c;
            }
            Part<Tonemapping>().mode.Override(TonemappingMode.AgX);
            if (first)                                                      // afterwards Snap.Match tunes them against the reference picture
            {
                var a = Part<ColorAdjustments>();
                a.postExposure.Override(Mathf.Log(0.86f, 2f));
                a.contrast.Override(16f);
                a.saturation.Override(18f);
            }
            EditorUtility.SetDirty(look);
            var vol = new GameObject("Evening look").AddComponent<Volume>();
            vol.transform.SetParent(world, false);
            vol.isGlobal = true;
            vol.sharedProfile = look;
        }

        /// measured with Snap.Sky: turns the sky picture so that its bright side sits where the sun is
        public const float SkyRotation = 157.7f;

        /// points where moving things read the baked light: a grid over the walkable ground, three heights, none inside things
        static void Probes(Transform p)
        {
            var g = p.gameObject.AddComponent<LightProbeGroup>();
            var at = new List<Vector3>();
            for (float x = -25; x <= 25; x += 2.5f)
                for (float z = -15; z <= 50; z += 2.5f)
                {
                    float y = Physics.Raycast(new Vector3(x, 1.2f, z), Vector3.down, out var hit, 4f, Layers.CameraMask) ? hit.point.y : 0f;
                    foreach (float up in new[] { 0.25f, 1.4f, 4.5f })
                    {
                        Vector3 v = new(x, y + up, z);
                        if (!Physics.CheckSphere(v, 0.2f, Layers.SolidMask)) at.Add(v);
                    }
                }
            foreach (float x in new[] { -80f, 0f, 78f }) foreach (float z in new[] { -80f, 17f, 105f }) foreach (float y in new[] { 1f, 12f }) at.Add(new Vector3(x, y, z));
            g.probePositions = at.ToArray();
            Debug.Log($"WORLD {at.Count} light probes");
        }

        // --- baking ---------------------------------------------------------------------------------

        [MenuItem("Sapuwa/4 Bake the light")]
        public static void BakeLight()
        {
            var scene = EditorSceneManager.OpenScene(Scene);
            string path = "Assets/_Game/Settings/Village_Lighting.lighting";
            var s = AssetDatabase.LoadAssetAtPath<LightingSettings>(path);
            if (!s) { s = new LightingSettings(); AssetDatabase.CreateAsset(s, path); }
            s.bakedGI = true;
            s.realtimeGI = false;
            s.lightmapper = LightingSettings.Lightmapper.ProgressiveCPU;
            s.mixedBakeMode = MixedLightingMode.Shadowmask;
            s.directionalityMode = LightmapsMode.NonDirectional;
            s.lightmapResolution = 12f;
            s.lightmapPadding = 3;
            s.lightmapMaxSize = 1024;
            s.lightmapCompression = LightmapCompression.HighQuality;
            s.maxBounces = 3;
            s.directSampleCount = 32;
            s.indirectSampleCount = 256;
            s.environmentSampleCount = 128;
            s.environmentImportanceSampling = true;
            s.ao = false;
            s.filteringMode = LightingSettings.FilterMode.Advanced;
            s.denoiserTypeDirect = s.denoiserTypeIndirect = s.denoiserTypeAO = LightingSettings.DenoiserType.OpenImage;
            EditorUtility.SetDirty(s);
            Lightmapping.lightingSettings = s;
            var t = System.Diagnostics.Stopwatch.StartNew();
            if (File.Exists(BakedProbes)) File.Delete(BakedProbes);         // SkyProbes keeps the new numbers; run it after Plants
            bool ok = Lightmapping.Bake();
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log($"WORLD light baked {ok} in {t.Elapsed.TotalSeconds:0} s, {LightmapSettings.lightmaps.Length} maps " +
                      string.Join(", ", LightmapSettings.lightmaps.Select(x => x.lightmapColor ? x.lightmapColor.width + "x" + x.lightmapColor.height : "-")) + $", probes {(LightmapSettings.lightProbes ? LightmapSettings.lightProbes.count : 0)}");
        }

        [MenuItem("Sapuwa/6 Bake what hides what")]
        public static void Occlusion()
        {
            var scene = EditorSceneManager.OpenScene(Scene);
            StaticOcclusionCulling.smallestOccluder = 2.5f;
            StaticOcclusionCulling.smallestHole = 0.25f;
            StaticOcclusionCulling.backfaceThreshold = 100f;
            bool ok = StaticOcclusionCulling.Compute();
            EditorSceneManager.SaveScene(scene);
            var file = new FileInfo("Assets/_Game/Scenes/Village/OcclusionCullingData.asset");
            Debug.Log($"WORLD occlusion {ok}, {(file.Exists ? file.Length / 1024 : 0)} KB");
        }
    }
}
