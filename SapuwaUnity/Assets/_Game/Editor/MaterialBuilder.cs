using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

namespace Sapuwa.EditorTools
{
    /// <summary>
    /// Makes one material per name from the materials.json beside each model, and hands them to the models.
    /// The same name in two folders is the same material, so the renderer can draw them together.
    /// </summary>
    public static class MaterialBuilder
    {
        const string Art = "Assets/_Game/Art/", Out = "Assets/_Game/Materials/";
        static readonly Dictionary<string, string> Rename = new() { { "DefaultMaterial", "water_tank" }, { "Metal", "pump_metal" }, { "Screws", "pump_screws" } };
        static readonly Dictionary<string, (float sway, float from, float full)> Sway = new()
        {
            { "grass_short", (0.035f, 0f, 0.5f) }, { "grass_tall", (0.06f, 0f, 0.9f) }, { "tree_leaves", (0.10f, 1.5f, 7f) }, { "babul_leaves", (0.09f, 1.5f, 6f) },
            { "palm", (0.14f, 2f, 8f) }, { "banana_leaf", (0.07f, 0.6f, 3f) }, { "bamboo_leaves", (0.13f, 0.8f, 6f) }, { "hay", (0f, 0f, 1f) }, { "bicycle_spokes", (0f, 0f, 1f) },
        };

        /// how much dust lies on it, how much mud sticks near the ground; everything else gets 0.5 of both
        static readonly Dictionary<string, (float, float)> Dirt = new()
        {
            { "rickshaw", (0.55f, 0.85f) }, { "auto_rubber", (0.7f, 0.9f) }, { "auto_steel", (0.5f, 0.7f) }, { "bicycle", (0.55f, 0.7f) }, { "thela", (0.5f, 0.8f) },
            { "wires", (0.8f, 0f) }, { "electric_pole", (0.5f, 0.8f) }, { "Bull", (0.2f, 0.25f) },
            { "wear", (0f, 0f) }, { "bulb", (0f, 0f) }, { "chalk", (0f, 0f) }, { "dice", (0f, 0f) }, { "goti_blue", (0f, 0f) }, { "goti_green", (0f, 0f) },
            { "ludo_board", (0.15f, 0f) }, { "ludo_card", (0.1f, 0f) }, { "bazaar_fresh", (0.1f, 0f) }, { "shop_goods", (0.15f, 0f) }, { "mela_shine", (0.1f, 0.2f) },
            { "flag_cloth", (0.2f, 0f) }, { "sign_panchayat", (0.3f, 0f) }, { "paan_shop", (0.35f, 0.6f) }, { "dark", (0.1f, 0f) },
        };

        public static Material Get(string name) => AssetDatabase.LoadAssetAtPath<Material>(Out + (Rename.TryGetValue(name, out var r) ? r : name) + ".mat");

        [MenuItem("Sapuwa/2 Materials")]
        public static void Run()
        {
            Directory.CreateDirectory(Out);
            var made = new HashSet<string>();
            foreach (string f in Directory.GetFiles(Art, "materials.json", SearchOption.AllDirectories).OrderBy(x => x.Contains("/Houses/") ? 0 : 1).ThenBy(x => x))
            {
                string dir = Path.GetDirectoryName(f)!.Replace('\\', '/') + "/";
                foreach (var p in ((JObject)JObject.Parse(File.ReadAllText(f))["materials"]).Properties())
                    if (made.Add(p.Name)) Make(p.Name, dir, (JObject)p.Value);
            }
            Extra();
            AssetDatabase.SaveAssets();
            Remap();
            Debug.Log($"MATERIALS {made.Count} made");
        }

        static Material Asset(string name, string shader)
        {
            string path = Out + (Rename.TryGetValue(name, out var r) ? r : name) + ".mat";
            var s = Shader.Find(shader);
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m) { m = new Material(s); AssetDatabase.CreateAsset(m, path); }
            m.shader = s;
            m.enableInstancing = false;
            EditorUtility.SetDirty(m);
            return m;
        }

        static Texture2D Tex(string path)
        {
            var t = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (!t) Debug.LogError("MATERIALS no picture " + path);
            return t;
        }

        static void Key(Material m, string k, bool on) { if (on) m.EnableKeyword(k); else m.DisableKeyword(k); }

