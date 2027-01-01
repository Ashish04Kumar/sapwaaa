using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace Sapuwa.EditorTools
{
    /// <summary>Sarpanch Amma's loudspeaker, the fair, and what missions 9 to 12 need in the village.</summary>
    public static partial class CastBuilder
    {
        static readonly Vector2 Speaker = new(-3.3f, -3.3f), Fair = new(-3.4f, -8.3f), Load = new(1.6f, 6.8f), End = new(1.6f, -6.2f), Hide = new(-12.6f, 46.1f);
        const float FairYaw = 18f;                // the people see the stage with the sun on it
        static readonly Vector2[] LaddooWay = { new(-0.3f, 21.5f), new(-3.5f, 29f), new(-12f, 31f), new(-15f, 39f), new(-9f, 43.5f), new(-6f, 36.5f), new(-2.5f, 29f), new(-0.3f, 21.5f) };
        static readonly Vector2[] PagesAt = { new(-1.6f, 15.5f), new(7f, 22.5f), new(-12f, 11f), new(3f, 5.5f), new(-13f, 2f), new(-4f, 30f), new(12f, 27f), new(-9f, -8f) };

        /// moves every ring as little as possible, so that nothing solid stands near it or in the straight way from the one before
        static Vector2[] Clear(Vector2[] way)
        {
            Physics.SyncTransforms();
            const float High = 1f;
            bool Free(Vector3 p, float r) => !Physics.CheckSphere(p, r, Layers.SolidMask, QueryTriggerInteraction.Ignore);
            var r = new Vector2[way.Length];
            float most = 0f;
            for (int i = 0; i < way.Length; i++)
            {
                r[i] = way[i];
                for (float d = 0f; d < 6f; d += 0.5f)
                {
                    bool found = false;
                    for (int k = 0; k < 16 && !found; k++)
                    {
                        Vector2 v = way[i] + d * new Vector2(Mathf.Sin(k * Mathf.PI / 8f), Mathf.Cos(k * Mathf.PI / 8f));
                        Vector3 p = Ground(v.x, v.y) + Vector3.up * (High + 1.6f);
                        if (!Free(p, 2.5f)) continue;
                        if (i > 0)
                        {
                            Vector3 from = Ground(r[i - 1].x, r[i - 1].y) + Vector3.up * (High + 0.6f), to = p - from - Vector3.up;
                            if (Physics.SphereCast(from, 1.45f, to.normalized, out _, to.magnitude, Layers.SolidMask, QueryTriggerInteraction.Ignore)) continue;
                        }
                        r[i] = v; found = true;
                    }
                    if (found) { most = Mathf.Max(most, d); break; }
                    if (d > 5f) Debug.LogError("CAST no clear place for laddoo ring " + (i + 1));
                }
            }
            Debug.Log($"CAST laddoo rings moved by {most} m at most: {string.Join(" ", r)}");
            return r;
        }

        static void MakeMela(Player player, Sheru sheru, Bull bull, Keeper keeper, AutoRickshaw auto)
        {
            var root = Child("Mela", _cast);
            var amma = MakeAmma(root);
            var counter = keeper.transform.parent;
            Interactable AtShop(string n, string verb, string goal) { Vector3 c = counter.TransformPoint(0, 0, -1.54f); return Clue(n, root, c.x, c.z, counter.TransformPoint(0, 1.1f, -0.5f), verb, 2f, goal, 2.2f); }

            // 9: pages in the wind
            var nine = root.gameObject.AddComponent<MissionDiary>();
            nine.player = player; nine.sheru = sheru; nine.keeper = keeper;
            nine.dada = AtShop("Dada lost his pages", "TALK", "dada_diary");
            var pages = Child("Pages", root);
            nine.pages = PagesAt.Select((v, i) =>
            {
                var t = Child("Page " + (i + 1), pages); t.position = Ground(v.x, v.y);
                var m = Model("Props/Mela/Page.fbx", t, false);
                m.transform.localScale = Vector3.one * 2f;         // large enough to be seen on a phone
                foreach (var r in m.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.On;
                t.gameObject.SetActive(false);
                return t;
            }).ToArray();
            nine.mark = Child("Nearest page", root); nine.mark.position = nine.pages[0].position;
            Mark(nine.mark, "page", 1.9f);

            // 10: laddoos on the back seat
            var ten = root.gameObject.AddComponent<MissionLaddoo>();
            ten.player = player; ten.auto = auto; ten.bull = bull; ten.amma = amma;
            ten.load = Ring("Load", root, Load, 11, "laddoo_load");
            ten.end = Ring("End", root, End, 12, "laddoo_end");
            ten.rings = Clear(LaddooWay).Select((v, i) => Ring("Laddoo ring " + (i + 1), root, v, 13 + i, "laddoo_ring")).ToArray();
            ten.box = Model("Props/Mela/Laddoo_Box.fbx", auto.shell, false).transform;
            ten.box.localPosition = BoxSeat;
            ten.heap = Find(ten.box.gameObject, "Laddoos").GetComponent<MeshFilter>();
            ten.box.gameObject.SetActive(false);

            // 11: the money box
            var eleven = root.gameObject.AddComponent<MissionChanda>();
            eleven.player = player; eleven.sheru = sheru; eleven.keeper = keeper; eleven.amma = amma;
            Vector3 stood = Ground(Layout.Market.x - 3.4f, Layout.Market.z + 0.9f);
            eleven.ground = Clue("Where the box stood", root, stood.x - 0.9f, stood.z - 0.3f, stood + Vector3.up * 0.1f, "SEARCH", 2f, "clue_ground", 1.2f);
            eleven.dada = AtShop("Ask Dada about the box", "ASK", "clue_dada_box");
            var h = Child("x", root); At(h, "Hay_Stack"); Vector3 hay = h.position; Object.DestroyImmediate(h.gameObject);
            Vector3 at = hay + new Vector3(-1.45f, 0, -0.9f);
            eleven.stack = Clue("Look into the hay", root, at.x, at.z, hay + Vector3.up * 0.65f, "SEARCH", 2.2f, "hay_box", 2f);
            eleven.mark = Child("Nearest clue", root); eleven.mark.position = stood;
            Mark(eleven.mark, "clue", 2f);
            eleven.box = Model("Props/Mela/Chanda_Box.fbx", root, false).transform;
            eleven.box.gameObject.SetActive(false);

            // 12: the fair
            var fair = Child("Fair", root, Ground(Fair.x, Fair.y), FairYaw);
            var twelve = root.gameObject.AddComponent<MissionMela>();
            twelve.player = player; twelve.sheru = sheru; twelve.auto = auto; twelve.keeper = keeper; twelve.bull = bull; twelve.amma = amma;
            var model = Model("Props/Mela/Stage.fbx", fair, false);
            WorldBuilder.CullAt(model, 90f);
            Block("Stage", fair, new Vector3(0, Deck / 2f, 0), new Vector3(5.2f, Deck, 2.7f), 0f);
            Block("Steps", fair, new Vector3(-2.85f, Deck / 4f, 0), new Vector3(0.6f, Deck / 2f, 1f), 0f);
            Block("Back", fair, new Vector3(0, 1.5f, 1.3f), new Vector3(5.2f, 3f, 0.1f), 0f);
            Block("Table", fair, new Vector3(3.75f, 0.43f, -0.55f), new Vector3(1.85f, 0.87f, 0.7f), 0f);
            twelve.fair = fair.gameObject;
            Transform On(string n, float x, float y, float z, float yaw) { var t = Child(n, root); t.SetPositionAndRotation(y > 0f ? fair.TransformPoint(x, y, z) : OnGround(fair.TransformPoint(x, 0, z)), M.Yaw(FairYaw + yaw)); return t; }
            twelve.stage = On("Stage middle", 0, 0, 0, 180f);
            twelve.his = On("Sheru speaks", -0.75f, Deck, -0.45f, 180f - 8f);
            twelve.mine = On("Sapuwa stands", 0.65f, Deck, -0.45f, 180f + 8f);
            twelve.dadas = On("Dada stands", 3.75f, 0, -0.02f, 180f + 10f);
            twelve.bulls = On("Bholu stands", -3.9f, 0, -2.3f, 120f);
            twelve.leave = On("Afterwards", 0.6f, 0, -3.3f, 0f);
            twelve.hide = Child("Sheru hides", root); twelve.hide.SetPositionAndRotation(Ground(Hide.x, Hide.y), M.Yaw(165f));
            Mark(twelve.hide, "m12_sheru", 2.25f);
            twelve.end = ten.end;
            twelve.petals = Petals(fair);
            fair.gameObject.SetActive(false);

            MakeMarbles(player);
            var deeds = root.gameObject.AddComponent<Deeds>();
            deeds.player = player; deeds.auto = auto; deeds.shop = counter.GetComponent<VillageShop>();
        }
        const float Deck = 0.46f;

        // where the marbles should lie; each one goes to the nearest ground that Sapuwa can reach
        static readonly Vector2[] MarblesAt =
        {
            new(-10f, 8f), new(-4.5f, 1.8f), new(-9.5f, 1.5f), new(-2.6f, 9.5f), new(-6f, 13.5f), new(-15f, 14f), new(-17f, 22f), new(-11f, 26f), new(-6.5f, 17f), new(5.5f, 20f),
            new(8.5f, 18.5f), new(3.2f, 10.8f), new(13.5f, 5f), new(15.5f, 10f), new(10.5f, 14.5f), new(6.2f, 6f), new(19f, -6f), new(13f, -6.8f), new(7.5f, -10.8f), new(-11.5f, -1f),
            new(-20f, -10f), new(20f, -11.5f), new(0.5f, -12.6f), new(-21f, 10f), new(20f, 20f), new(9.5f, 36f), new(-1.5f, 38.5f), new(-16f, 44f), new(18f, 44f), new(-21f, 45f),
        };

        static void MakeMarbles(Player player)
        {
            // everywhere he gets to on foot, in squares of half a metre
            const float S = 0.5f;
            Physics.SyncTransforms();
            var free = new System.Collections.Generic.Dictionary<Vector2Int, bool>();
            bool Free(Vector2Int c)
            {
                if (free.TryGetValue(c, out bool f)) return f;
                Vector3 at = new(c.x * S, 0, c.y * S);
                return free[c] = !Physics.CheckCapsule(at + Vector3.up * 0.75f, at + Vector3.up * 1.5f, 0.3f, Layers.SolidMask, QueryTriggerInteraction.Ignore);
            }
            var start = new Vector2Int(0, -8);
            var seen = new System.Collections.Generic.HashSet<Vector2Int> { start };
            var next = new System.Collections.Generic.Queue<Vector2Int>(seen);
            while (next.Count > 0)
            {
                var c = next.Dequeue();
                foreach (var d in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
                    if (!seen.Contains(c + d) && Mathf.Abs(c.x + d.x) < 60 && Mathf.Abs(c.y + d.y) < 120 && Free(c + d)) { seen.Add(c + d); next.Enqueue(c + d); }
            }
            var root = Child("Marbles", _cast);
            var m = root.gameObject.AddComponent<Marbles>();
            m.player = player;
            m.clink = Sound("Clink", root, Vector3.zero, "goti.wav", 20f);
            var model = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(Art + "Props/Mela/Kancha.fbx");
            var kinds = Enumerable.Range(0, 3).Select(i => Find(model, "Kancha_" + i)).ToArray();
            float most = 0f;
            m.all = MarblesAt.Select((v, i) =>
            {
                var c = seen.OrderBy(x => (new Vector2(x.x, x.y) * S - v).sqrMagnitude).First();
                most = Mathf.Max(most, (new Vector2(c.x, c.y) * S - v).magnitude);
                var t = Draw($"k{i + 1:00}", root, kinds[i % 3].GetComponent<MeshFilter>().sharedMesh, kinds[i % 3].GetComponent<Renderer>().sharedMaterial);
                t.position = Ground(c.x * S, c.y * S) + Vector3.up * 0.085f;
                t.rotation = Quaternion.Euler(20f, i * 47f, 10f);
                t.localScale = Vector3.one * 0.075f;
                WorldBuilder.CullAt(t.gameObject, 26f);
                return t;
            }).ToArray();
            Debug.Log($"CAST {m.all.Length} marbles on {seen.Count} free squares, moved by {most:0.0} m at most");
        }

        static readonly Vector3 BoxSeat = new(0f, 0.60f, -0.62f);

        static Vector3 OnGround(Vector3 v) => Ground(v.x, v.z);

        static Amma MakeAmma(Transform root)
        {
            var t = Child("Loudspeaker", root, Ground(Speaker.x, Speaker.y), -42f);
            var a = t.gameObject.AddComponent<Amma>();
            a.pole = Child("Pole", t);
            var m = Model("Props/Mela/Bhompu.fbx", a.pole, false);
            WorldBuilder.CullAt(m, 110f);
            a.spot = Spot("Spot", t, new Vector3(0, 0, -1.25f), 0f, "TALK", 1.9f, new Vector3(0, 1.3f, 1.25f));
            Post(t, Vector3.zero, 0.1f, 3f);
            Mark(a, "bhompu", 4f);
            return a;
        }

        /// marigold petals over the stage
        static ParticleSystem Petals(Transform fair)
        {
            var s = Particles("Petals", fair, new Vector3(0, 3.4f, -1.2f), Glow("petal", new Color(1f, 0.58f, 0.08f, 0.95f), true, Puff()), 140, 4.5f, 0.05f, 0.10f, 0.05f, 0.25f, 0.07f);
            var main = s.main; main.loop = true; main.duration = 5f;
            var e = s.emission; e.rateOverTime = 30;
            var sh = s.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(6f, 0.3f, 3.4f);
            var n = s.noise; n.enabled = true; n.strength = 0.35f; n.frequency = 0.5f; n.quality = ParticleSystemNoiseQuality.Low;
            return s;
        }
    }
}
