using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace Sapuwa.EditorTools
{
    /// <summary>Hens, rooster and basket of mission 14.</summary>
    public static partial class CastBuilder
    {
        static readonly Vector2 BasketAt = new(4.6f, 30.6f);
        static readonly Vector2[] HensAt = { new(0.5f, 27f), new(8.6f, 23.8f), new(-9f, 33f), new(14.5f, 35.5f), new(-15.5f, 28f), new(17.5f, 21f) };

        static Bird MakeBird(string name, string kind, Transform root, Vector3 at, GameObject model, Material skin, float pitch)
        {
            var t = Child(name, root, at);
            var b = t.gameObject.AddComponent<Bird>();
            Transform Part(string n, string mesh, Vector3 p, bool shadow)
            {
                var d = Draw(n, t, Find(model, mesh).GetComponent<MeshFilter>().sharedMesh, skin);
                d.localPosition = p;
                if (shadow) d.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.On;
                return d;
            }
            b.body = Part("Body", kind + "_Body", Vector3.zero, true);
            b.head = Part("Head", kind + "_Head", Vector3.zero, false);
            b.left = Part("Left", "Leg", new Vector3(-0.045f, 0.155f, 0), false);
            b.right = Part("Right", "Leg", new Vector3(0.045f, 0.155f, 0), false);
            b.voice = Sound("Voice", t, new Vector3(0, 0.3f, 0), "hen.wav", 22f, 4f);
            b.voice.pitch = pitch;
            WorldBuilder.CullAt(t.gameObject, 45f);
            return b;
        }

        static void MakeMurgi(Player player, Keeper keeper)
        {
            var root = Child("Murgi", _cast);
            Physics.SyncTransforms();
            var model = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(Art + "Props/Murgi/Murgi.fbx");
            var skin = MaterialBuilder.Get("murgi");
            var m = root.gameObject.AddComponent<MissionMurgi>();
            m.player = player; m.keeper = keeper;
            m.basket = Child("Basket", root, Ground(BasketAt.x, BasketAt.y));
            var dome = Draw("Dome", m.basket, Find(model, "Basket").GetComponent<MeshFilter>().sharedMesh, skin);
            dome.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.On;
            WorldBuilder.CullAt(dome.gameObject, 45f);
            Block("Basket", m.basket, new Vector3(0, 0.4f, 0), new Vector3(1.0f, 0.8f, 1.0f), 0f);
            string[] kinds = { "White", "Brown", "Black" };
            float most = 0f;
            m.hens = HensAt.Select((v, i) =>
            {
                // the nearest place with room around it
                Vector2 at = v;
                for (float d = 0f; d < 5f; d += 0.5f)
                {
                    bool found = false;
                    for (int k = 0; k < 12 && !found; k++)
                    {
                        Vector2 p = v + d * new Vector2(Mathf.Sin(k * Mathf.PI / 6f), Mathf.Cos(k * Mathf.PI / 6f));
                        if (Physics.CheckSphere(Ground(p.x, p.y) + Vector3.up * 1.75f, 1.5f, Layers.SolidMask, QueryTriggerInteraction.Ignore)) continue;
                        at = p; found = true;
                    }
                    if (found) { most = Mathf.Max(most, d); break; }
                }
                return MakeBird("Hen " + (i + 1), kinds[i % 3], root, Ground(at.x, at.y), model, skin, 1f);
            }).ToArray();
            m.cock = MakeBird("Raja", "Cock", root, m.basket.position + Vector3.up * 0.66f, model, skin, 0.65f);

            var counter = keeper.transform.parent;
            Vector3 c = counter.TransformPoint(0, 0, -1.54f);
            m.dada = Clue("Dada lost his hens", root, c.x, c.z, counter.TransformPoint(0, 1.1f, -0.5f), "TALK", 2f, "dada_murgi", 2.2f);
            Vector3 stand = counter.TransformPoint(0, 0, -2.6f);
            m.ring = Ring("Before the shop", root, new Vector2(stand.x, stand.z), 50, "murgi_dada");
            stand = m.basket.position + new Vector3(-0.35f, 0, -1.25f);
            m.pen = Clue("Let them out", root, stand.x, stand.z, m.basket.position + Vector3.up * 0.4f, "HENS", 1.9f, "murgi_pen", 1.2f);
            m.hand = Spot("Grain in his hand", root, Vector3.zero, 0f, "DAANA", 3f, new Vector3(0, 1f, 0.3f));
            m.hand.usable = false;
            m.mark = Child("Nearest hen", root, m.hens[0].transform.position);
            Mark(m.mark, "murgi", 0.9f);

            // a handful of maize
            m.grain = Child("Grain", root);
            var random = new System.Random(6);
            const int N = 46;
            var v_ = new Vector3[N * 4]; var n_ = new Vector3[N * 4]; var uv = new Vector2[N * 4]; var ix = new int[N * 6];
            for (int i = 0; i < N; i++)
            {
                float a = (float)random.NextDouble() * 6.283f, r = 0.55f * Mathf.Sqrt((float)random.NextDouble()), q = (float)random.NextDouble() * 6.283f;
                for (int k = 0; k < 4; k++)
                {
                    v_[4 * i + k] = new Vector3(Mathf.Cos(a) * r + 0.022f * Mathf.Cos(q + k * 1.571f), 0.02f, Mathf.Sin(a) * r + 0.022f * Mathf.Sin(q + k * 1.571f));
                    n_[4 * i + k] = Vector3.up; uv[4 * i + k] = new Vector2(0.625f, 0.375f);
                }
                foreach (var (x, k) in new[] { 0, 2, 1, 0, 3, 2 }.Select((x, k) => (x, k))) ix[6 * i + k] = 4 * i + x;
            }
            Draw("Maize", m.grain, WorldBuilder.Keep(new Mesh { vertices = v_, normals = n_, uv = uv, triangles = ix }, "maize"), skin);
            m.grain.gameObject.SetActive(false);
            Debug.Log($"CAST hens moved by {most:0.0} m at most, basket at {m.basket.position}, ring {m.ring.position}");
        }
    }
}
