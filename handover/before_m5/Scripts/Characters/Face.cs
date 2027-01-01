using System;
using System.Collections.Generic;
using UnityEngine;

namespace Sapuwa
{
    /// <summary>
    /// Head, jaw, eyes and face shapes of Sapuwa and Sheru, added on top of whatever the body is doing. Angles are in
    /// degrees. The same rules and numbers as in the two approved face tests.
    /// </summary>
    public class Face
    {
        /// what one head has of its own
        public class Kind
        {
            public float restJaw, speakJaw;       // degrees that close the mouth; how far it opens for the loudest sound
            public float neck1, neck2, head;      // how a turn of the head is shared out
            internal Dictionary<string, float[]> looks;
        }

        // everything a look can set; also the order of the arrays
        enum K
        {
            Smile, SmileL, SmileR, Frown, FrownL, FrownR, BrowUp, BrowUpL, BrowUpR, BrowAngry, BrowAngryL, BrowAngryR, BrowSad, BrowSadL, BrowSadR,
            Sneer, Narrow, Wide, Pout, squint, squintL, squintR, blink, wide, lidangry, lidsad, jaw, jawside, tongue, pupil,
            roll, pitch, yaw, neckfwd, shrug, gx, gy, cross, EarsBack, EarsUp, glasses, Count
        }

        /// the model was made with an open mouth
        public static readonly Kind Sapuwa = new()
        {
            restJaw = -26f, speakJaw = 21f, neck1 = 0.38f, neck2 = 0.30f, head = 0.45f, looks = new()
            {
                { "neutral", L() },
                { "grin", L((K.Smile, 1.5f), (K.squint, 0.75f), (K.jaw, 15), (K.BrowUp, 1.1f), (K.Wide, 0.7f), (K.roll, 6), (K.pitch, -7), (K.gy, 10), (K.pupil, 0.45f)) },
                { "smug", L((K.SmileL, 1.4f), (K.SmileR, 0.2f), (K.BrowUpL, 1.3f), (K.BrowAngryR, 0.8f), (K.blink, 0.40f), (K.squint, 0.4f), (K.roll, -9), (K.pitch, -9), (K.yaw, -6), (K.gx, 14), (K.gy, 4)) },
                { "shocked", L((K.wide, 1.2f), (K.BrowUp, 1.5f), (K.jaw, 33), (K.tongue, 0.35f), (K.pupil, -1), (K.pitch, -9), (K.shrug, 9), (K.Narrow, 0.5f)) },
                { "angry", L((K.BrowAngry, 1.5f), (K.lidangry, 0.85f), (K.squint, 0.7f), (K.Sneer, 1.4f), (K.Frown, 1.5f), (K.jaw, 12), (K.pitch, 1), (K.neckfwd, 8), (K.gy, 7), (K.pupil, -0.30f)) },
                { "sad", L((K.BrowSad, 1.6f), (K.lidsad, 1), (K.Frown, 1.6f), (K.Pout, 1.2f), (K.pitch, 6), (K.roll, 9), (K.gy, 9), (K.pupil, 1), (K.shrug, -5), (K.jaw, 1)) },
                { "scared", L((K.wide, 0.75f), (K.BrowSad, 1.4f), (K.Frown, 1.3f), (K.Wide, 1.1f), (K.jaw, 11), (K.pupil, -0.8f), (K.neckfwd, -8), (K.shrug, 12), (K.gx, -12)) },
                { "laugh", L((K.blink, 1), (K.Smile, 1.3f), (K.BrowUp, 1), (K.jaw, 33), (K.tongue, 1), (K.pitch, -14), (K.roll, 4), (K.shrug, 6)) },
            },
        };

