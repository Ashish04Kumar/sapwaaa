using System;
using System.Collections.Generic;
using UnityEngine;

namespace Sapuwa
{
    /// <summary>
    /// The skeleton of a character: finds bones by name, knows how each one rests, and lets code add to what the clip does.
    /// Before the Animator runs, everything added in the last frame is taken away again, so nothing can pile up.
    /// </summary>
    public class Body : MonoBehaviour
    {
        [Serializable] public struct Rest { public string name; public Transform bone; public Quaternion local, parent; }   // parent: its rest turn, seen from the character

        public Animator animator;
        public Rest[] bones;                       // filled by the editor (CastBuilder)
        public Renderer[] skins;

        readonly Dictionary<string, int> _index = new();
        readonly List<Transform> _touched = new();
        readonly List<Vector3> _pos = new();
        readonly List<Quaternion> _rot = new();
        readonly Dictionary<string, float> _lengths = new();
        readonly HashSet<string> _loops = new();
        bool _kept;
        string _clip;

        void Awake() => Learn();

        internal void Learn()
        {
            for (int i = 0; i < bones.Length; i++) _index[bones[i].name] = i;
            foreach (var c in animator.runtimeAnimatorController.animationClips)
            {
                _lengths[c.name] = c.length;
                if (c.isLooping) _loops.Add(c.name);
            }
        }

        public int Index(string bone) => _index.TryGetValue(bone, out int i) ? i : throw new ArgumentException("bone missing: " + bone);
        public Transform Bone(string bone) => bones[Index(bone)].bone;

        /// code is going to move this bone
        public Transform Touch(string bone)
        {
            var t = Bone(bone);
            if (!_touched.Contains(t)) { _touched.Add(t); _pos.Add(t.localPosition); _rot.Add(t.localRotation); }
            return t;
        }

        void Update()
        {
            if (!_kept) return;
            for (int i = 0; i < _touched.Count; i++) _touched[i].SetLocalPositionAndRotation(_pos[i], _rot[i]);
        }

        /// remember the clip's own pose, before anything is added to it
        public void Keep()
        {
            for (int i = 0; i < _touched.Count; i++) { _touched[i].GetLocalPositionAndRotation(out var p, out var r); _pos[i] = p; _rot[i] = r; }
            _kept = true;
        }

        /// a turn given as seen from the character (x = nod, y = look aside, z = tilt to his side)
        public static Quaternion Turn(float nod, float aside, float tilt) =>
            Quaternion.AngleAxis(-aside, Vector3.up) * Quaternion.AngleAxis(tilt, Vector3.forward) * Quaternion.AngleAxis(nod, Vector3.right);

        public static Quaternion Turn(float nod, float aside, float tilt, float part) => Turn(nod * part, aside * part, tilt * part);

        /// adds a turn to whatever the clip does
        public void Add(int bone, Quaternion turn)
        {
            ref var b = ref bones[bone];
            b.bone.localRotation = Quaternion.Inverse(b.parent) * turn * b.parent * b.bone.localRotation;
        }

        /// puts the bone this far from its rest, whatever the clip does
        public void FromRest(int bone, Quaternion turn)
        {
            ref var b = ref bones[bone];
            b.bone.localRotation = Quaternion.Inverse(b.parent) * turn * b.parent * b.local;
        }

        /// moves the bone this many metres, as seen from the character while its parent rests
        public void Shift(int bone, Vector3 metres)
        {
            ref var b = ref bones[bone];
            b.bone.position += b.bone.parent.rotation * Quaternion.Inverse(b.parent) * metres;
        }

        // --- clips ----------------------------------------------------------------------------------

        public bool Has(string clip) => _lengths.ContainsKey(clip);
        public bool Loops(string clip) => _loops.Contains(clip);
        public float Length(string clip) => _lengths[clip];
        public float Pace { get => animator.speed; set => animator.speed = value; }
        /// 0 to 1, how far the clip is
        public float Part { get { var s = animator.IsInTransition(0) ? animator.GetNextAnimatorStateInfo(0) : animator.GetCurrentAnimatorStateInfo(0); return Mathf.Repeat(s.normalizedTime, 1f); } }

        public void Play(string clip, float blend, float part = 0f)
        {
            // a clip that already runs and loops just goes on
            if (clip == _clip && Loops(clip) && part <= 0f) return;
            _clip = clip;
            if (blend <= 0f) animator.Play(clip, 0, part);
            else animator.CrossFadeInFixedTime(clip, blend, 0, part * Length(clip));
        }
    }
}