        static void Make(string name, string dir, JObject j)
        {
            string surface = (string)j["surface"] ?? "opaque";
            Texture2D baseMap = j["baseMap"] != null ? Tex(dir + (string)j["baseMap"]) : null;
            if (name.StartsWith("grass"))
            {
                var g = Asset(name, "Sapuwa/Grass");
                g.SetTexture("_BaseMap", baseMap);
                g.SetFloat("_Sway", Sway[name].sway); g.SetFloat("_SwayFull", Sway[name].full);
                return;
            }
            if (surface == "cutout")
            {
                var f = Asset(name, "Sapuwa/Foliage");
                f.SetTexture("_BaseMap", baseMap);
                var s = Sway.TryGetValue(name, out var v) ? v : (0f, 0f, 1f);
                f.SetFloat("_Sway", s.Item1); f.SetFloat("_SwayFrom", s.Item2); f.SetFloat("_SwayFull", s.Item3);
                return;
            }
            bool skin = dir.Contains("/Characters/") && (name.EndsWith("_Head") || name.EndsWith("_Body"));
            bool clear = surface == "transparent";
            var m = Asset(name, skin ? "Sapuwa/Skin" : "Sapuwa/Worn");
            if (skin)
            {
                m.SetColor("_SpecColor", name.StartsWith("Sapuwa") ? new Color(0.85f, 0.95f, 0.30f) : new Color(1f, 0.74f, 0.52f));   // a young leaf; warm, but never pink
                m.SetFloat("_ClearCoatMask", (name.EndsWith("_Head") ? 0.6f : 0.25f) * (name.StartsWith("Sapuwa") ? 1f : 0.6f));             // the body is mostly cloth
            }
            else
            {
                var (dust, mud) = Dirt.TryGetValue(name, out var d) ? d : clear || dir.Contains("/Characters/") ? (0f, 0f) : (0.5f, 0.5f);
                m.SetColor("_SpecColor", new Color(0.52f, 0.37f, 0.24f));
                m.SetFloat("_ClearCoatMask", dust); m.SetFloat("_ClearCoatSmoothness", mud);
            }
            float metal = (float?)j["metallic"] ?? 0f, smooth = (float?)j["smoothness"] ?? 0.2f;
            m.SetTexture("_BaseMap", baseMap);
            var c = Color.white;
            if (j["baseColor"] is JArray a) c = new Color((float)a[0], (float)a[1], (float)a[2]).gamma;
            c.a = (float?)j["alpha"] ?? 1f;
            m.SetColor("_BaseColor", c);
            var normal = j["normalMap"] != null ? Tex(dir + (string)j["normalMap"]) : null;
            m.SetTexture("_BumpMap", normal);
            Key(m, "_NORMALMAP", normal);
            var mask = j["ormMap"] != null ? Tex(dir + ((string)j["ormMap"]).Replace("_ORM", "_Mask")) : null;
            m.SetTexture("_MetallicGlossMap", mask);
            Key(m, "_METALLICSPECGLOSSMAP", mask);
            // the characters' pictures already hold their contact shading
            var occlusion = dir.Contains("/Characters/") ? null : mask;
            m.SetTexture("_OcclusionMap", occlusion);
            Key(m, "_OCCLUSIONMAP", occlusion);
            m.SetFloat("_Metallic", metal);
            m.SetFloat("_Smoothness", mask ? 1f : smooth);
            // dry earth, plaster and wood: no highlight and no sky mirror, which saves a texture read per pixel
            bool dry = !mask && metal < 0.1f && smooth <= 0.25f;
            m.SetFloat("_SpecularHighlights", dry ? 0 : 1);
            m.SetFloat("_EnvironmentReflections", dry ? 0 : 1);
            Key(m, "_SPECULARHIGHLIGHTS_OFF", dry);
            Key(m, "_ENVIRONMENTREFLECTIONS_OFF", dry);
            bool two = (bool?)j["twoSided"] ?? false;
            m.SetFloat("_Cull", two ? 0 : 2);
            m.doubleSidedGI = two;
            if (j["emission"] is JArray e)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", new Color((float)e[0], (float)e[1], (float)e[2]).linear * ((float?)j["emissionStrength"] ?? 1f));
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
            m.SetFloat("_Surface", clear ? 1 : 0);
            m.SetFloat("_ZWrite", clear ? 0 : 1);
            m.SetFloat("_SrcBlend", clear ? 5 : 1); m.SetFloat("_DstBlend", clear ? 10 : 0);
            m.SetFloat("_SrcBlendAlpha", 1); m.SetFloat("_DstBlendAlpha", clear ? 10 : 0);
            Key(m, "_SURFACE_TYPE_TRANSPARENT", clear);
            m.SetOverrideTag("RenderType", clear ? "Transparent" : "Opaque");
            m.renderQueue = clear ? 3000 : 2000;
        }

