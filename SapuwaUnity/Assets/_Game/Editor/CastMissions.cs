using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Sapuwa.EditorTools
{
    /// <summary>What missions 5 to 7 need in the village: the sunglasses, the hay, the rings on the ground, the pots on the wall.</summary>
    public static partial class CastBuilder
    {
        /// an empty place on a bone, given as seen from the character while he stands
        static Transform Place(string n, Body body, string bone, Vector3 at, Vector3 turn, float scale)
        {
            var t = new GameObject(n).transform;
            t.SetPositionAndRotation(body.transform.TransformPoint(at), body.transform.rotation * Quaternion.Euler(turn));
            t.localScale = Vector3.one * scale;
            t.SetParent(body.bones.First(b => b.name == bone).bone, true);
            return t;
        }

        /// stands on the ground in front of something and looks at it
        static Interactable Clue(string n, Transform p, float x, float z, Vector3 to, string verb, float reach, string goal, float high)
        {
            Vector3 at = Ground(x, z);
            float yaw = M.Yaw(to - at);
            var s = Spot(n, p, at, yaw, verb, reach, Quaternion.Inverse(M.Yaw(yaw)) * (to - at));
            s.transform.SetPositionAndRotation(at, M.Yaw(yaw));                 // the parent may stand anywhere
            s.usable = false;
            Mark(s, goal, high);
            return s;
        }

        // --- mission 5 ------------------------------------------------------------------------------

        static void MakeGlasses(Player player, Sheru sheru, Bull bull, Keeper keeper)
        {
            var root = Child("Glasses", _cast);
            var m = root.gameObject.AddComponent<MissionGlasses>();
            m.player = player; m.sheru = sheru; m.bull = bull; m.keeper = keeper;
            var cot = Child("cot", root); At(cot, "charpai");
            var pump = Child("pump", root); At(pump, "hand_pump");
            var hay = Child("hay", root); At(hay, "Hay_Stack");
            Vector3 c = cot.TransformPoint(-0.35f, 0, -0.95f);
            m.cot = Clue("Look at the bed", root, c.x, c.z, cot.position + Vector3.up * 0.3f, "SEARCH", 2f, "clue_cot", 1.5f);
            c = pump.TransformPoint(0.75f, 0, -0.75f);
            m.pump = Clue("Look at the pump", root, c.x, c.z, pump.TransformPoint(0, 0.3f, -0.4f), "SEARCH", 2f, "clue_pump", 2f);
            var counter = keeper.transform.parent;
            c = counter.TransformPoint(0, 0, -1.54f);
            m.dada = Clue("Ask Dada", root, c.x, c.z, counter.TransformPoint(0, 1.1f, -0.5f), "ASK", 2f, "clue_dada", 2.2f);
            c = hay.position + new Vector3(-1.45f, 0, -0.9f);
            m.stack = Clue("Take hay", root, c.x, c.z, hay.position + Vector3.up * 0.75f, "TAKE", 2.2f, "hay", 2f);
            foreach (var i in new[] { m.cot, m.pump, m.dada }) i.transform.SetSiblingIndex(0);
            foreach (var t in new[] { cot, pump, hay }) Object.DestroyImmediate(t.gameObject);
            m.glasses = Model("Props/Glasses/Glasses.fbx", root, false).transform;
            m.glasses.gameObject.SetActive(false);
            // before Sapuwa's eyes, wherever he looks in the picture the model was stored in; on Bholu's nose
            var hero = player.hero.body;
            Vector3 Eye(string b) => hero.transform.InverseTransformPoint(hero.bones.First(x => x.name == b).bone.position);
            Vector3 l = Eye("eye_l"), r = Eye("eye_r"), side = (r - l).normalized;
            float turn = -Mathf.Atan2(side.z, side.x) * Mathf.Rad2Deg;
            m.onHero = Place("Glasses place", hero, "Head", (l + r) / 2f + M.Yaw(turn) * HeroGlasses, new Vector3(-4f, turn, 0), 1.42f);
            m.onBull = Place("Glasses place", bull.body, "DEF-spine.012_09", BullGlasses, new Vector3(-14f, 0, 0), 2.05f);
            m.bundle = Child("Hay bundle", root);
            var b = Model("Props/Hay_Stack/Hay_Stack.fbx", m.bundle, true);
            var size = b.GetComponentsInChildren<Renderer>().Select(r => r.bounds).Aggregate((x, y) => { x.Encapsulate(y); return x; });
            float k = 0.46f / Mathf.Max(size.size.x, size.size.z);
            b.transform.localScale = Vector3.one * k;
            b.transform.localPosition = -(size.center - m.bundle.position) * k;
            m.bundle.gameObject.SetActive(false);
            Debug.Log($"CAST hay {size.size} times {k:0.000}, {b.GetComponentsInChildren<Renderer>().Sum(Triangles)} triangles; glasses {Triangles(m.glasses.GetComponentInChildren<Renderer>())}");
        }
        static readonly Vector3 HeroGlasses = new(0, 0.012f, 0.05f), BullGlasses = new(0, 1.30f, 1.34f);

        // --- mission 6 ------------------------------------------------------------------------------

        static readonly Vector2[] Stops = { new(0.55f, 10.2f), new(-10.5f, 43.5f), new(0.9f, -3.2f) };

        static void MakeRide(Player player, Sheru sheru, AutoRickshaw auto, Keeper keeper, Bull bull)
        {
            var root = Child("VIP ride", _cast);
            var m = root.gameObject.AddComponent<MissionRide>();
            m.player = player; m.sheru = sheru; m.auto = auto; m.keeper = keeper; m.bull = bull;
            string[] goals = { "vip_shop", "vip_tank", "vip_fan" };
            m.rings = Stops.Select((s, n) => Ring("Ring " + (n + 1), root, s, n + 1, goals[n])).ToArray();
        }

        /// a round mark of chalk on the ground, broken off here and there. Each number is a mesh of its own.
        static Transform Ring(string name, Transform root, Vector2 s, int number, string goal)
        {
            var ring = Child(name, root);
            ring.position = Ground(s.x, s.y);
            const int N = 60;
            var random = new System.Random(number + 4);
            float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
            var v = new Vector3[2 * N + 2]; var ix = new List<int>();
            for (int i = 0; i <= N; i++)
            {
                float a = i * Mathf.PI * 2f / N;
                for (int k = 0; k < 2; k++)
                {
                    float far = 2.1f + (k == 0 ? -1 : 1) * R(0.045f, 0.08f);
                    v[2 * i + k] = i == N ? v[k] : Ground(s.x + Mathf.Cos(a) * far, s.y + Mathf.Sin(a) * far) + Vector3.up * 0.014f - ring.position;
                }
                if (i < N && i % 10 != 9) ix.AddRange(new[] { 2 * i, 2 * i + 2, 2 * i + 1, 2 * i + 1, 2 * i + 2, 2 * i + 3 });
            }
            var chalk = new Mesh { vertices = v, triangles = ix.ToArray(), normals = Enumerable.Repeat(Vector3.up, v.Length).ToArray(), uv = new Vector2[v.Length] };
            Draw("Chalk", ring, WorldBuilder.Keep(chalk, "vip_ring_" + number), MaterialBuilder.Get("chalk"));
            if (goal != "") Mark(ring, goal, 1.6f);
            return ring;
        }

        // --- mission 7 ------------------------------------------------------------------------------

        static void MakePots(Player player, Sheru sheru, Keeper keeper, ClayPot pot)
        {
            const float From = -10.35f, To = -7.0f;                   // along the old wall south of the mud house
            const int N = 6;
            var root = Child("Pots", _cast);
            var m = root.gameObject.AddComponent<MissionPots>();
            m.player = player; m.sheru = sheru; m.keeper = keeper; m.potPrefab = pot;
            // the middle of the wall's top, wherever it is broad enough
            Vector3 Top(float x)
            {
                var hits = new List<Vector3>();
                for (float z = -2.9f; z < -0.9f; z += 0.02f)
                    if (Physics.Raycast(new Vector3(x, 3f, z), Vector3.down, out var h, 5f, Layers.VehicleMask, QueryTriggerInteraction.Ignore) && h.point.y > 0.6f) hits.Add(h.point);
                if (hits.Count == 0) { Debug.LogError("CAST no wall at " + x); return new Vector3(x, 0.9f, -2f); }
                return new Vector3(x, hits.Max(h => h.y), hits.Average(h => h.z));
            }
            var tops = Enumerable.Range(0, N).Select(i => Top(Mathf.Lerp(From, To, i / (N - 1f)))).ToArray();
            Vector3 along = (tops[^1] - tops[0]).Flat().normalized, mid = tops.Aggregate((a, b) => a + b) / N;
            m.row = Child("Row", root, mid, M.Yaw(Vector3.Cross(along, Vector3.up)));
            m.places = tops.Select(t => m.row.InverseTransformPoint(t) + Vector3.down * 0.01f).ToArray();
            Transform Mine(string n, float x, float z) { Vector3 at = m.row.TransformPoint(x, 0, z); return Child(n, root, Ground(at.x, at.z), m.row.eulerAngles.y); }
            m.mine = Mine("Sapuwa stands", -1.2f, -4.5f);
            m.his = Mine("Sheru stands", 1.25f, -4.5f);
            m.eye = Mine("Eye", 0, -7.3f);
            m.eye.position += Vector3.up * 1.7f;
            m.eye.rotation = Quaternion.LookRotation(mid + Vector3.up * 0.1f - m.eye.position);
            m.begin = Spot("Begin", root, m.mine.position, m.row.eulerAngles.y, "START", 2.2f, new Vector3(0, 1, 1f));
            m.begin.usable = false;
            m.throwIt = Spot("Throw", root, m.mine.position, m.row.eulerAngles.y, "THROW", 0f, new Vector3(0, 1, 1f));
            m.throwIt.usable = false;
            Mark(m.begin, "pots_line", 1.9f);
            Debug.Log($"CAST wall {string.Join(" ", tops.Select(t => $"({t.x:0.00} {t.y:0.00} {t.z:0.00})"))}");

            // the ring that swings before the pots
            const int S = 40;
            var v = new Vector3[2 * S + 2]; var ix = new List<int>();
            for (int i = 0; i <= S; i++)
            {
                float a = i * Mathf.PI * 2f / S;
                Vector3 d = new(Mathf.Cos(a), Mathf.Sin(a), 0);
                v[2 * i] = d * 0.225f; v[2 * i + 1] = d * 0.262f;
                if (i < S) ix.AddRange(new[] { 2 * i, 2 * i + 1, 2 * i + 2, 2 * i + 1, 2 * i + 3, 2 * i + 2, 2 * i, 2 * i + 2, 2 * i + 1, 2 * i + 1, 2 * i + 2, 2 * i + 3 });
            }
            var loop = new Mesh { vertices = v, triangles = ix.ToArray(), normals = Enumerable.Repeat(Vector3.back, v.Length).ToArray(), uv = new Vector2[v.Length] };
            m.ring = Draw("Aim", m.row, WorldBuilder.Keep(loop, "aim_ring"), Glow("gold_ring", new Color(1f, 0.80f, 0.32f), false));
            m.ring.gameObject.SetActive(false);

            // a stone: a ball of twenty corners, pressed out of shape
            float g = (1f + Mathf.Sqrt(5f)) / 2f;
            Vector3[] p = { new(-1, g, 0), new(1, g, 0), new(-1, -g, 0), new(1, -g, 0), new(0, -1, g), new(0, 1, g), new(0, -1, -g), new(0, 1, -g), new(g, 0, -1), new(g, 0, 1), new(-g, 0, -1), new(-g, 0, 1) };
            int[] f = { 0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8, 3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1 };
            var r = new System.Random(8);
            for (int i = 0; i < p.Length; i++) p[i] = Vector3.Scale(p[i].normalized, new Vector3(0.058f, 0.044f, 0.05f)) * (0.85f + 0.3f * (float)r.NextDouble());
            var rock = new Mesh { vertices = f.Select(i => p[i]).ToArray(), triangles = Enumerable.Range(0, f.Length).ToArray(), uv = new Vector2[f.Length] };
            rock.RecalculateNormals();
            m.stone = Draw("Stone", root, WorldBuilder.Keep(rock, "stone"), MaterialBuilder.Get("stone"));
            m.stone.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.On;
            m.stone.gameObject.SetActive(false);
            m.clack = Sound("Clack", root, mid, "dice_hit_1.wav", 30f);
        }
    }
}
