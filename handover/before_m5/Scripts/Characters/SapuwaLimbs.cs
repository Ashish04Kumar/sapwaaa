using UnityEngine;

namespace Sapuwa
{
    /// <summary>
    /// Puts the hands on something, keeps the feet on the ground when the body is lifted, and bends the back.
    /// Runs after the clip and before the face.
    /// </summary>
    public class SapuwaLimbs
    {
        static readonly Vector3 CarryAt = new(0.36f, 0.79f, 0.06f);       // in his own space
        static readonly Vector3 HoldAt = new(0.185f, 0.93f, 0.27f);

        public Vector3 handAt, handLAt;           // world places for the right and the left wrist
        public float hand, handL;                 // how much: 0 = the clip, 1 = on the spot
        public float hold;                        // 1 = both hands carry something in front of the belly
        public float carry;                       // 1 = something hangs from the right hand, beside the leg
        public float grip, gripR;                 // 1 = both hands closed; the right hand alone
        public float feetDown;                    // metres the feet reach below where the clip puts them (less than 0: knees bent)
        public float bend;                        // degrees forward
        public float miss, missL;                 // how far a wrist stayed away from its goal, metres

        readonly Transform _root;
        readonly Transform[] _spine;
        readonly Transform _armR, _foreR, _handR, _armL, _foreL, _handL, _thighL, _calfL, _footL, _thighR, _calfR, _footR;
        readonly Transform[] _fingers;
        readonly Quaternion[] _fist;
        readonly bool[] _right;

        public SapuwaLimbs(Body b, Transform root, string[] fingers, Quaternion[] fist)
        {
            _root = root;
            _spine = new[] { b.Touch("spine_01"), b.Touch("spine_02"), b.Touch("spine_03") };
            _armR = b.Touch("upperarm_r"); _foreR = b.Touch("lowerarm_r"); _handR = b.Touch("hand_r");
            _armL = b.Touch("upperarm_l"); _foreL = b.Touch("lowerarm_l"); _handL = b.Touch("hand_l");
            _thighL = b.Touch("thigh_l"); _calfL = b.Touch("calf_l"); _footL = b.Touch("foot_l");
            _thighR = b.Touch("thigh_r"); _calfR = b.Touch("calf_r"); _footR = b.Touch("foot_r");
            _fingers = new Transform[fingers.Length];
            _right = new bool[fingers.Length];
            for (int i = 0; i < fingers.Length; i++) { _fingers[i] = b.Touch(fingers[i]); _right[i] = fingers[i].EndsWith("_r"); }
            _fist = fist;
        }

        public void Pose()
        {
            if (Mathf.Abs(bend) > 0.05f)
            {
                var turn = Quaternion.AngleAxis(bend / 3f, _root.right);
                foreach (var s in _spine) s.rotation = turn * s.rotation;
            }
            if (Mathf.Abs(feetDown) > 0.001f)
            {
                Vector3 drop = Vector3.down * feetDown;
                Reach(_thighL, _calfL, _footL, _footL.position + drop, 1f);
                Reach(_thighR, _calfR, _footR, _footR.position + drop, 1f);
            }
            if (grip > 0.001f || gripR > 0.001f)
                for (int i = 0; i < _fingers.Length; i++)
                {
                    float much = Mathf.Max(grip, _right[i] ? gripR : 0f);
                    if (much > 0.001f) _fingers[i].localRotation = Quaternion.Slerp(_fingers[i].localRotation, _fist[i], much);
                }
            if (handL > 0.001f || hold > 0.001f)
            {
                Vector3 left = Vector3.Lerp(handLAt, _root.TransformPoint(new Vector3(-HoldAt.x, HoldAt.y, HoldAt.z)), hold);
                Reach(_armL, _foreL, _handL, left, Mathf.Max(handL, hold));
                missL = Vector3.Distance(_handL.position, left);
            }
            if (hand > 0.001f || carry > 0.001f || hold > 0.001f)
            {
                Vector3 goal = Vector3.Lerp(Vector3.Lerp(handAt, _root.TransformPoint(CarryAt), carry), _root.TransformPoint(HoldAt), hold);
                Reach(_armR, _foreR, _handR, goal, Mathf.Max(Mathf.Max(hand, carry), hold));
                miss = Vector3.Distance(_handR.position, goal);
            }
        }

        /// two bones and a target: the elbow or knee keeps the side it is on
        internal static void Reach(Transform up, Transform low, Transform end, Vector3 target, float much)
        {
            Vector3 a = up.position, b = low.position, c = end.position;
            Quaternion keep = end.rotation;
            float l1 = Vector3.Distance(a, b), l2 = Vector3.Distance(b, c);
            Vector3 goal = Vector3.Lerp(c, target, much);
            float d = Mathf.Clamp(Vector3.Distance(a, goal), Mathf.Abs(l1 - l2) + 0.01f, l1 + l2 - 0.002f);
            Vector3 dir = (goal - a).normalized;
            Vector3 side = (b - a) - dir * Vector3.Dot(dir, b - a);
            if (side.magnitude < 0.001f) side = Vector3.Cross(dir, Vector3.right);
            float along = (l1 * l1 + d * d - l2 * l2) / (2f * d);
            Vector3 joint = a + dir * along + side.normalized * Mathf.Sqrt(Mathf.Max(l1 * l1 - along * along, 0f));
            up.rotation = Quaternion.FromToRotation(b - a, joint - a) * up.rotation;
            low.rotation = Quaternion.FromToRotation(end.position - low.position, a + dir * d - low.position) * low.rotation;
            end.rotation = keep;
        }
    }
}
