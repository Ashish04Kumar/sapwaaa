using System.Linq;
using UnityEngine;

namespace Sapuwa.EditorTools
{
    /// <summary>The small market in the east of the village: stalls, gate, fences, a cart for Sheru, and what mission 8 needs.</summary>
    public static partial class CastBuilder
    {
        static void MakeBazaar(Player player, Sheru sheru, Bull bull, Keeper keeper, HandPump pump)
        {
            Vector3 mid = Ground(Layout.Market.x, Layout.Market.z);
            var root = Child("Bazaar", _cast, mid);
            Vector3 On(float x, float z) => Ground(mid.x + x, mid.z + z);          // seen from the middle of the market
            var stalls = Model("Props/Bazaar/Bazaar.fbx", root, false).transform;
            var goods = Model("Props/Bazaar/Bazaar_Goods.fbx", root, false).transform;
            var parts = stalls.Cast<Transform>().Concat(goods.Cast<Transform>()).ToArray();
            // measured before anything solid stands there
            foreach (var (t, y) in parts.Select(t => (t, t.name == "Flags" ? mid.y : Ground(t.position.x, t.position.z).y)).ToArray()) t.position = new Vector3(t.position.x, y, t.position.z);
            Vector3 stand = On(7.35f, 0f), beside = On(5.2f, 0.75f), talk = On(4.9f, -0.5f), gateIn = On(-6.6f, 0.575f), gateOut = On(-8.7f, 0.575f);
            var extra = new[] { ("Jute_Sack", -5.95f, 3.3f, 20f), ("Jute_Sack", -6.1f, -3.2f, 75f), ("Jute_Sack", 1.98f, 3.5f, 130f), ("Matka", 2.35f, -3.6f, 0f), ("Matka", 2.02f, -3.25f, 90f), ("Matka", 5.9f, -2.75f, 40f) }
                .Select(e => (e.Item1, On(e.Item2, e.Item3), e.Item4)).ToArray();

            foreach (var t in parts)
            {
                WorldBuilder.CullAt(t.gameObject, t.name.StartsWith("Goods") ? 38f : t.name.StartsWith("Stall") || t.name == "Gate" ? 80f : 50f);
                if (!t.name.StartsWith("Stall")) continue;
                // the front looks to the middle: tables stop people, so do the poles before them
                float front = t.localPosition.z > 0f ? -1f : 1f;
                Block(t.name, root, t.localPosition + new Vector3(0, 0.75f, -front * 0.12f), new Vector3(2.72f, 1.5f, 1.65f), 0f);
                foreach (float x in new[] { -1.38f, 1.38f }) Post(root, t.localPosition + new Vector3(x, 0, front * 0.95f), 0.05f, 2.2f);
            }
            foreach (float z in new[] { -2.3f, 2.3f }) Post(root, new Vector3(-7.6f, 0, z), 0.08f, 3f);
            foreach (float z in new[] { -1.15f, 0f, 1.15f }) Post(root, new Vector3(-7.6f, 0, z), 0.07f, 1.2f);
            foreach (float s in new[] { 1f, -1f })
                foreach (var (a, b) in new[] { (new Vector2(-7.6f, 2.3f), new Vector2(-5.65f, 4.3f)), (new Vector2(-2.95f, 4.3f), new Vector2(-1.35f, 4.3f)), (new Vector2(1.35f, 4.3f), new Vector2(2.95f, 4.3f)), (new Vector2(5.65f, 4.3f), new Vector2(7.7f, 1.55f)) })
                {
                    Vector2 m = (a + b) / 2f, d = b - a;
                    Block("Fence", root, new Vector3(m.x, 0.6f, m.y * s), new Vector3(0.12f, 1.2f, d.magnitude), Mathf.Atan2(d.x, d.y * s) * Mathf.Rad2Deg);
                }
            foreach (var (what, at, yaw) in extra)
            {
                var t = Model($"Props/{what}/{what}.fbx", root, false).transform;
                t.SetPositionAndRotation(at, M.Yaw(yaw));
                WorldBuilder.CullAt(t.gameObject, 35f);
                Post(root, root.InverseTransformPoint(at), 0.24f, 0.9f);
            }
            Vector3 shelf = stalls.Find("Stall_Matka").position;
            for (int i = 0; i < 6; i++)                                              // pots for sale; the board under them is 20 cm high
            {
                var t = Model("Props/Matka/Matka.fbx", root, false).transform;
                t.SetPositionAndRotation(shelf + new Vector3(-0.9f + i * 0.36f, 0.2f, i % 2 == 0 ? -0.02f : -0.34f), M.Yaw(i * 67f));
                t.localScale = Vector3.one * (i % 3 == 1 ? 0.82f : 0.72f);
                WorldBuilder.CullAt(t.gameObject, 35f);
            }

            // the cart, across the far end
            var cart = Model("Props/Thela/Thela.fbx", root, false).transform;
            cart.SetPositionAndRotation(stand, M.Yaw(90f));
            WorldBuilder.CullAt(cart.gameObject, 55f);
            float deck = cart.GetComponentsInChildren<MeshFilter>().SelectMany(f => f.sharedMesh.vertices.Select(v => f.transform.TransformPoint(v))).Where(v => M.FlatDistance(v, stand) < 0.3f).Max(v => v.y);
            var size = cart.GetComponentsInChildren<Renderer>().Select(r => r.bounds).Aggregate((a, b) => { a.Encapsulate(b); return a; });
            Block("Cart", root, root.InverseTransformPoint(new Vector3(size.center.x, mid.y + 0.7f, size.center.z)), new Vector3(size.size.x, 1.4f, size.size.z), 0f);

            var b_ = root.gameObject.AddComponent<MissionBazaar>();
            b_.player = player; b_.sheru = sheru; b_.bull = bull; b_.keeper = keeper; b_.pump = pump;
            var counter = keeper.transform.parent;
            Vector3 c = counter.TransformPoint(0, 0, -1.54f);
            b_.dada = Clue("Dada calls", root, c.x, c.z, counter.TransformPoint(0, 1.1f, -0.5f), "TALK", 2f, "haat_dada", 2.2f);
            b_.shoo = Spot("Shoo", bull.transform, new Vector3(0, 0, 0.1f), 0f, "SHOO", 2.7f, new Vector3(0, 1f, 0f));
            b_.shoo.usable = false;
            b_.stand = Child("Sheru stands", root); b_.stand.SetPositionAndRotation(new Vector3(stand.x, deck, stand.z), M.Yaw(-90f));
            b_.down = Child("Sheru lands", root); b_.down.SetPositionAndRotation(beside, M.Yaw(-90f));
            b_.cart = Clue("Talk to Sheru on the cart", root, talk.x, talk.z, b_.stand.position + Vector3.up * 0.9f, "TALK", 2.6f, "haat_cart", 3f);
            b_.inside = Child("Inside the gate", root); b_.inside.position = gateIn;
            b_.outside = Child("Outside the gate", root); b_.outside.position = gateOut;
            var gate = Child("Market", root); gate.position = On(-5.5f, 0f);
            Mark(gate, "haat", 2.2f);
            // Bholu at the four stalls: tomatoes, oranges, melons, chillies
            Transform Eats(string n, float x, float z) { var t = Child(n, root); t.SetPositionAndRotation(On(x, z), M.Yaw(z > 0f ? 0f : 180f)); return t; }
            b_.eats = new[] { Eats("Eats tomatoes", -4.55f, EatZ), Eats("Eats oranges", 0.35f, -EatZ), Eats("Eats melons", 4.1f, EatZ), Eats("Eats chillies", -4.03f, -EatZ) };
            b_.goods = new[] { "Goods_Sabzi", "Goods_Santra", "Goods_Tarbooz", "Goods_Masala" }.Select(n => Find(goods.gameObject, n).GetComponent<MeshFilter>()).ToArray();
            // from the gate up the lane to the pump; his nose ends where the bucket stands
            Vector3 bucket = pump.bucket.transform.position;
            float way = DrinkYaw;
            Vector3 drinks = bucket - M.Yaw(way) * Bull.NoseDown;
            b_.toPump = new[] { new Vector3(2.4f, 0, -3.2f), new Vector3(0.9f, 0, 2.5f), drinks }.Select((v, i) => { var t = Child("Way " + i, root); t.SetPositionAndRotation(Ground(v.x, v.z), M.Yaw(way)); return t; }).ToArray();
            b_.munch = Sound("Munch", bull.transform, new Vector3(0, 0.8f, 1.2f), "munch.wav", 30f, loop: true);
            Debug.Log($"CAST market: {parts.Sum(t => t.GetComponentsInChildren<Renderer>().Sum(Triangles))} triangles, deck of the cart {deck - mid.y:0.00} m, Bholu drinks at {drinks}");
        }
        const float EatZ = 1.55f, DrinkYaw = -60f;

        static void Block(string n, Transform p, Vector3 at, Vector3 size, float yaw)
        {
            var t = Child(n + " solid", p, at, yaw);
            t.gameObject.layer = Layers.Solid;
            t.gameObject.AddComponent<BoxCollider>().size = size;
        }

        static void Post(Transform p, Vector3 at, float r, float high)
        {
            var t = Child("Post solid", p, at + Vector3.up * high / 2f);
            t.gameObject.layer = Layers.Solid;
            var c = t.gameObject.AddComponent<CapsuleCollider>();
            c.radius = r; c.height = high;
        }
    }
}
