using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace Sapuwa.EditorTools
{
    /// <summary>
    /// The village as it was laid out in Godot (village_layout.json), turned into Unity's space:
    /// Godot looks along -Z and is right-handed, Unity looks along +Z and is left-handed, so z changes its sign.
    /// </summary>
    public class Layout
    {
        public const string File_ = "Assets/_Game/Editor/World/village_layout.json";
        public readonly JObject Json;
        public Layout() { Json = JObject.Parse(File.ReadAllText(File_)); }

        /// The market came after the first version of the village: its ground is trodden bare, and a path leads there from the lane.
        /// 1 = bare, 0 = as it was
        public static readonly Vector3 Market = new(13f, 0f, -6f);
        public static float Bare(float x, float z)
        {
            float wave = 0.5f * Mathf.Sin(x * 1.7f + 1f) * Mathf.Cos(z * 1.3f) + 0.25f * Mathf.Sin(x * 3.1f - z * 2.3f);
            float Box(float cx, float cz, float hx, float hz) { float a = Mathf.Abs(x - cx) - hx, b = Mathf.Abs(z - cz) - hz; return new Vector2(Mathf.Max(a, 0), Mathf.Max(b, 0)).magnitude + Mathf.Min(Mathf.Max(a, b), 0); }
            float d = Mathf.Min(Box(Market.x, Market.z, 7.9f, 4.1f), Box(3.6f, Market.z, 2.4f, 1.0f)) + wave * 0.5f;
            return Mathf.Clamp01(1f - d / 1.1f);
        }

        /// lane, grass and the third number of a point of the ground
        public static Color Trodden(Vector3 p, Color c)
        {
            float b = Bare(p.x, p.z);
            return b <= 0f ? c : new Color(Mathf.Max(c.r, b * b), Mathf.Min(c.g, 1f - Mathf.Clamp01(b * 1.6f)), c.b, c.a);
        }

        public static float[] F(JToken t) => t == null || t.Type == JTokenType.Null ? System.Array.Empty<float>() : t.Select(x => (float)x).ToArray();

        /// 12 numbers: columns x, y, z and origin, in Godot's space
        public static void Place(float[] m, out Vector3 pos, out Quaternion rot, out Vector3 scale)
        {
            Vector3 x = new(m[0], m[1], -m[2]), y = new(m[3], m[4], -m[5]), z = new(-m[6], -m[7], m[8]);
            pos = new Vector3(m[9], m[10], -m[11]);
            scale = new Vector3(x.magnitude, y.magnitude, z.magnitude);
            rot = Quaternion.LookRotation(z.normalized, y.normalized);
        }

        public static void Place(Transform t, float[] m, bool model)
        {
            Place(m, out var p, out var r, out var s);
            // Unity mirrors a model file along x where Godot keeps it, so a model needs half a turn more
            t.SetLocalPositionAndRotation(p, model ? r * Quaternion.AngleAxis(180, Vector3.up) : r);
            t.localScale = s;
        }

        public class Surface { public Vector3[] v, n; public Vector2[] uv; public Color[] c; public int[] i; public string mat; }

        public List<Surface> Mesh(string id)
        {
            var list = new List<Surface>();
            foreach (var j in Json["meshes"][id])
            {
                var s = new Surface { v = V3(F(j["v"])), n = V3(F(j["n"])), i = j["i"] is JArray a ? a.Select(x => (int)x).ToArray() : null, mat = (string)j["mat"] };
                float[] uv = F(j["uv"]);
                s.uv = new Vector2[uv.Length / 2];
                for (int k = 0; k < s.uv.Length; k++) s.uv[k] = new Vector2(uv[2 * k], 1f - uv[2 * k + 1]);     // Godot counts v from the top
                float[] c = F(j["c"]);
                int w = c.Length / Mathf.Max(s.v.Length, 1);
                s.c = new Color[w == 0 ? 0 : s.v.Length];
                for (int k = 0; k < s.c.Length; k++) s.c[k] = new Color(c[w * k], c[w * k + 1], c[w * k + 2], w > 3 ? c[w * k + 3] : 1f);
                if (s.i == null || s.i.Length == 0) s.i = Enumerable.Range(0, s.v.Length).ToArray();      // a shape without a list draws its points in order
                // the triangles keep their order: both engines call clockwise the front, and turning z and the hand together changes nothing to the eye
                list.Add(s);
            }
            return list;
        }

        public static Vector3[] V3(float[] a)
        {
            var v = new Vector3[a.Length / 3];
            for (int k = 0; k < v.Length; k++) v[k] = new Vector3(a[3 * k], a[3 * k + 1], -a[3 * k + 2]);
            return v;
        }

        public static UnityEngine.Mesh Plain(string name, Surface s)
        {
            var m = new UnityEngine.Mesh { name = name, indexFormat = s.v.Length > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            m.SetVertices(s.v);
            m.SetNormals(s.n);
            if (s.uv.Length == s.v.Length) m.SetUVs(0, s.uv);
            m.SetTriangles(s.i, 0);
            m.RecalculateBounds();
            if (s.uv.Length == s.v.Length) m.RecalculateTangents();
            m.Optimize();
            return m;
        }
    }
}
