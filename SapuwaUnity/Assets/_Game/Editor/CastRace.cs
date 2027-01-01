using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace Sapuwa.EditorTools
{
    /// <summary>The ways round the village, the bull cart, mission 13 and the race cup.</summary>
    public static partial class CastBuilder
    {
        // found by handover/work/route_tune.py on a map of everything solid (RouteMap): most room, no bend tighter than 5.6 m
        static readonly Vector2[] SmallWay = { new(-0.17f, -5.08f), new(0.19f, 4.25f), new(1.23f, 9.35f), new(0.08f, 19.83f), new(-0.64f, 25.02f), new(-4.13f, 29.55f), new(-10.36f, 30.39f), new(-19.1f, 24.02f), new(-19.14f, 14.4f), new(-17.61f, 7.89f), new(-13.66f, -6.25f), new(-5.6f, -9.28f) };
        static readonly Vector2[] BigWay = { new(0.43f, -4.9f), new(0.36f, 7.09f), new(1.19f, 11.9f), new(0.59f, 18.46f), new(3.37f, 22.95f), new(10.03f, 26.1f), new(14.56f, 32.74f), new(13.93f, 38.02f), new(9.83f, 41.63f), new(-0.25f, 42.84f), new(-9.91f, 41.54f), new(-17.98f, 37.33f), new(-19.64f, 27.12f), new(-19.27f, 16.85f), new(-14.81f, 2.12f), new(-11.05f, -7.09f), new(-4.71f, -9.34f) };
        static readonly Vector2 LineAt = new(-9.2f, -8.2f);

        static RaceTrack Track(string name, Transform root, Vector2[] way, int rings, int number)
        {
            // a smooth closed curve, cut into equal steps, beginning at the line
            var fine = new List<Vector2>();
            int n = way.Length;
            for (int i = 0; i < n; i++)
            {
                Vector2 a = way[(i + n - 1) % n], b = way[i], c = way[(i + 1) % n], d = way[(i + 2) % n];
                for (int k = 0; k < 200; k++) { float t = k / 200f; fine.Add(0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * (t * t) + (3f * b - a - 3f * c + d) * (t * t * t))); }
            }
            int first = Enumerable.Range(0, fine.Count).OrderBy(i => (fine[i] - LineAt).sqrMagnitude).First();
            fine = fine.Skip(first).Concat(fine.Take(first)).ToList();
            fine.Add(fine[0]);
            float all = 0f;
            for (int i = 1; i < fine.Count; i++) all += Vector2.Distance(fine[i - 1], fine[i]);
            int parts = Mathf.RoundToInt(all / RaceTrack.Step);
            var at = new List<Vector3>();
            float gone = 0f;
            for (int i = 1; i < fine.Count && at.Count < parts; i++)
            {
                float far = Vector2.Distance(fine[i - 1], fine[i]);
                while (at.Count < parts && at.Count * all / parts <= gone + far) { Vector2 p = Vector2.Lerp(fine[i - 1], fine[i], (at.Count * all / parts - gone) / Mathf.Max(far, 1e-6f)); at.Add(Ground(p.x, p.y)); }
                gone += far;
            }
            var t_ = Child(name, root);
            var track = t_.gameObject.AddComponent<RaceTrack>();
            track.at = at.ToArray();
            track.room = at.Select(p => { float r = 0.5f; while (r < 4f && !Physics.CheckSphere(p + Vector3.up * (r + 0.35f), r, Layers.VehicleMask, QueryTriggerInteraction.Ignore)) r += 0.1f; return r; }).ToArray();
            track.rings = Enumerable.Range(1, rings).Select(i => { Vector3 p = at[i * parts / rings % parts]; var r = Ring($"{name} ring {i}", t_, new Vector2(p.x, p.z), number + i, "race_ring"); r.gameObject.SetActive(false); return r; }).ToArray();
            int tight = System.Array.IndexOf(track.room, track.room.Min());
            Debug.Log($"CAST {name}: {track.Length:0} m, least room {track.room[tight]:0.0} m at {at[tight]}");
            return track;
        }

        static void MakeGrandPrix(Player player, Sheru sheru, Bull bull, AutoRickshaw auto)
        {
            var root = Child("Grand Prix", _cast);
            Physics.SyncTransforms();
            var small = Track("Small way", root, SmallWay, 6, 30);
            var big = Track("Big way", root, BigWay, 8, 40);

            // the line of chalk, right across
            Vector3 mid = big.at[0], dir = M.Yaw(big.YawAt(0f)) * Vector3.forward, right = new(dir.z, 0, -dir.x);
            var line = Child("Line", root, mid);
            const int N = 24;
            var random = new System.Random(13);
            var v = new Vector3[2 * N + 2]; var ix = new List<int>();
            for (int i = 0; i <= N; i++)
                for (int k = 0; k < 2; k++)
                {
                    Vector3 p = mid + right * ((i / (float)N - 0.5f) * 5.4f) + dir * ((k == 0 ? -1 : 1) * Mathf.Lerp(0.05f, 0.09f, (float)random.NextDouble()));
                    v[2 * i + k] = Ground(p.x, p.z) + Vector3.up * 0.013f - mid;
                    if (i < N && k == 0) ix.AddRange(new[] { 2 * i, 2 * i + 1, 2 * i + 2, 2 * i + 1, 2 * i + 3, 2 * i + 2 });
                }
            Draw("Chalk", line, WorldBuilder.Keep(new Mesh { vertices = v, triangles = ix.ToArray(), normals = Enumerable.Repeat(Vector3.up, v.Length).ToArray(), uv = new Vector2[v.Length] }, "grand_prix_line"), MaterialBuilder.Get("chalk"));
            line.gameObject.SetActive(false);

            // a pennant on either side, the same as in the foot race
            var flags = Child("Flags", root);
            var first = Object.FindAnyObjectByType<MissionRace>(FindObjectsInactive.Include);
            var cloths = new[] { -1f, 1f }.Select(side =>
            {
                Vector3 p = mid + right * (side * 3.1f);
                var f = Child("Pennant", flags, Ground(p.x, p.z));
                Transform cloth = null;
                foreach (Transform c in first.flag) { var o = Object.Instantiate(c.gameObject, f, false).transform; o.name = c.name; if (c == first.cloth) cloth = o; }
                return cloth;
            }).ToArray();

            // Bholu's cart. It looks along +z of its own place
            var pull = Child("Bull cart", root);
            var cart = pull.gameObject.AddComponent<BullCart>();
            cart.bull = bull; cart.sheru = sheru;
            cart.cart = Child("Cart", pull);
            var model = Model("Props/Thela/Thela.fbx", cart.cart, false);
            model.transform.localRotation = M.Yaw(90f);
            cart.wheels = new[] { "FL", "FR", "BL", "BR" }.Select(w =>
            {
                var wheel = Find(model, "Thela_Wheel_" + w);
                var hub = Child("Hub " + w, cart.cart, cart.cart.InverseTransformPoint(wheel.GetComponentInChildren<Renderer>().bounds.center));
                return (hub, wheel);
            }).ToArray().Select(x => { var copy = Object.Instantiate(x.wheel.gameObject, x.hub, true); copy.name = x.wheel.name; x.wheel.gameObject.SetActive(false); return x.hub; }).ToArray();
            float deck = model.GetComponentsInChildren<MeshFilter>().SelectMany(f => f.sharedMesh.vertices.Select(p => f.transform.TransformPoint(p))).Where(p => new Vector2(p.x, p.z).magnitude < 0.3f).Max(p => p.y);
            cart.deck = Child("Deck", cart.cart, new Vector3(0, deck, -0.15f));
            // two bamboo poles to the yoke on his neck, and the yoke
            var stick = first.flag.Find("Stick").GetComponent<MeshFilter>().sharedMesh;
            void Pole(Vector3 a, Vector3 b)
            {
                var p = Draw("Pole", cart.cart, stick, MaterialBuilder.Get("flag_stick"));
                p.localPosition = a;
                p.localRotation = Quaternion.FromToRotation(Vector3.up, b - a);
                p.localScale = new Vector3(1.5f, (b - a).magnitude / 2.75f, 1.5f);
                p.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.On;
            }
            foreach (float x in new[] { -0.42f, 0.42f }) Pole(new Vector3(x, deck - 0.08f, 0.9f), new Vector3(x, 1.12f, 3.95f));
            Pole(new Vector3(-0.52f, 1.14f, 3.85f), new Vector3(0.52f, 1.14f, 3.85f));
            Mover Solid(string n, Transform p, Vector3 at, Vector3 size) { Block(n, p, at, size, 0f); return p.Find(n + " solid").gameObject.AddComponent<Mover>(); }
            cart.under = Child("Under Bholu", pull);
            cart.solid = new[] { Solid("Cart", cart.cart, new Vector3(0, 0.8f, 0), new Vector3(1.0f, 1.3f, 2.6f)), Solid("Bholu", cart.under, new Vector3(0, 0.9f, 0.05f), new Vector3(0.75f, 1.4f, 2.3f)) };
            pull.gameObject.SetActive(false);

            var m = root.gameObject.AddComponent<MissionGrandPrix>();
            m.player = player; m.sheru = sheru; m.auto = auto; m.bull = bull; m.cart = cart; m.track = big; m.line = line;
            var cup = root.gameObject.AddComponent<RaceCup>();
            cup.player = player; cup.auto = auto; cup.small = small; cup.big = big; cup.line = line; cup.flags = flags.gameObject; cup.cloths = cloths;
            Vector3 stand = mid - right * 2.2f - dir * 0.3f;
            stand = Ground(stand.x, stand.z);
            cup.spot = Spot("Race cup", root, stand, M.Yaw(-right), "RACE", 1.9f, new Vector3(0, 1.2f, 0.9f));
            Debug.Log($"CAST bull cart: deck at {deck:0.00} m, line at {mid}, cup at {stand}");
        }
    }
}