        /// materials that have no model file of their own
        static void Extra()
        {
            const string g = Art + "Ground/";
            var ground = Asset("ground", "Sapuwa/Ground");
            ground.SetTexture("_LaneTex", Tex(g + "dirt_floor_diff.jpg"));
            ground.SetTexture("_LaneNor", Tex(g + "dirt_floor_nor.jpg"));
            ground.SetTexture("_EdgeTex", Tex(g + "brown_mud_leaves_01_diff.jpg"));
            ground.SetTexture("_GrassTex", Tex(g + "forrest_ground_01_diff.jpg"));
            ground.SetTexture("_GrassNor", Tex(g + "forrest_ground_01_nor.jpg"));
            ground.SetColor("_LaneTint", new Color(0.66f, 0.67f, 0.65f));
            ground.SetColor("_EdgeTint", new Color(1.0f, 0.98f, 0.80f));
            ground.SetColor("_GrassTint", new Color(0.70f, 0.74f, 0.46f));
            Make("mud_wall", g, JObject.Parse("{\"baseMap\":\"clay_plaster_diff.jpg\",\"normalMap\":\"clay_plaster_nor.jpg\",\"smoothness\":0.05}"));
            Get("mud_wall").SetColor("_BaseColor", new Color(0.74f, 0.74f, 0.74f));
            Make("wires", g, JObject.Parse("{\"smoothness\":0,\"twoSided\":true}"));
            Get("wires").SetColor("_BaseColor", new Color(0.05f, 0.05f, 0.05f));
            Make("clay_shard", g, JObject.Parse("{\"smoothness\":0.1,\"twoSided\":true}"));
            Get("clay_shard").SetColor("_BaseColor", new Color(0.46f, 0.22f, 0.12f));
            Make("chalk", g, JObject.Parse("{\"smoothness\":0}"));
            Get("chalk").SetColor("_BaseColor", new Color(0.86f, 0.85f, 0.80f));
            Make("flag_cloth", g, JObject.Parse("{\"smoothness\":0.1,\"twoSided\":true}"));
            Get("flag_cloth").SetColor("_BaseColor", new Color(0.80f, 0.13f, 0.10f));
            Make("flag_stick", g, JObject.Parse("{\"smoothness\":0.2}"));
            Get("flag_stick").SetColor("_BaseColor", new Color(0.62f, 0.52f, 0.27f));
            Make("stone", g, JObject.Parse("{\"smoothness\":0.15}"));
            Get("stone").SetColor("_BaseColor", new Color(0.42f, 0.40f, 0.37f));
            Asset("water_stream", "Sapuwa/Water").SetFloat("_Still", 0);
            Asset("water_still", "Sapuwa/Water").SetFloat("_Still", 1);
            var sky = Asset("sky_evening", "Skybox/Cubemap");
            sky.SetTexture("_Tex", AssetDatabase.LoadAssetAtPath<Cubemap>(Art + "Sky/evening.hdr"));
        }

        /// gives every model file the shared materials, by the names stored in it
        static void Remap()
        {
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { "Assets/_Game/Art" }))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    var imp = (ModelImporter)AssetImporter.GetAtPath(path);
                    var map = imp.GetExternalObjectMap();
                    bool changed = false;
                    foreach (var o in AssetDatabase.LoadAllAssetsAtPath(path).OfType<Material>())
                    {
                        string k = o.name;
                        if (k.Length > 4 && k[^4] == '.' && int.TryParse(k[^3..], out _)) k = k[..^4];
                        var m = Get(k);
                        if (!m) { Debug.LogWarning($"MATERIALS no material {k} for {path}"); continue; }
                        var id = new AssetImporter.SourceAssetIdentifier(typeof(Material), o.name);
                        if (map.TryGetValue(id, out var now) && now == m) continue;
                        imp.AddRemap(id, m);
                        changed = true;
                    }
                    if (changed) imp.SaveAndReimport();
                }
            }
            finally { AssetDatabase.StopAssetEditing(); }
            AssetDatabase.Refresh();
        }
    }

    public static class Pipeline
    {
        /// the whole village from nothing: takes some minutes
        public static void World()
        {
            WorldBuilder.Build();
            WorldBuilder.BakeLight();
            PlantBuilder.Run();
            WorldBuilder.Occlusion();
        }

        public static void WorldAndSnap() { World(); CastBuilder.Run(); Snap.Run(); }

        /// first run after a fresh checkout
        public static void Prepare()
        {
            ProjectSetup.Run();
            MaterialBuilder.Run();
        }
    }
}