        /// glasses = 1: they slide down his nose and he looks over them
        public static readonly Kind Sheru = new()
        {
            restJaw = 0f, speakJaw = 19f, neck1 = 0.25f, neck2 = 0.30f, head = 0.50f, looks = new()
            {
                { "neutral", L() },
                { "grin", L((K.Smile, 1.4f), (K.squint, 0.6f), (K.jaw, 9), (K.BrowUp, 0.9f), (K.Wide, 0.6f), (K.roll, 6), (K.pitch, -6), (K.EarsUp, 0.6f)) },
                { "smug", L((K.SmileL, 1.4f), (K.SmileR, 0.1f), (K.BrowUpL, 1.4f), (K.BrowAngryR, 0.9f), (K.squint, 0.5f), (K.blink, 0.25f), (K.roll, -8), (K.pitch, -9), (K.yaw, -6), (K.gx, 12)) },
                { "peer", L((K.glasses, 1), (K.BrowUpL, 1.2f), (K.BrowUpR, 0.2f), (K.pitch, 9), (K.gy, -10), (K.SmileR, 0.8f), (K.squint, 0.1f)) },
                { "shocked", L((K.wide, 1.1f), (K.BrowUp, 1.6f), (K.jaw, 24), (K.pupil, -1), (K.pitch, -6), (K.shrug, 8), (K.Narrow, 0.4f), (K.EarsUp, 1.2f), (K.glasses, 1)) },
                { "angry", L((K.BrowAngry, 1.6f), (K.lidangry, 0.8f), (K.squint, 0.6f), (K.Sneer, 1.6f), (K.Frown, 1), (K.jaw, 8), (K.neckfwd, 8), (K.EarsBack, 1.1f), (K.pupil, -0.3f)) },
                { "sad", L((K.BrowSad, 1.7f), (K.lidsad, 0.9f), (K.Frown, 1.5f), (K.Pout, 1.2f), (K.pitch, 7), (K.roll, 7), (K.EarsBack, 0.7f), (K.pupil, 0.6f), (K.glasses, 1), (K.gy, 5)) },
                { "scared", L((K.wide, 0.8f), (K.BrowSad, 1.5f), (K.Frown, 1.2f), (K.Wide, 0.9f), (K.jaw, 9), (K.pupil, -0.8f), (K.neckfwd, -8), (K.shrug, 11), (K.EarsBack, 1), (K.glasses, 1)) },
                { "laugh", L((K.blink, 1), (K.Smile, 1.3f), (K.BrowUp, 1), (K.jaw, 23), (K.pitch, -12), (K.shrug, 6), (K.EarsBack, 0.4f)) },
            },
        };

        static float[] L(params (K k, float v)[] set)
        {
            var a = new float[(int)K.Count];
            foreach (var (k, v) in set) a[(int)k] = v;
            return a;
        }

        // the shapes of the model that this face drives
        static readonly string[] Shapes =
        {
            "Half_L", "Half_R", "Blink_L", "Blink_R", "Wide_L", "Wide_R", "Squint_L", "Squint_R", "LidAngry_L", "LidAngry_R", "LidSad_L", "LidSad_R",
            "Smile_L", "Smile_R", "Frown_L", "Frown_R", "BrowUp_L", "BrowUp_R", "BrowAngry_L", "BrowAngry_R", "BrowSad_L", "BrowSad_R",
            "Sneer", "Pout", "Wide", "Narrow", "TongueIn", "PupilSmall", "PupilBig", "EarsBack", "EarsUp",
        };

        public float speed = 0.22f;               // seconds a change of expression takes
        public float jaw, wide, narrow, speaking; // the mouth while speaking, 0 to 1, on top of the look

        internal bool always;                     // also when no camera of the game looks (pictures made by the editor)

        readonly Body _body;
        readonly Kind _kind;
        readonly float[] _now = new float[(int)K.Count];
        float[] _want;
        readonly int _neck1, _neck2, _head, _jaw, _eyeL, _eyeR, _clavL, _clavR, _glasses = -1;
        readonly SkinnedMeshRenderer[] _skins;
        readonly int[][] _shape;                  // per skin and shape: its number, -1 = not on this level
        readonly float[][] _set;                  // what was written last
        float _blinkIn = 2f, _blink, _open;

        public Face(Body body, Kind kind)
        {
            _body = body;
            _kind = kind;
            _want = kind.looks["neutral"];
            foreach (string b in new[] { "neck_01", "neck_02", "Head", "jaw", "eye_l", "eye_r", "clavicle_l", "clavicle_r" }) body.Touch(b);
            _neck1 = body.Index("neck_01"); _neck2 = body.Index("neck_02"); _head = body.Index("Head"); _jaw = body.Index("jaw");
            _eyeL = body.Index("eye_l"); _eyeR = body.Index("eye_r"); _clavL = body.Index("clavicle_l"); _clavR = body.Index("clavicle_r");
            if (Array.Exists(body.bones, b => b.name == "glasses")) { body.Touch("glasses"); _glasses = body.Index("glasses"); }
            var skins = new List<SkinnedMeshRenderer>();
            foreach (var r in body.skins) if (r is SkinnedMeshRenderer s && s.sharedMesh.blendShapeCount > 0) skins.Add(s);
            _skins = skins.ToArray();
            _shape = new int[_skins.Length][];
            _set = new float[_skins.Length][];
            for (int i = 0; i < _skins.Length; i++)
            {
                var m = _skins[i].sharedMesh;
                _shape[i] = new int[Shapes.Length];
                _set[i] = new float[Shapes.Length];
                Array.Fill(_shape[i], -1);
                Array.Fill(_set[i], float.NaN);
                for (int k = 0; k < m.blendShapeCount; k++)
                {
                    string n = m.GetBlendShapeName(k);
                    n = n[(n.LastIndexOf('.') + 1)..];
                    int q = Array.IndexOf(Shapes, n);
                    if (q >= 0) _shape[i][q] = k;
                }
            }
        }

        public void Show(string look, bool atOnce = false)
        {
            _want = _kind.looks.TryGetValue(look, out var l) ? l : _kind.looks["neutral"];
            if (atOnce) Array.Copy(_want, _now, _now.Length);
        }

