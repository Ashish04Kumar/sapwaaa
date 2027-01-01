using System;
using UnityEngine;

namespace Sapuwa
{
    /// <summary>
    /// Chunni Dada, the old shopkeeper. Breathes, blinks, follows customers with his eyes, waves and calls them in, hands
    /// things over, laughs and has an answer to everything. What he says is in Data/dialogue/shop.json.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public class Keeper : MonoBehaviour, IActor
    {
        public const string Name = "Chunni Dada"; // as "who" in the dialogue files
        const float Sees = 6.5f, Most = 55f;      // metres; degrees to either side
        const float CallsAgain = 90f;             // seconds
        static readonly string[] Shapes = { "Half_L", "Half_R", "Blink_L", "Blink_R", "Smile_L", "Smile_R", "Squint_L", "Squint_R", "BrowUp_L", "BrowUp_R", "Narrow", "Wide" };
        static readonly string[] Necks = { "neck_01", "neck_02", "Head" };
        static readonly float[] Part = { 0.25f, 0.3f, 0.45f };

        public Body body;
        [NonSerialized] public Transform watch;
        [NonSerialized] public bool hush;         // now he calls nobody

        readonly Transform[] _neck = new Transform[3];
        Transform _jaw;
        SkinnedMeshRenderer[] _skins;
        int[][] _shape;
        float _yaw, _pitch, _blinkIn = 2f, _blink, _smile, _smileWant = 0.25f, _brow, _acting, _wide, _narrow, _waved = -99f, _called = -999f, _talk, _talkWant;
        internal float _open;                     // his jaw, 0 to 1
        bool _near;

        void Awake() => Learn();

        internal void Learn()
        {
            for (int i = 0; i < 3; i++) _neck[i] = body.Touch(Necks[i]);
            _jaw = body.Touch("jaw");
            _skins = Array.ConvertAll(Array.FindAll(body.skins, r => r is SkinnedMeshRenderer s && s.sharedMesh.GetBlendShapeIndex("Blink_L") >= 0), r => (SkinnedMeshRenderer)r);
            _shape = Array.ConvertAll(_skins, s => Array.ConvertAll(Shapes, n => s.sharedMesh.GetBlendShapeIndex(n)));
        }

        void Start()
        {
            body.Play("idle", 0f);
            Game.I.dialogue.Join(Name, this);
            watch = Game.I.player.transform;
        }

        /// greet, give or laugh, then he stands again
        public void Act(string clip)
        {
            _acting = body.Length(clip);
            body.Play(clip, 0.25f);
            _smileWant = clip == "laugh" ? 1.3f : 0.9f;
        }

        /// "aa ja!" to somebody who walks past with free hands and nothing else to do
        void Call()
        {
            var p = Game.I.player;
            var d = Game.I.dialogue;
            if (hush || d.Running || p.busy || p.riding || p.carrying || Time.time - _called < CallsAgain) return;
            _called = Time.time;
            d.Play("shop_call", true).Forget();
            d.Soft = true;
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (_acting > 0f && (_acting -= dt) <= 0.25f) { _acting = 0f; body.Play("idle", 0.3f); _smileWant = 0.25f; }
            Vector3 p = transform.InverseTransformPoint(watch.position);
            float far = new Vector2(p.x, p.z).magnitude;
            bool sees = far < Sees && p.z > -0.2f;
            if (sees && !_near && far < 4.5f && Time.time - _waved > 40f) { _waved = Time.time; Act("greet"); Call(); }     // aao aao!
            _near = far < (_near ? 6f : 4.5f);
            if (_skins[0].isVisible || Time.frameCount <= 5) Pose(dt, Time.time, sees, p, far);
        }

        /// after the clip: neck, jaw and face
        internal void Pose(float dt, float now, bool sees, Vector3 p, float far)
        {
            body.Keep();
            float soft = 1f - Mathf.Exp(-dt * 3.5f);
            _yaw = Mathf.Lerp(_yaw, sees ? Mathf.Clamp(Mathf.Atan2(p.x, p.z) * Mathf.Rad2Deg, -Most, Most) : 0f, soft);
            _pitch = Mathf.Lerp(_pitch, sees ? Mathf.Clamp(Mathf.Atan2(1.5f - (p.y + 1.5f), far) * Mathf.Rad2Deg, -15f, 20f) : 0f, soft);
            _talk = Mathf.Lerp(_talk, _talkWant, soft);          // he nods and sways a little with his words
            float nod = _talk * 2.4f * Mathf.Sin(now * 5.3f), sway = _talk * 3.2f * Mathf.Sin(now * 2.1f);
            Vector3 up = Vector3.up, right = transform.right;
            for (int i = 0; i < 3; i++) _neck[i].rotation = Quaternion.AngleAxis((_yaw + sway) * Part[i], up) * Quaternion.AngleAxis((_pitch + nod) * Part[i], right) * _neck[i].rotation;
            if (_open > 0.001f) _jaw.rotation = Quaternion.AngleAxis(_open * 14f, right) * _jaw.rotation;
            _blinkIn -= dt;
            if (_blinkIn < 0f) { _blinkIn = UnityEngine.Random.Range(1.8f, 5f); _blink = 0.24f; }
            _blink = Mathf.Max(_blink - dt, 0f);
            _smile = Mathf.Lerp(_smile, _smileWant, soft);
            _brow = Mathf.Lerp(_brow, sees ? 0.35f : 0f, soft);
            float bl = Mathf.Clamp01(Mathf.Sin(_blink / 0.24f * Mathf.PI) * 1.15f), half = bl < 0.5f ? bl * 2f : 2f - 2f * bl, shut = bl < 0.5f ? 0f : 2f * bl - 1f;
            Write(0, half); Write(2, shut); Write(4, _smile); Write(6, _smile * 0.5f * (1f - bl)); Write(8, _brow);
            for (int i = 0; i < _skins.Length; i++) { One(i, 10, _narrow); One(i, 11, _wide); }
        }

        void Write(int k, float v) { for (int i = 0; i < _skins.Length; i++) { One(i, k, v); One(i, k + 1, v); } }
        void One(int skin, int k, float v) { if (_shape[skin][k] >= 0) _skins[skin].SetBlendShapeWeight(_shape[skin][k], v * 100f); }

        // --- speaking (called by Dialogue) ---
        public void SayBegin(DialogueLine line) { _talkWant = 1f; if (!string.IsNullOrEmpty(line.gesture) && body.Has(line.gesture)) Act(line.gesture); }
        public void SayMouth(float jaw, float wide, float narrow) { _open = jaw; _wide = wide * 0.6f; _narrow = narrow; }
        public void SayEnd() { SayMouth(0, 0, 0); _talkWant = 0f; if (_acting <= 0f) _smileWant = 0.25f; }
        public void ShowLook(string look) => _smileWant = look is "grin" or "laugh" ? 1.1f : look == "smug" ? 0.6f : 0.1f;

        /// Sapuwa stands before the counter, and the picture shows whoever speaks
        public async Awaitable Scene(Player p, string which)
        {
            var d = Game.I.dialogue;
            await d.Room(which);
            Vector3 me = p.transform.position, he = transform.position;
            void Cut(string who, string text)
            {
                if (text == "") return;
                bool his = who == Name;
                p.view.Frame(his ? p.Yaw + 24f : p.Yaw + 118f, 3f, 1.9f, (his ? Vector3.Lerp(me, he, 0.55f) : me) + Vector3.up * 1.42f);
            }
            d.LineStarted += Cut;
            try { await d.Play(which); }
            finally { d.LineStarted -= Cut; }
            p.view.Release();
        }
    }
}
