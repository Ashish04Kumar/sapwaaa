using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Sapuwa.EditorTools
{
    /// <summary>Pictures of the village from the command line: -executeMethod Sapuwa.EditorTools.Snap.Run -snapDir folder</summary>
    public static class Snap
    {
        static string Arg(string n, string or)
        {
            var a = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(a, n);
            return i >= 0 && i + 1 < a.Length ? a[i + 1] : or;
        }

        // name, eye, looks at, field of view (Unity space)
        static readonly (string, Vector3, Vector3, float)[] Views =
        {
            ("main", new(0.62f, 1.38f, -5.5f), new(0.5f, 1.28f, 0f), 42f),
            ("lane", new(1.5f, 1.8f, 9f), new(2.0f, 1.4f, 20f), 56f),
            ("back", new(3f, 2f, 28f), new(-2f, 1.2f, 10f), 56f),
            ("edge", new(-14f, 2f, -8f), new(-30f, 2.5f, -12f), 56f),
            ("shop", new(-2.40f, 1.50f, 10.30f), new(-3.75f, 1.22f, 11.9f), 56f),
            ("shopfar", new(-0.6f, 1.6f, 8.0f), new(-3.75f, 1.2f, 11.9f), 56f),
            ("pump", new(-3.2f, 1.6f, 5.4f), new(-1.75f, 0.7f, 7.7f), 50f),
            ("ludo", new(4.6f, 1.6f, 15.8f), new(7.06f, 0.5f, 17.07f), 50f),
            ("face", new(0.35f, 1.62f, -2.3f), new(0.2f, 1.4f, -4f), 45f),
            ("top", new(0f, 38f, -26f), new(0f, 0f, 14f), 56f),
        };

        public static void Run()
        {
            EditorSceneManager.OpenScene(WorldBuilder.Scene);
            Take(Arg("-snapDir", "Snaps"));
        }

        public static void Take(string dir)
        {
            Directory.CreateDirectory(dir);
            foreach (var b in Object.FindObjectsByType<Body>(FindObjectsInactive.Exclude))          // standing as in the game, only for the picture
                foreach (var c in b.animator.runtimeAnimatorController.animationClips) if (c.name == "idle") c.SampleAnimation(b.animator.gameObject, 0.5f);
            foreach (var (n, eye, at, fov) in Views) Shot(Path.Combine(dir, n + ".png"), eye, at, fov);
        }

        public static void Shot(string file, Vector3 eye, Vector3 at, float fov, int w = 1920, int h = 1080)
        {
            ShaderUtil.allowAsyncCompilation = false;             // else things whose shader is not ready yet are missing
            var o = new GameObject("snap camera");
            var cam = o.AddComponent<Camera>();
            cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(at - eye));
            cam.fieldOfView = fov; cam.nearClipPlane = 0.1f; cam.farClipPlane = 260f;
            cam.allowHDR = true;
            var d = o.AddComponent<UniversalAdditionalCameraData>();
            d.renderPostProcessing = true;
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            cam.targetTexture = rt;
            foreach (var f in Object.FindObjectsByType<FarTrees>(FindObjectsInactive.Exclude))
                for (int i = 0; i < f.real.Length; i++) f.real[i].enabled = M.FlatDistance(eye, f.feet[i]) < f.near;
            cam.Render();
            cam.Render();
            RenderTexture.active = rt;
            var t = new Texture2D(w, h, TextureFormat.RGB24, false);
            t.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            RenderTexture.active = null;
            File.WriteAllBytes(file, t.EncodeToPNG());
            Object.DestroyImmediate(t);
            Object.DestroyImmediate(o);
            Debug.Log("SNAP " + file);
        }

        /// Gives the village the colours of the reference picture from Godot (-ref file). Godot turns up contrast and colour
        /// after its film look, URP before it, which washes out what is bright. So that last step is a table of colours here.
        /// Averages of small fields are compared, not single points: a leaf that lies elsewhere would count as "too colourful".
        public static void Match()
        {
            ShaderUtil.allowAsyncCompilation = false;
            EditorSceneManager.OpenScene(WorldBuilder.Scene);
            foreach (var o in EditorSceneManager.GetActiveScene().GetRootGameObjects()) if (o.name == "Cast") o.SetActive(false);        // the scene is not saved
            var want = new Texture2D(2, 2);
            want.LoadImage(File.ReadAllBytes(Arg("-ref", "")));
            var skip = new[] { new RectInt(100, 95, 72, 155), new RectInt(330, 100, 85, 105), new RectInt(248, 122, 32, 28), new RectInt(130, 100, 65, 70), new RectInt(412, 170, 40, 45) };      // from the top left: who and what stands elsewhere
            const int N = 10, W = 480 / N, H = 270 / N;
            var use = Enumerable.Range(0, W * H).Where(i => !skip.Any(r => r.Overlaps(new RectInt(i % W * N, (H - 1 - i / W) * N, N, N)))).ToArray();
            Vector3[] Fields(Color[] c) => use.Select(i =>
            {
                Vector3 s = default;
                for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) { Color p = c[(i / W * N + y) * 480 + i % W * N + x]; s += new Vector3(p.r, p.g, p.b); }
                return s / (N * N);
            }).ToArray();
            var goal = Fields(want.GetPixels());

            var look = AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.VolumeProfile>("Assets/_Game/Settings/Evening_Look.asset");
            if (look.TryGet<ColorLookup>(out var table)) table.active = false;
            else { table = look.Add<ColorLookup>(true); AssetDatabase.AddObjectToAsset(table, look); table.active = false; }
            look.TryGet<ColorAdjustments>(out var a); look.TryGet<WhiteBalance>(out var w);
            a.contrast.Override(0f); a.saturation.Override(0f); w.temperature.Override(0f); w.tint.Override(0f);
            var cam = new GameObject("c").AddComponent<Camera>();
            cam.transform.SetPositionAndRotation(Views[0].Item2, Quaternion.LookRotation(Views[0].Item3 - Views[0].Item2));
            cam.fieldOfView = 42f; cam.nearClipPlane = 0.1f; cam.farClipPlane = 260f;
            cam.gameObject.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;
            var rt = new RenderTexture(480, 270, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            cam.targetTexture = rt;
            var t = new Texture2D(480, 270, TextureFormat.RGB24, false);
            Vector3[] See(float exposure)
            {
                a.postExposure.Override(exposure);
                cam.Render(); cam.Render();
                RenderTexture.active = rt;
                t.ReadPixels(new Rect(0, 0, 480, 270), 0, 0);
                RenderTexture.active = null;
                return Fields(t.GetPixels());
            }
            float best = 9f, light = 0f; float[] now = null;
            for (float e = -0.3f; e < 0.95f; e += 0.15f)
            {
                var seen = See(e);
                float[] v = { 1, 1, 1, 1, 1, 1, 0, 0 }, step = { 0.05f, 0.05f, 0.05f, 0.08f, 0.08f, 0.12f, 0.2f, 0.02f };
                float Off(float[] q)
                {
                    var d = new float[seen.Length];
                    for (int i = 0; i < d.Length; i++) { Vector3 m = Grade(q, seen[i]) - goal[i]; d[i] = (Mathf.Abs(m.x) + Mathf.Abs(m.y) + Mathf.Abs(m.z)) / 3f; }
                    System.Array.Sort(d);
                    int n = (int)(d.Length * 0.85f);                   // where a shadow or a tree lies elsewhere it does not count
                    float s = 0; for (int i = 0; i < n; i++) s += d[i];
                    return s / n;
                }
                float off = Off(v), plain = off;
                for (int round = 0; round < 14; round++)
                    for (int k = 0; k < v.Length; k++)
                    {
                        foreach (float s in new[] { step[k], -step[k] })
                            while (true) { var q = (float[])v.Clone(); q[k] += s; float x = Off(q); if (x >= off - 1e-6f) break; off = x; v = q; }
                        step[k] *= 0.6f;
                    }
                Debug.Log($"MATCH exposure {e:0.00}: {plain:0.0000} without the table, {off:0.0000} with it ({string.Join(" ", v.Select(x => x.ToString("0.00")))})");
                if (off < best) { best = off; now = v; light = e; }
            }
            a.postExposure.Override(light);
            const int S = 32;
            var lut = new Texture2D(S * S, S, TextureFormat.RGBA32, false, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            for (int b = 0; b < S; b++) for (int g = 0; g < S; g++) for (int r = 0; r < S; r++)
            {
                Vector3 c = Grade(now, new Vector3(r, g, b) / (S - 1f));
                lut.SetPixel(b * S + r, g, new Color(c.x, c.y, c.z, 1f));
            }
            lut.Apply(false, false);
            const string file = "Assets/_Game/Settings/Evening_Colours.asset";
            var old = AssetDatabase.LoadAssetAtPath<Texture2D>(file);
            if (old) { EditorUtility.CopySerialized(lut, old); lut = old; } else AssetDatabase.CreateAsset(lut, file);
            table.active = true; table.texture.Override(lut); table.contribution.Override(1f);
            foreach (Object x in new Object[] { look, a, w, table, lut }) EditorUtility.SetDirty(x);
            AssetDatabase.SaveAssets();
            Vivid();
            Object.DestroyImmediate(cam.gameObject);
            Debug.Log($"MATCH end {best:0.0000}: exposure {light:0.00}, table {string.Join(" ", now.Select(x => x.ToString("0.000")))}");
        }

        /// Livelier than the reference, for a small screen in daylight: shade is opened, pale colours get more colour, strong
        /// ones hardly any. Always starts from the matched table, so it can be run any number of times.
        public static void Vivid()
        {
            const float Open = 0.72f, Colour = 0.38f, Contrast = 0.1f;
            var from = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Game/Settings/Evening_Colours.asset");
            var p = from.GetPixels();
            for (int i = 0; i < p.Length; i++)
            {
                Vector3 c = new(p[i].r, p[i].g, p[i].b);
                float l = 0.2126f * c.x + 0.7152f * c.y + 0.0722f * c.z, n = Mathf.Pow(l, Open);
                n = Mathf.Clamp01(n + Contrast * Mathf.Sin((n - 0.5f) * 2f * Mathf.PI) / (2f * Mathf.PI));
                c *= Mathf.Min(n / Mathf.Max(l, 1e-4f), 3f);
                float s = 1f + Colour * (1f - Mathf.Clamp01(Mathf.Max(c.x, c.y, c.z) - Mathf.Min(c.x, c.y, c.z)));
                for (int k = 0; k < 3; k++) c[k] = Mathf.Clamp01(n + (c[k] - n) * s);
                p[i] = new Color(c.x, c.y, c.z, 1f);
            }
            const string file = "Assets/_Game/Settings/Evening_Colours_Vivid.asset";
            var to = AssetDatabase.LoadAssetAtPath<Texture2D>(file);
            if (!to) AssetDatabase.CreateAsset(to = new Texture2D(from.width, from.height, TextureFormat.RGBA32, false, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear }, file);
            to.SetPixels(p);
            to.Apply(false, false);
            var look = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/_Game/Settings/Evening_Look.asset");
            look.TryGet<ColorLookup>(out var table);
            table.active = true; table.texture.Override(to); table.contribution.Override(1f);
            foreach (Object x in new Object[] { to, table, look }) EditorUtility.SetDirty(x);
            AssetDatabase.SaveAssets();
            Debug.Log("VIVID done");
        }

        /// strength of red, green and blue, curve, contrast, colour, more colour where it is bright, lift
        static Vector3 Grade(float[] v, Vector3 c)
        {
            for (int k = 0; k < 3; k++) c[k] = (Mathf.Pow(Mathf.Max(c[k] * v[k], 0f), v[3]) - 0.5f) * v[4] + 0.5f + v[7];
            float l = 0.2126f * c.x + 0.7152f * c.y + 0.0722f * c.z, s = v[5] + v[6] * (l - 0.5f);
            for (int k = 0; k < 3; k++) c[k] = Mathf.Clamp01(l + (c[k] - l) * s);
            return c;
        }

        /// finds how far the sky picture must be turned: the brightest side of the sky belongs behind the sun
        public static void Sky()
        {
            var cube = AssetDatabase.LoadAssetAtPath<Cubemap>("Assets/_Game/Art/Sky/evening.hdr");
            EditorSceneManager.OpenScene(WorldBuilder.Scene);
            RenderSettings.fog = false;
            var o = new GameObject("c");
            var cam = o.AddComponent<Camera>();
            cam.cullingMask = 0; cam.fieldOfView = 90; cam.aspect = 1;
            var rt = new RenderTexture(256, 256, 24, RenderTextureFormat.ARGBFloat);
            cam.targetTexture = rt;
            o.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = false;
            RenderSettings.skybox.SetFloat("_Rotation", 0);
            Vector3 sum = Vector3.zero; float best = 0; Vector3 bestDir = default;
            for (int k = 0; k < 4; k++)
            {
                o.transform.rotation = Quaternion.Euler(-30, k * 90, 0);
                cam.Render();
                RenderTexture.active = rt;
                var t = new Texture2D(256, 256, TextureFormat.RGBAFloat, false, true);
                t.ReadPixels(new Rect(0, 0, 256, 256), 0, 0);
                var c = t.GetPixels();
                for (int i = 0; i < c.Length; i++)
                {
                    float l = c[i].r + c[i].g + c[i].b;
                    Vector3 d = o.transform.TransformDirection(new Vector3((i % 256 + 0.5f) / 128f - 1f, (i / 256 + 0.5f) / 128f - 1f, 1f)).normalized;
                    if (l > best) { best = l; bestDir = d; }
                    sum += d * Mathf.Max(l - 3f, 0f);
                }
            }
            var sun = -RenderSettings.sun.transform.forward;
            Debug.Log($"SKY brightest {best} at yaw {M.Yaw(bestDir):0.0} up {Mathf.Asin(bestDir.y) * Mathf.Rad2Deg:0.0}, bright side yaw {M.Yaw(sum):0.0}, sun yaw {M.Yaw(sun):0.0} up {Mathf.Asin(sun.y) * Mathf.Rad2Deg:0.0}");
        }

        /// what the start view draws, heaviest first: triangles by kind of thing, seen by the camera or only throwing a shadow
        public static void Weigh()
        {
            EditorSceneManager.OpenScene(WorldBuilder.Scene);
            var cam = new GameObject("scale").AddComponent<Camera>();
            cam.transform.SetPositionAndRotation(new Vector3(0.62f, 1.9f, -4.4f), Quaternion.LookRotation(new Vector3(0f, -0.08f, 1f)));
            cam.fieldOfView = 50f; cam.aspect = 16f / 9f; cam.farClipPlane = 260f;
            var planes = GeometryUtility.CalculateFrustumPlanes(cam);
            var all = new Dictionary<string, (long seen, long shade, int n)>();
            var level = new Dictionary<Renderer, bool>();
            foreach (var g in Object.FindObjectsByType<LODGroup>(FindObjectsInactive.Exclude))
            {
                float high = g.size * g.transform.lossyScale.y / (2f * Vector3.Distance(cam.transform.position, g.transform.TransformPoint(g.localReferencePoint)) * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad)) * QualitySettings.lodBias;
                bool taken = false;
                foreach (var l in g.GetLODs())
                {
                    bool now = !taken && high >= l.screenRelativeTransitionHeight; taken |= now;
                    foreach (var r in l.renderers) if (r) level[r] = level.TryGetValue(r, out bool b) && b || now;
                }
            }
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude))
            {
                if (!r.enabled || level.TryGetValue(r, out bool on) && !on) continue;
                var m = r is SkinnedMeshRenderer s ? s.sharedMesh : r.TryGetComponent<MeshFilter>(out var f) ? f.sharedMesh : null;
                if (!m) continue;
                long t = 0; for (int k = 0; k < m.subMeshCount; k++) t += m.GetIndexCount(k) / 3;
                bool seen = r.shadowCastingMode != ShadowCastingMode.ShadowsOnly && GeometryUtility.TestPlanesAABB(planes, r.bounds);
                bool shade = r.shadowCastingMode != ShadowCastingMode.Off && Vector3.Distance(r.bounds.ClosestPoint(cam.transform.position), cam.transform.position) < 34f;
                if (!seen && !shade) continue;
                all.TryGetValue(m.name, out var was);
                all[m.name] = (was.seen + (seen ? t : 0), was.shade + (shade ? t : 0), was.n + 1);
            }
            Debug.Log($"WEIGH all seen {all.Values.Sum(x => x.seen)}, shadow {all.Values.Sum(x => x.shade)} (before occlusion and mesh levels)");
            foreach (var p in all.OrderByDescending(x => x.Value.seen + x.Value.shade).Take(32)) Debug.Log($"WEIGH {p.Key} x{p.Value.n}: seen {p.Value.seen}, shadow {p.Value.shade}");
        }
    }
}