        float V(K k) => _now[(int)k];

        /// after the clip and the limbs
        public void Pose(float dt)
        {
            float t = 1f - Mathf.Exp(-dt / Mathf.Max(speed * 0.4f, 0.001f));
            for (int k = 0; k < _now.Length; k++) _now[k] = Mathf.Lerp(_now[k], _want[k], t);
            _blinkIn -= dt;
            if (_blinkIn < 0f) { _blinkIn = UnityEngine.Random.Range(1.8f, 5f); _blink = 0.24f; }
            _blink = Mathf.Max(_blink - dt, 0f);

            float p = V(K.pitch), y = V(K.yaw), r = V(K.roll), f = V(K.neckfwd);
            _body.Add(_neck1, Body.Turn(f, 0, 0));
            _body.Add(_head, Body.Turn(-f, 0, 0));
            _body.Add(_neck1, Body.Turn(p, y, r, _kind.neck1));
            _body.Add(_neck2, Body.Turn(p, y, r, _kind.neck2));
            _body.Add(_head, Body.Turn(p, y, r, _kind.head));
            _body.Add(_clavL, Body.Turn(0, 0, -V(K.shrug)));
            _body.Add(_clavR, Body.Turn(0, 0, V(K.shrug)));
            // while he speaks, the look keeps only part of its own open mouth
            _open = Mathf.Lerp(V(K.jaw), V(K.jaw) * 0.25f + jaw * _kind.speakJaw, speaking);
            _body.FromRest(_jaw, Body.Turn(_kind.restJaw + _open, V(K.jawside), 0));
            _body.FromRest(_eyeL, Body.Turn(-V(K.gy), V(K.gx) - V(K.cross), 0));
            _body.FromRest(_eyeR, Body.Turn(-V(K.gy), V(K.gx) + V(K.cross), 0));
            if (_glasses >= 0)
            {
                _body.Shift(_glasses, new Vector3(0, -0.021f, 0.020f) * V(K.glasses));
                _body.FromRest(_glasses, Body.Turn(-9f * V(K.glasses), 0, 0));
            }
            WriteShapes();
        }

        void WriteShapes()
        {
            float bl = Mathf.Clamp01(Mathf.Max(V(K.blink), _blink > 0f ? Mathf.Sin(_blink / 0.24f * Mathf.PI) * 1.15f : 0f)), open = 1f - bl;
            float half = bl < 0.5f ? bl * 2f : 2f - 2f * bl, shut = bl < 0.5f ? 0f : 2f * bl - 1f;
            Set(0, half); Set(1, half); Set(2, shut); Set(3, shut);
            Set(4, V(K.wide) * open); Set(5, V(K.wide) * open);
            Set(6, (V(K.squint) + V(K.squintL)) * open); Set(7, (V(K.squint) + V(K.squintR)) * open);
            Set(8, V(K.lidangry) * open); Set(9, V(K.lidangry) * open);
            Set(10, V(K.lidsad) * open); Set(11, V(K.lidsad) * open);
            Set(12, V(K.Smile) + V(K.SmileL)); Set(13, V(K.Smile) + V(K.SmileR));
            Set(14, V(K.Frown) + V(K.FrownL)); Set(15, V(K.Frown) + V(K.FrownR));
            Set(16, V(K.BrowUp) + V(K.BrowUpL)); Set(17, V(K.BrowUp) + V(K.BrowUpR));
            Set(18, V(K.BrowAngry) + V(K.BrowAngryL)); Set(19, V(K.BrowAngry) + V(K.BrowAngryR));
            Set(20, V(K.BrowSad) + V(K.BrowSadL)); Set(21, V(K.BrowSad) + V(K.BrowSadR));
            Set(22, V(K.Sneer)); Set(23, V(K.Pout));
            Set(24, Mathf.Lerp(V(K.Wide), V(K.Wide) * 0.4f + wide * 0.9f, speaking));
            Set(25, Mathf.Lerp(V(K.Narrow), narrow, speaking));
            Set(26, 1f - Mathf.Clamp01(V(K.tongue)) * Mathf.Min(Mathf.Max(_open, 0f) / 14f, 1f));
            Set(27, Mathf.Max(-V(K.pupil), 0f)); Set(28, Mathf.Max(V(K.pupil), 0f));
            Set(29, V(K.EarsBack)); Set(30, V(K.EarsUp));
        }

        void Set(int shape, float v)
        {
            v *= 100f;
            for (int i = 0; i < _skins.Length; i++)
            {
                int k = _shape[i][shape];
                if (k < 0 || !always && !_skins[i].isVisible && !float.IsNaN(_set[i][shape]) || Mathf.Abs(_set[i][shape] - v) < 0.2f) continue;
                _set[i][shape] = v;
                _skins[i].SetBlendShapeWeight(k, v);
            }
        }
    }
}
