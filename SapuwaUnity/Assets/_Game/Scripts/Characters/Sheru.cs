using System;
using UnityEngine;

namespace Sapuwa
{
    /// <summary>
    /// Sheru Bhai, the white lion in the white suit. Stands with folded arms, does his hair, follows Sapuwa with his eyes,
    /// talks, walks, runs and dances. What he says is in Data/dialogue; the race is MissionRace.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public class Sheru : MonoBehaviour, IActor
    {
        public const string Name = "Sheru";       // as "who" in the dialogue files
        const float WalkStride = 0.99f, RunStride = 6.0f, SprintStride = 8.9f;      // metres per second at which his feet do not slide
        const float Sees = 6f, Most = 48f;        // metres; degrees to either side
        const float Pace = 1.45f;                 // walking

        public Body body;
        public Interactable spot;
        public Collider solid;
        public AudioSource steps;
        public AudioClip[] stepSounds;

        [NonSerialized] public Face face;
        [NonSerialized] public bool taken;        // a mission moves him
        public string Clip { get; private set; } = "fold_arms";
        public bool Walking { get; private set; }
        public Vector3 HomeAt { get; private set; }
        public float HomeYaw { get; private set; }

        Transform _me, _ballL, _ballR, _glasses;
        readonly Transform[] _legs = new Transform[6];
        Transform _home;
        float _feetUp;
        int _neck1, _neck2, _head, _lastStep;
        bool _downL = true, _downR = true, _gesture, _speaks;
        float _speed, _yaw, _pitch, _vain = 7f, _showing;
        internal bool _vainOff;                   // for tests

        public float Yaw { get => transform.eulerAngles.y; set => transform.rotation = M.Yaw(value); }
        public bool Seated { get; private set; }
        /// his glasses are gone
        public bool Bare { get => _bare; set { _bare = value; Wear(); } }
        bool _bare;
        void Wear() => _glasses.localScale = Vector3.one * (_bare ? 0.001f : 1f);
        string Standing => Seated ? "sit" : taken ? "idle" : "fold_arms";
        bool Moving => Clip is "walk" or "run" or "sprint";

        void Awake()
        {
            _home = transform.parent;
            face = new Face(body, Face.Sheru);
            face.Show("smug", true);
            _neck1 = body.Index("neck_01"); _neck2 = body.Index("neck_02"); _head = body.Index("Head");
            _ballL = body.Bone("ball_l"); _ballR = body.Bone("ball_r");
            _glasses = body.Bone("glasses");
            HomeAt = transform.position; HomeYaw = Yaw;
            spot.normal = Chat;
        }

        void Start()
        {
            body.Play(Clip, 0f);
            Game.I.dialogue.Join(Name, this);
            _me = Game.I.player.transform;
        }

        // --- moving ---------------------------------------------------------------------------------

        /// a clip of his own, such as the hair or the dance
        public void Show(string clip, float blend = 0.3f)
        {
            if (clip == Clip) return;
            Clip = clip;
            body.Pace = 1f;
            body.Play(clip, blend);
        }

        /// Call every frame with his speed over the ground: picks the clip and matches its pace to the feet.
        public void Move(float speed)
        {
            string next = speed > (Clip == "sprint" ? 5.7f : 6.1f) ? "sprint" : speed > (Clip is "run" or "sprint" ? 1.9f : 2.3f) ? "run" : speed > 0.12f ? "walk" : Standing;
            if (next != Clip)
            {
                float part = Moving && next != Standing ? body.Part : 0f;       // the same foot stays in front
                Clip = next;
                body.Play(next, next == Standing ? 0.25f : 0.16f, part);
            }
            body.Pace = next switch
            {
                "walk" => Mathf.Clamp(speed / WalkStride, 0.35f, 2f), "run" => Mathf.Clamp(speed / RunStride, 0.35f, 2f),
                "sprint" => Mathf.Clamp(speed / SprintStride, 0.35f, 2f), _ => 1f,
            };
        }

        /// at once to a place, standing on the ground there
        public void Put(Vector3 at, float yaw)
        {
            if (Physics.Raycast(new Vector3(at.x, transform.position.y + 1.2f, at.z), Vector3.down, out var hit, 4f, Layers.VehicleMask, QueryTriggerInteraction.Ignore)) at.y = hit.point.y;
            transform.SetPositionAndRotation(at, M.Yaw(yaw));
        }

        public async Awaitable Turn(float yaw)
        {
            float from = Yaw, by = Mathf.DeltaAngle(from, yaw);
            await Async.Over(Mathf.Abs(by) / 400f + 0.1f, k => Yaw = from + by * k);
        }

        /// straight to a place, then he looks that way. He lets Sapuwa pass.
        public async Awaitable WalkTo(Vector3 to, float yaw, float pace = Pace)
        {
            Walking = true;
            solid.enabled = spot.usable = false;
            while (M.FlatDistance(transform.position, to) > 0.05f)
            {
                float dt = Time.deltaTime;
                Vector3 left = (to - transform.position).Flat(), him = (_me.position - transform.position).Flat();
                float want = M.Yaw(left), off = Mathf.Abs(Mathf.DeltaAngle(Yaw, want));
                bool wait = !taken && him.magnitude < 1f && Vector3.Dot(him, left) > 0f;
                Yaw = Mathf.MoveTowardsAngle(Yaw, want, 360f * dt);
                _speed = Mathf.MoveTowards(_speed, wait ? 0f : Mathf.Min(off < 40f ? pace : 0.15f, 0.25f + left.magnitude * 3f), 5f * dt);
                Put(transform.position + left.normalized * Mathf.Min(_speed * dt, left.magnitude), Yaw);
                Move(_speed);
                await Async.Frame();
            }
            _speed = 0f;
            Move(0f);
            await Turn(yaw);
            solid.enabled = spot.usable = true;
            Walking = false;
        }

        /// back to his place, as soon as nobody stands in between
        public async Awaitable GoHome(float pace = Pace)
        {
            await Async.Wait(1.2f);
            while (!taken && (Game.I.player.busy && !Game.I.player.riding || InTheWay())) await Async.Frame();
            if (!taken) await WalkTo(HomeAt, HomeYaw, pace);
        }

        /// at once home, when nobody can see it
        public void BeHome()
        {
            transform.SetPositionAndRotation(HomeAt, M.Yaw(HomeYaw));
            taken = false;
            solid.enabled = spot.usable = true;
            Show(Standing, 0f);
        }

        /// Sits down on something that moves, or gets up from it. The place is that of his feet as if he sat on a chair;
        /// feet: how much higher the floor really is.
        public async Awaitable Sit(Transform on, Vector3 at, float feet)
        {
            if (_legs[0] == null) { int i = 0; foreach (string b in new[] { "thigh_l", "calf_l", "foot_l", "thigh_r", "calf_r", "foot_r" }) _legs[i++] = body.Touch(b); }
            Seated = true;
            solid.enabled = spot.usable = false;
            transform.SetParent(on, true);
            Show("sit");
            Vector3 from = transform.localPosition; Quaternion turn = transform.localRotation;
            await Async.Over(0.5f, k => { Hop(from, at, turn, Quaternion.identity, k); _feetUp = feet * k; });
        }

        internal static readonly Vector3 BackSeat = new(0.17f, 0.215f, -0.41f);     // his feet, as if he sat on a chair, in the space of the shell
        const float Floor = 0.10f;                // the floor of the rickshaw is so much higher than that

        /// walks to the door of the rickshaw, round its corner if need be, and sits down in the back
        public async Awaitable Board(AutoRickshaw auto, float pace = 2f)
        {
            taken = true;
            Vector3 at = auto.transform.InverseTransformPoint(transform.position);
            float side = at.x < 0f ? -1f : 1f;
            Vector3 door = new(side * 1.12f, 0, -0.55f);
            if (Mathf.Abs(at.x) < 1f) await WalkTo(auto.transform.TransformPoint(side * 1.5f, 0, Mathf.Clamp(at.z, -2f, 2f)), Yaw, pace);
            await WalkTo(auto.transform.TransformPoint(door), auto.transform.eulerAngles.y - side * 60f, pace);
            await Sit(auto.shell, BackSeat, Floor);
        }

        public async Awaitable StandUp(Vector3 at, float yaw)
        {
            transform.SetParent(_home, true);
            Seated = false;
            Show(Standing);
            Vector3 from = transform.localPosition; Quaternion turn = transform.localRotation;
            float feet = _feetUp;
            await Async.Over(0.5f, k => { Hop(from, _home.InverseTransformPoint(at), turn, Quaternion.Inverse(_home.rotation) * M.Yaw(yaw), k); _feetUp = feet * (1f - k); });
            Put(transform.position, yaw);
        }

        /// off whatever carried him, at once; BeHome or Put comes next
        public void Leave() => transform.SetParent(_home, true);

        void Hop(Vector3 a, Vector3 b, Quaternion c, Quaternion d, float k) => transform.SetLocalPositionAndRotation(Vector3.Lerp(a, b, k) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * 0.12f), Quaternion.Slerp(c, d, k));

