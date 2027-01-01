using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Sapuwa.EditorTools
{
    /// <summary>One character learns a motion of another one. Both have the same bones, but not the same arms and legs.</summary>
    public static partial class CastBuilder
    {
        static readonly (string from, string to)[] Limbs = new[] { "_l", "_r" }.SelectMany(s => new[] { ("thigh" + s, "calf" + s), ("calf" + s, "foot" + s), ("upperarm" + s, "lowerarm" + s), ("lowerarm" + s, "hand" + s) }).ToArray();

        static void Borrow(Body who, Body like, string clip)
        {
            const int Fps = 20;                                       // a dance is soft enough for that
            var source = like.animator.runtimeAnimatorController.animationClips.First(c => c.name == clip);
            var o = Object.Instantiate(like.gameObject);              // the one in the scene stays as it is
            o.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var model = o.GetComponent<Body>();
            Dictionary<string, Body.Rest> A = model.bones.GroupBy(b => b.name).ToDictionary(g => g.Key, g => g.First()), B = who.bones.GroupBy(b => b.name).ToDictionary(g => g.Key, g => g.First());
            Quaternion Rest(Body.Rest r) => r.parent * r.local;
            // where the joints are while both stand as they were made
            Dictionary<string, Vector3> Joints(Body body)
            {
                var at = new Dictionary<string, Vector3>();
                Matrix4x4 inv = body.transform.worldToLocalMatrix;
                foreach (var s in body.skins.OfType<SkinnedMeshRenderer>())
                {
                    var bind = s.sharedMesh.bindposes;
                    for (int i = 0; i < bind.Length; i++) if (s.bones[i]) at[s.bones[i].name] = (inv * s.transform.localToWorldMatrix * bind[i].inverse).GetPosition();
                }
                return at;
            }
            Dictionary<string, Vector3> ja = Joints(model), jb = Joints(who);
            // his limb points another way at rest: first along the limb of the other one
            var along = Limbs.Where(l => ja.ContainsKey(l.from) && ja.ContainsKey(l.to)).ToDictionary(l => l.from, l => Quaternion.FromToRotation(jb[l.to] - jb[l.from], ja[l.to] - ja[l.from]));
            float size = (jb["thigh_l"].y - jb["foot_l"].y) / (ja["thigh_l"].y - ja["foot_l"].y);
            var order = who.bones.Where(b => A.ContainsKey(b.name) && b.name is not ("jaw" or "glasses" or "eye_l" or "eye_r")).ToArray();
            int n = Mathf.CeilToInt(source.length * Fps);
            var turn = order.ToDictionary(b => b.name, _ => new Quaternion[n + 1]);
            var hips = new Vector3[n + 1];
            var pelvis = B["pelvis"].bone;
            var above = pelvis.parent;
            for (int f = 0; f <= n; f++)
            {
                source.SampleAnimation(model.animator.gameObject, f == n ? 0f : f * source.length / n);      // a loop ends as it began
                var now = new Dictionary<string, Quaternion>();
                foreach (var b in order)
                {
                    Quaternion d = A[b.name].bone.rotation * Quaternion.Inverse(Rest(A[b.name]));
                    Quaternion w = d * (along.TryGetValue(b.name, out var fix) ? fix : Quaternion.identity) * Rest(b);
                    now[b.name] = w;
                    Quaternion p = now.TryGetValue(b.bone.parent.name, out var up) ? up : b.parent;
                    Quaternion q = Quaternion.Inverse(p) * w;
                    if (f > 0 && Quaternion.Dot(q, turn[b.name][f - 1]) < 0f) q = new Quaternion(-q.x, -q.y, -q.z, -q.w);
                    turn[b.name][f] = q;
                }
                Vector3 at = jb["pelvis"] + (A["pelvis"].bone.position - ja["pelvis"]) * size;
                hips[f] = above.InverseTransformPoint(who.transform.TransformPoint(at));
            }
            var c = new AnimationClip { name = clip, frameRate = Fps };
            string Path(Transform t) => AnimationUtility.CalculateTransformPath(t, who.animator.transform);
            void Curve(Transform t, string what, System.Func<int, float> v) => c.SetCurve(Path(t), typeof(Transform), what, new AnimationCurve(Enumerable.Range(0, n + 1).Select(f => new Keyframe(f * source.length / n, v(f))).ToArray()));
            foreach (var b in order)
            {
                var q = turn[b.name];
                Curve(b.bone, "localRotation.x", f => q[f].x); Curve(b.bone, "localRotation.y", f => q[f].y); Curve(b.bone, "localRotation.z", f => q[f].z); Curve(b.bone, "localRotation.w", f => q[f].w);
            }
            Curve(pelvis, "localPosition.x", f => hips[f].x); Curve(pelvis, "localPosition.y", f => hips[f].y); Curve(pelvis, "localPosition.z", f => hips[f].z);
            c.EnsureQuaternionContinuity();
            var set = AnimationUtility.GetAnimationClipSettings(c); set.loopTime = true; AnimationUtility.SetAnimationClipSettings(c, set);
            Object.DestroyImmediate(o);
            string dir = Gen + who.name;
            System.IO.Directory.CreateDirectory(dir);
            c = Save(c, $"{dir}/{clip}.anim");
            var control = (AnimatorController)who.animator.runtimeAnimatorController;
            var state = control.layers[0].stateMachine.AddState(clip);
            state.motion = c; state.writeDefaultValues = false;
            EditorUtility.SetDirty(control);
            Debug.Log($"CAST {who.name} learnt {clip}: {source.length:0.0} s, {order.Length} bones, legs times {size:0.00}");
        }
    }
}
