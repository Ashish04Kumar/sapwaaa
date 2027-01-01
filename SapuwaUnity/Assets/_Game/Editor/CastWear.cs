using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Sapuwa.EditorTools
{
    /// <summary>
    /// Sapuwa's clothes. They are modelled on his standing body (Tools/blender/wear.py); here every point learns from the
    /// nearest points of his body which bones move it, so cloth bends with neck and chest.
    /// </summary>
    public static partial class CastBuilder
    {
        /// his body as it stands in the first picture of the clip "idle": points in the space of the character
        static (Vector3[] at, BoneWeight[] weight, Matrix4x4[] bind, SkinnedMeshRenderer skin) Standing(Body body, int lod)
        {
            var model = body.animator.gameObject;
            var idle = AssetDatabase.LoadAllAssetsAtPath(Art + "Characters/sapuwa/sapuwa.fbx").OfType<AnimationClip>().First(x => x.name == "idle");
            var was = model.GetComponentsInChildren<Transform>().Select(t => (t, t.localPosition, t.localRotation, t.localScale)).ToArray();
            idle.SampleAnimation(model, 0f);
            var skin = body.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(r => r.name.EndsWith("LOD" + lod));
            var mesh = skin.sharedMesh;
            Matrix4x4 me = body.transform.worldToLocalMatrix;
            var bones = skin.bones.Select(b => me * b.localToWorldMatrix).ToArray();
            var m = bones.Zip(mesh.bindposes, (a, b) => a * b).ToArray();
            var w = mesh.boneWeights;
            var at = mesh.vertices.Select((v, i) => m[w[i].boneIndex0].MultiplyPoint3x4(v) * w[i].weight0 + m[w[i].boneIndex1].MultiplyPoint3x4(v) * w[i].weight1
                + m[w[i].boneIndex2].MultiplyPoint3x4(v) * w[i].weight2 + m[w[i].boneIndex3].MultiplyPoint3x4(v) * w[i].weight3).ToArray();
            var bind = bones.Select(b => b.inverse).ToArray();
            foreach (var (t, lp, lr, ls) in was) { t.SetLocalPositionAndRotation(lp, lr); t.localScale = ls; }
            return (at, w, bind, skin);
        }

        /// one piece as part of his body. rigid: the head alone moves it; beads: every bead moves as a whole
        static Renderer Wearing(Body body, string name, bool rigid, bool beads)
        {
            var (at, weight, bind, skin) = Standing(body, 1);
            var model = Model($"Props/Wear/{name}.fbx", body.transform, false);
            var from = model.GetComponentInChildren<MeshFilter>();
            Matrix4x4 m = body.transform.worldToLocalMatrix * from.transform.localToWorldMatrix;
            var mesh = Object.Instantiate(from.sharedMesh);
            var v = mesh.vertices.Select(m.MultiplyPoint3x4).ToArray();
            mesh.vertices = v;
            mesh.normals = mesh.normals.Select(x => m.MultiplyVector(x).normalized).ToArray();
            mesh.tangents = mesh.tangents.Select(x => { Vector3 t = m.MultiplyVector(x).normalized; return new Vector4(t.x, t.y, t.z, x.w); }).ToArray();
            var names = skin.bones.Select(b => b.name).ToArray();
            int head = System.Array.IndexOf(names, "Head");
            var seek = v;
            if (beads)
            {
                // points at the same place belong together, and so do the corners of a triangle
                var home = Enumerable.Range(0, v.Length).ToArray();
                int Root(int i) { while (home[i] != i) i = home[i] = home[home[i]]; return i; }
                foreach (var g in Enumerable.Range(0, v.Length).GroupBy(i => Vector3Int.RoundToInt(v[i] * 20000f))) foreach (int i in g) home[Root(i)] = Root(g.First());
                var t = mesh.triangles;
                for (int i = 0; i < t.Length; i += 3) { home[Root(t[i + 1])] = Root(t[i]); home[Root(t[i + 2])] = Root(t[i]); }
                var middle = Enumerable.Range(0, v.Length).GroupBy(Root).ToDictionary(g => g.Key, g => g.Aggregate(Vector3.zero, (a, i) => a + v[i]) / g.Count());
                seek = Enumerable.Range(0, v.Length).Select(i => middle[Root(i)]).ToArray();
            }
            var known = new Dictionary<Vector3, BoneWeight>();
            BoneWeight Learn(Vector3 p)
            {
                if (rigid) return new BoneWeight { boneIndex0 = head, weight0 = 1f };
                if (known.TryGetValue(p, out var w)) return w;
                // the mean of the nearest sixteen; arms have no say
                var sum = new Dictionary<int, float>();
                foreach (int i in Enumerable.Range(0, at.Length).OrderBy(i => (at[i] - p).sqrMagnitude).Take(16))
                {
                    float near = 1f / (0.01f + Vector3.Distance(at[i], p));
                    foreach (var (b, k) in new[] { (weight[i].boneIndex0, weight[i].weight0), (weight[i].boneIndex1, weight[i].weight1), (weight[i].boneIndex2, weight[i].weight2), (weight[i].boneIndex3, weight[i].weight3) })
                        if (k > 0f && !IsArm(names[b])) sum[b] = sum.GetValueOrDefault(b) + k * near;
                }
                var best = sum.OrderByDescending(x => x.Value).Take(4).ToArray();
                if (best.Length == 0) return known[p] = new BoneWeight { boneIndex0 = System.Array.IndexOf(names, "spine_03"), weight0 = 1f };
                float all = best.Sum(x => x.Value);
                (int, float) Of(int i) => i < best.Length ? (best[i].Key, best[i].Value / all) : (0, 0f);
                var r = new BoneWeight();
                (r.boneIndex0, r.weight0) = Of(0); (r.boneIndex1, r.weight1) = Of(1); (r.boneIndex2, r.weight2) = Of(2); (r.boneIndex3, r.weight3) = Of(3);
                return known[p] = r;
            }
            mesh.boneWeights = seek.Select(Learn).ToArray();
            mesh.bindposes = bind;
            mesh.RecalculateBounds();
            var s = Child("Wear " + name, skin.transform.parent).gameObject.AddComponent<SkinnedMeshRenderer>();
            AssetDatabase.DeleteAsset(Gen + "wear_" + name.ToLowerInvariant() + ".asset");      // copied over the old one, a skinned mesh kept half of its old triangles
            s.sharedMesh = WorldBuilder.Keep(mesh, "wear_" + name.ToLowerInvariant());
            s.bones = skin.bones; s.rootBone = skin.rootBone;
            s.localBounds = skin.localBounds;
            s.sharedMaterials = from.GetComponent<Renderer>().sharedMaterials;
            s.quality = skin.quality;
            Light(s);
            s.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            Object.DestroyImmediate(model);
            s.enabled = false;
            return s;
        }

        static void MakeWear(Player player)
        {
            var body = player.hero.body;
            var bed = Child("x", _cast); At(bed, "charpai");
            // at the southern end of the string bed: at the other one it would close the way between bed and sacks
            float end = bed.right.z > 0f ? -1f : 1f;
            Vector3 at = bed.TransformPoint(end * 1.62f, 0, 0.05f);
            var root = Child("Trunk", _cast);
            root.SetPositionAndRotation(OnGround(at), bed.rotation);
            Object.DestroyImmediate(bed.gameObject);
            var model = Model("Props/Mela/Trunk.fbx", root, false);
            WorldBuilder.CullAt(model, 45f);
            Block("Trunk", root, new Vector3(0, 0.22f, 0), new Vector3(0.9f, 0.44f, 0.52f), 0f);
            var w = root.gameObject.AddComponent<Wardrobe>();
            w.player = player;
            w.lid = Find(model, "Lid");
            w.spot = Spot("Spot", root, new Vector3(0, 0, -0.78f), 0f, "OPEN", 1.5f, new Vector3(0, 0.4f, 0.78f));
            w.creak = Sound("Creak", root, Vector3.up * 0.4f, "pump_up.wav", 20f);
            w.coins = Sound("Coins", root, Vector3.up * 0.4f, "coins.wav", 20f);
            w.nose = body.GetComponentsInChildren<Transform>(true).First(t => t.name == "Glasses place");
            var glasses = Model("Props/Glasses/Glasses.fbx", w.nose.parent, false);
            glasses.name = "Wear Chashma";
            glasses.transform.SetPositionAndRotation(w.nose.position + w.nose.rotation * new Vector3(0, 0.006f, 0.024f), w.nose.rotation);      // before his brows, too
            glasses.transform.localScale = w.nose.localScale;
            var eyes = glasses.GetComponentsInChildren<Renderer>();
            foreach (var r in eyes) r.enabled = false;
            w.pieces = new[]
            {
                new Wardrobe.Piece { id = "topi", parts = new[] { Wearing(body, "Topi", true, false) } },
                new Wardrobe.Piece { id = "pagdi", parts = new[] { Wearing(body, "Pagdi", true, false) } },
                new Wardrobe.Piece { id = "chashma", parts = eyes },
                new Wardrobe.Piece { id = "gamchha", parts = new[] { Wearing(body, "Gamchha", false, false) } },
                new Wardrobe.Piece { id = "maala", parts = new[] { Wearing(body, "Maala", false, true) } },
                new Wardrobe.Piece { id = "sona", parts = new[] { Wearing(body, "Sona", false, true) } },
            };
            body.skins = body.skins.Concat(w.pieces.SelectMany(p => p.parts)).ToArray();      // hidden with him when the camera is too near
            Debug.Log($"CAST trunk at {root.position}, looks {root.eulerAngles.y:0}; clothes {string.Join(", ", w.pieces.Select(p => p.id + " " + p.parts.Sum(Triangles)))} triangles");
        }

        /// writes the standing body for wear.py; only needed after a new model of Sapuwa
        public static void WriteDummy()
        {
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/Village.unity");
            var body = Object.FindAnyObjectByType<Hero>().body;
            var (at, weight, bind, skin) = Standing(body, 0);
            var arm = new HashSet<int>(skin.bones.Select((b, i) => (b.name, i)).Where(x => IsArm(x.name)).Select(x => x.i));
            bool Arm(int i) => (arm.Contains(weight[i].boneIndex0) ? weight[i].weight0 : 0f) + (arm.Contains(weight[i].boneIndex1) ? weight[i].weight1 : 0f) > 0.6f;
            var s = new StringBuilder();
            foreach (var n in new[] { "Head", "neck_01", "neck_02", "spine_03", "eye_l", "eye_r" }) { var m = bind[System.Array.FindIndex(skin.bones, b => b.name == n)].inverse; Vector3 p = m.GetPosition(); s.AppendLine($"# {n} {p.x:0.####} {p.y:0.####} {p.z:0.####}"); }
            foreach (var v in at) s.AppendLine($"v {v.x:0.#####} {v.y:0.#####} {v.z:0.#####}");
            for (int k = 0; k < skin.sharedMesh.subMeshCount; k++)
            {
                var t = skin.sharedMesh.GetTriangles(k);
                foreach (bool arms in new[] { false, true })
                {
                    s.AppendLine("usemtl " + (arms ? "arm" : skin.sharedMaterials[k].name));
                    for (int i = 0; i < t.Length; i += 3) if (Arm(t[i]) == arms) s.AppendLine($"f {t[i] + 1} {t[i + 1] + 1} {t[i + 2] + 1}");
                }
            }
            File.WriteAllText("../handover/work/sapuwa_stands.obj", s.ToString());
        }

        static bool IsArm(string bone) => new[] { "upperarm", "lowerarm", "hand", "thumb", "index", "middle", "ring", "pinky" }.Any(bone.StartsWith);
    }
}