        bool InTheWay()
        {
            Vector3 from = transform.position, go = (HomeAt - from).Flat(), him = (_me.position - from).Flat();
            float along = Mathf.Clamp01(Vector3.Dot(him, go) / Mathf.Max(go.sqrMagnitude, 0.01f));
            return (him - go * along).magnitude < 1.1f;
        }

        // --- talking --------------------------------------------------------------------------------

        async Awaitable Chat(Player p)
        {
            bool met = Save.Tally("sheru") > 0;
            if (await p.GoTo(spot.transform))
            {
                await Scene(p, !met ? "sheru_first" : Save.Done("M04") ? "sheru_friend" : "sheru");
                Save.AddCount("talk_sheru");
            }
            p.busy = false;
        }

        /// A talk of the two. The camera looks over the shoulder of whoever listens; if they stand far apart, at the speaker.
        /// The way he should look when the two are to talk: as near to this one as the sun allows. It has to come from the
        /// side, then it falls on both faces.
        internal static float Sunny(float yaw)
        {
            if (!RenderSettings.sun) return yaw;
            float side = M.Yaw(RenderSettings.sun.transform.forward) + 90f;
            if (Mathf.Abs(Mathf.DeltaAngle(side, yaw)) > 90f) side += 180f;
            return side + Mathf.Clamp(Mathf.DeltaAngle(side, yaw), -35f, 35f);
        }

