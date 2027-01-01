using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Sapuwa.EditorTools
{
    /// <summary>Glow, puddles that show the sky, and what floats about. The steps are in Scripts/World/Looks.cs.</summary>
    public static partial class CastBuilder
    {
        const string Looked = "Assets/_Game/Settings/";

        static VolumeProfile Profile(string name)
        {
            string path = Looked + name + ".asset";
            var p = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (!p) { p = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(p, path); }
            return p;
        }

        static T Part<T>(VolumeProfile p) where T : VolumeComponent
        {
            if (!p.TryGet<T>(out var c)) { c = p.Add<T>(false); AssetDatabase.AddObjectToAsset(c, p); }
            EditorUtility.SetDirty(c); EditorUtility.SetDirty(p);
            return c;
        }

        static Volume Layer(string name, Transform p, VolumeProfile look)
        {
            var v = Child(name, p).gameObject.AddComponent<Volume>();
            v.isGlobal = true; v.priority = 1; v.sharedProfile = look;
            return v;
        }

        static Gradient Fade(float most, float inAt, float outAt)
        {
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(most, inAt), new GradientAlphaKey(most, outAt), new GradientAlphaKey(0, 1) });
            return g;
        }

        static void Loop(ParticleSystem s, float rate, Gradient fade)
        {
            var a = s.main; a.loop = true; a.playOnAwake = true;
            var e = s.emission; e.rateOverTime = rate;
            var c = s.colorOverLifetime; c.enabled = true; c.color = fade;
        }

        /// a small leaf, drawn here
        static Texture2D Leaf()
        {
            const string path = Gen + "leaf.png";
            if (!System.IO.File.Exists(path))
            {
                var t = new Texture2D(32, 32, TextureFormat.RGBA32, false);
                for (int y = 0; y < 32; y++)
                    for (int x = 0; x < 32; x++)
                    {
                        float u = (x - 15.5f) / 15.5f, v = (y - 15.5f) / 15.5f, half = 0.55f * Mathf.Cos(v * Mathf.PI * 0.5f) * (1f - 0.25f * v);
                        float vein = Mathf.Abs(u) < 0.07f ? 0.75f : 1f;
                        t.SetPixel(x, y, new Color(vein, vein, vein, Mathf.Clamp01((half - Mathf.Abs(u)) * 9f)));
                    }
                System.IO.File.WriteAllBytes(path, t.EncodeToPNG());
                AssetDatabase.ImportAsset(path);
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static void MakeLooks(Transform world, HandPump pump)
        {
            var root = Child("Looks", _cast);
            var k = root.gameObject.AddComponent<Looks>();

            k.grit = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Game/Art/Ground/dirt_floor_diff.jpg");

            // --- what shines, glows ---
            var glow = Profile("Glow_Look");
            var b = Part<Bloom>(glow);
            b.threshold.Override(1.15f); b.intensity.Override(0.32f); b.scatter.Override(0.62f); b.clamp.Override(12f);
            b.tint.Override(new Color(1f, 0.93f, 0.84f)); b.highQualityFiltering.Override(false);
            b.downscale.Override(BloomDownscaleMode.Quarter); b.maxIterations.Override(4);
            k.glow = Layer("Glow", root, glow);

            // --- water beside the pump, where everybody spills ---
            var water = Child("Puddles", root);
            var flat = new Mesh { name = "puddle" };
            flat.vertices = new Vector3[] { new(-0.5f, 0, -0.5f), new(-0.5f, 0, 0.5f), new(0.5f, 0, 0.5f), new(0.5f, 0, -0.5f) };
            flat.uv = new Vector2[] { new(0, 0), new(0, 1), new(1, 1), new(1, 0) };
            flat.normals = Enumerable.Repeat(Vector3.up, 4).ToArray();
            flat.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            flat = WorldBuilder.Keep(flat, "puddle");
            var spots = new (Vector3 at, float turn, Vector2 size, float seed)[]
            {
                (pump.transform.TransformPoint(new Vector3(-0.35f, 0, -1.15f)), 20f, new Vector2(2.5f, 1.9f), 3.7f),
                (pump.transform.TransformPoint(new Vector3(1.55f, 0, -0.35f)), 75f, new Vector2(1.5f, 1.1f), 9.2f),
            };
            Physics.SyncTransforms();
            var heights = spots.SelectMany(s => new[] { Vector3.zero, Vector3.left, Vector3.right, Vector3.forward, Vector3.back }.Select(v => OnGround(s.at + v * 0.6f).y)).ToArray();
            float level = heights.Max() + 0.012f;                     // flat, as water is
            Debug.Log($"CAST ground under the puddles from {heights.Min():F3} to {heights.Max():F3}");
            for (int i = 0; i < spots.Length; i++)
            {
                var s = spots[i];
                var t = Draw("Puddle " + (i + 1), water, flat, Puddle(i + 1, s.seed));
                t.SetPositionAndRotation(new Vector3(s.at.x, level, s.at.z), M.Yaw(s.turn));
                t.localScale = new Vector3(s.size.x, 1f, s.size.y);
            }
            // --- what floats about ---
            var motes = Particles("Motes", root, Vector3.zero, Glow("mote", new Color(1.5f, 1.15f, 0.7f, 0.55f), true, Puff()), 36, 7f, 0.008f, 0.022f, 0f, 0.05f, 0f);
            Loop(motes, 5f, Fade(1f, 0.3f, 0.7f));
            var ms = motes.shape; ms.shapeType = ParticleSystemShapeType.Box; ms.scale = new Vector3(9f, 3f, 9f);
            var mn = motes.noise; mn.enabled = true; mn.strength = 0.12f; mn.frequency = 0.4f; mn.quality = ParticleSystemNoiseQuality.Low;
            k.motes = motes;

            var leaves = Particles("Leaves", root, Vector3.zero, Glow("falling_leaf", new Color(0.52f, 0.42f, 0.13f, 1f), true, Leaf()), 9, 8f, 0.05f, 0.09f, 0f, 0.1f, 0.012f);
            Loop(leaves, 1.1f, Fade(1f, 0.05f, 0.9f));
            var ls = leaves.shape; ls.shapeType = ParticleSystemShapeType.Box; ls.scale = new Vector3(18f, 0.5f, 18f);
            var ln = leaves.noise; ln.enabled = true; ln.strength = 0.5f; ln.frequency = 0.35f; ln.quality = ParticleSystemNoiseQuality.Low;
            var lm = leaves.main; lm.startRotation3D = true; lm.startRotationX = lm.startRotationY = lm.startRotationZ = new ParticleSystem.MinMaxCurve(-Mathf.PI, Mathf.PI);
            var lr = leaves.rotationOverLifetime; lr.enabled = true; lr.separateAxes = true; lr.x = lr.y = lr.z = new ParticleSystem.MinMaxCurve(-1.6f, 1.6f);
            leaves.GetComponent<ParticleSystemRenderer>().alignment = ParticleSystemRenderSpace.Local;
            k.leaves = leaves;

            var steps = Particles("Dust of the feet", root, Vector3.zero, Glow("dust", new Color(0.50f, 0.33f, 0.20f, 0.30f), true, Puff()), 16, 0.7f, 0.16f, 0.42f, 0.15f, 0.5f, -0.02f);
            Loop(steps, 13f, Fade(0.8f, 0.15f, 0.4f));
            var se = steps.emission; se.enabled = false;
            var ss = steps.shape; ss.shapeType = ParticleSystemShapeType.Circle; ss.radius = 0.12f; ss.rotation = new Vector3(-90, 0, 0);
            k.steps = steps;

            foreach (var t in world.GetComponentsInChildren<Transform>().Where(t => t.name.ToLowerInvariant().Contains("boiler") && t.GetComponentInChildren<Renderer>() && !t.parent.name.ToLowerInvariant().Contains("boiler")))
            {
                var box = t.GetComponentInChildren<Renderer>().bounds;
                var steam = Particles("Steam", root, new Vector3(box.center.x, box.max.y - 0.03f, box.center.z), Glow("steam", new Color(0.92f, 0.86f, 0.78f, 0.16f), true, Puff()), 12, 1.9f, 0.10f, 0.22f, 0.16f, 0.3f, -0.012f);
                Loop(steam, 5f, Fade(1f, 0.25f, 0.45f));
                var sh = steam.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 7f; sh.radius = 0.03f; sh.rotation = new Vector3(-90, 0, 0);
                var big = steam.sizeOverLifetime; big.enabled = true; big.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 0.5f, 1, 2f));
                Debug.Log("CAST steam over " + t.name);
            }

            k.cutOut = new[] { "Sapuwa/Foliage", "Sapuwa/Grass" }.SelectMany(n => AssetDatabase.FindAssets("t:Material", new[] { "Assets/_Game/Materials" })
                .Select(g => AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(g))).Where(m => m.shader.name == n)).ToArray();
            Debug.Log($"CAST looks: {spots.Length} puddles, {k.cutOut.Length} cut-out materials");
        }

        static Material Puddle(int i, float seed)
        {
            var m = new Material(Shader.Find("Sapuwa/Puddle")) { name = "puddle_" + i };
            m.SetFloat("_Seed", seed);
            return Save(m, $"Assets/_Game/Materials/puddle_{i}.mat");
        }
    }
}