        public async Awaitable Scene(Player p, string which)
        {
            var d = Game.I.dialogue;
            await d.Room(which);
            if (which == "sheru_first") Save.AddCount("sheru");
            if (!Moving) Show(Standing);
            // from the side where the sun is, so that his face is not in the dark
            float along = M.Yaw(transform.position - p.transform.position), sun = RenderSettings.sun ? M.Yaw(RenderSettings.sun.transform.forward) : p.view.yaw;
            float side = Mathf.Abs(Mathf.DeltaAngle(along + 46f, sun)) < Mathf.Abs(Mathf.DeltaAngle(along - 46f, sun)) ? 1f : -1f;
            void Cut(string who, string text) { if (text != "") Shoot(p, who == Name, side); }
            d.LineStarted += Cut;
            try { await d.Play(which); }
            finally { d.LineStarted -= Cut; }
            p.view.Release();
        }

        void Shoot(Player p, bool his, float side)
        {
            Vector3 a = p.transform.position, b = transform.position;
            if (M.FlatDistance(a, b) < 2.6f) p.view.Frame(M.Yaw(b - a) + (his ? 46f : 122f) * side, 3f, 2.35f, Vector3.Lerp(a, b, his ? 0.68f : 0.32f) + Vector3.up * 1.5f);
            else p.view.Frame((his ? Yaw : p.Yaw) + 180f + 26f * side, 3f, 2.5f, (his ? b : a) + Vector3.up * 1.4f);
        }

        public void SayBegin(DialogueLine line)
        {
            _speaks = true;
            string g = Seated && !string.IsNullOrEmpty(line.gesture) ? "sit_talk" : line.gesture;
            if (!string.IsNullOrEmpty(g) && !Moving && body.Has(g)) { _gesture = true; Show(g); }
            Speak(1f, 0.08f).Forget();
        }

        int _speak;
        async Awaitable Speak(float to, float time)
        {
            int mine = ++_speak;
            float from = face.speaking;
            await Async.Over(time, k => { if (mine == _speak) face.speaking = Mathf.Lerp(from, to, k); }, Ease.Linear);
        }

        public void SayMouth(float jaw, float wide, float narrow) { face.jaw = jaw; face.wide = wide; face.narrow = narrow; }

        public void SayEnd()
        {
            _speaks = false;
            SayMouth(0, 0, 0);
            Speak(0f, 0.15f).Forget();
            if (_gesture && !Moving) Show(Standing, 0.35f);
            _gesture = false;
        }

        public void ShowLook(string look) => face.Show(look);

        /// a look of his own accord: words come first
        public void Feel(string look) { if (!_speaks) face.Show(look); }

        // --- every frame ----------------------------------------------------------------------------

        void Update()
        {
            if (_vainOff || taken || Walking || Game.I.dialogue.Speaker != "" || Game.I.player.busy) return;
            _vain -= Time.deltaTime;                  // nobody talks to him: time for the hair
            if (_showing > 0f && (_showing -= Time.deltaTime) <= 0f) { Show("fold_arms", 0.4f); face.Show("smug"); }
            if (_vain > 0f) return;
            _vain = UnityEngine.Random.Range(10f, 20f);
            _showing = body.Length("hair");
            Show("hair", 0.4f);
            face.Show("grin");
        }

        void LateUpdate()
        {
            if (!Array.Exists(body.skins, r => r.isVisible) && Time.frameCount > 5) return;
            if (Moving) { Listen(_ballL, ref _downL); Listen(_ballR, ref _downR); }
            body.Keep();
            if (_feetUp > 0.001f) for (int i = 0; i < 6; i += 3) SapuwaLimbs.Reach(_legs[i], _legs[i + 1], _legs[i + 2], _legs[i + 2].position + Vector3.up * _feetUp, 1f);
            Wear();
            Vector3 p = transform.InverseTransformPoint(_me.position + Vector3.up * 1.5f);
            float far = new Vector2(p.x, p.z).magnitude, soft = M.Soft(4f);
            bool sees = far < Sees && p.z > -0.3f && !Moving;
            _yaw = Mathf.Lerp(_yaw, sees ? Mathf.Clamp(Mathf.Atan2(p.x, p.z) * Mathf.Rad2Deg, -Most, Most) : 0f, soft);
            _pitch = Mathf.Lerp(_pitch, sees ? Mathf.Clamp(Mathf.Atan2(1.7f - p.y, far) * Mathf.Rad2Deg, -12f, 12f) : 0f, soft);
            body.Add(_neck1, Body.Turn(_pitch, -_yaw, 0, 0.25f));
            body.Add(_neck2, Body.Turn(_pitch, -_yaw, 0, 0.30f));
            body.Add(_head, Body.Turn(_pitch, -_yaw, 0, 0.45f));
            face.Pose(Time.deltaTime);
        }

        void Listen(Transform ball, ref bool down)
        {
            float h = ball.position.y - transform.position.y;
            if (!down && h < 0.05f)
            {
                int k = UnityEngine.Random.Range(0, stepSounds.Length - 1);
                if (k >= _lastStep) k++;
                _lastStep = k;
                steps.PlayAt(stepSounds[k], Clip == "walk" ? -12f : -6f, 0.08f);
            }
            if (h < 0.05f) down = true;
            else if (h > 0.095f) down = false;
        }
    }
}
