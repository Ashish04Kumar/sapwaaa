using System;
using UnityEngine;

namespace Sapuwa
{
    /// <summary>The hero's body: clips, hands, feet and face. Knows nothing about controls.</summary>
    [DefaultExecutionOrder(100)]
    public class Hero : MonoBehaviour, IActor
    {
        public const string Name = "Sapuwa";      // as "who" in the dialogue files
        // body speed in metres per second at which the feet do not slide, measured on the clips
        const float WalkStride = 0.944f, RunStride = 5.565f, SprintStride = 8.3f;
        const float WalkFrom = 0.15f, RunFrom = 2.3f;     // walking turns into running here ...
        const float SprintFrom = 6.1f, SprintUntil = 5.7f, RunUntil = 1.9f;      // ... and back here, so it never flickers between the two

        public Body body;
        public string[] fingers;                          // the closed hand, learnt by the editor from the standing clip
        public Quaternion[] fist;
        public string look = "smug";

        public event Action Stepped;                      // a shoe touches the ground
        public event Action Posed;                        // the body is in its final place for this frame

        [NonSerialized] public Face face;
        [NonSerialized] public SapuwaLimbs limbs;
        [NonSerialized] public bool eyesView;             // a view through his own eyes: the head is folded away, the arms stay
        public string Clip { get; private set; } = "idle";
        public bool Acting { get; private set; }          // a clip of its own is playing: Move() leaves the body alone
        public Transform HandR { get; private set; }
        public Transform MiddleR { get; private set; }
        public Transform Head { get; private set; }
        /// where the head really was in the last picture. Read from the bone itself before LateUpdate, it is only the bare clip.
        public Vector3 HeadAt { get; private set; }
        public Quaternion HeadTurn { get; private set; }

        float _seat;
        bool _gesture, _folded;
        string _rest = "idle";
        Transform _ballL, _ballR, _neck;
        bool _downL = true, _downR = true;

        /// he sits higher than the clip thinks: the body goes up, the feet stay on the ground
        public float Seat
        {
            get => _seat;
            set
            {
                _seat = value;
                var p = transform.localPosition; p.y = value; transform.localPosition = p;
                limbs.feetDown = value;
            }
        }

        void Awake()
        {
            limbs = new SapuwaLimbs(body, transform, fingers, fist);
            face = new Face(body, Face.Sapuwa);
            face.Show(look, true);
            HandR = body.Bone("hand_r"); MiddleR = body.Bone("middle_01_r"); Head = body.Bone("Head");
            _ballL = body.Bone("ball_l"); _ballR = body.Bone("ball_r"); _neck = body.Bone("neck_01");
        }

        void Start()
        {
            body.Play(Clip, 0f);
            if (Game.I) Game.I.dialogue.Join(Name, this);
        }

        /// Call every frame with the real speed over the ground: picks the clip and matches its pace to the feet.
        public void Move(float speed)
        {
            if (Acting) return;
            string next = "idle";
            if (speed > (Clip == "sprint" ? SprintUntil : SprintFrom)) next = "sprint";
            else if (speed > (Clip is "run" or "sprint" ? RunUntil : RunFrom)) next = "run";
            else if (speed > WalkFrom) next = "walk";
            if (next != Clip)
            {
                // walk and run keep the same foot in front when they swap
                float part = Clip != "idle" && next != "idle" ? body.Part : 0f;
                Clip = next;
                body.Play(next, next == "idle" ? 0.22f : 0.16f, part);
            }
            body.Pace = Clip switch
            {
                "walk" => Mathf.Clamp(speed / WalkStride, 0.35f, 2.2f), "run" => Mathf.Clamp(speed / RunStride, 0.35f, 2.2f),
                "sprint" => Mathf.Clamp(speed / SprintStride, 0.35f, 2.2f), _ => 1f,
            };
        }

        void LateUpdate()
        {
            if (!Acting && Clip != "idle") { Listen(_ballL, ref _downL); Listen(_ballR, ref _downR); }
            body.Keep();
            limbs.Pose();
            face.Pose(Time.deltaTime);
            Head.GetPositionAndRotation(out var at, out var turn);
            HeadAt = at; HeadTurn = turn;
            if (eyesView)
            {
                _neck.position = Vector3.Lerp(_neck.position, _neck.parent.position, 0.5f);
                _neck.localScale = Vector3.one * 0.001f;
                _folded = true;
            }
            else if (_folded) { _neck.localScale = Vector3.one; _folded = false; }
            Posed?.Invoke();
        }

        void Listen(Transform ball, ref bool down)
        {
            float h = ball.position.y - transform.position.y;
            if (!down && h < 0.045f) Stepped?.Invoke();
            if (h < 0.045f) down = true;
            else if (h > 0.09f) down = false;
        }

        public void ShowLook(string l)
        {
            if (l == look) return;
            look = l;
            face.Show(l);
        }

        /// one clip of his own, such as sitting down. Waits for its end unless it is a loop. Idle() gives the body back.
        public async Awaitable Act(string clip, float blend = 0.2f)
        {
            Acting = true;
            Clip = _rest = clip;
            body.Pace = 1f;
            body.Play(clip, blend);
            if (!body.Loops(clip)) await Async.Wait(body.Length(clip) - 0.05f);
        }

        public void Idle()
        {
            Acting = false;
            Clip = _rest = "idle";
            body.Pace = 1f;
            body.Play("idle", 0.25f);
        }

        // --- speaking (called by Dialogue) ---

        public void SayBegin(DialogueLine line)
        {
            string g = line.gesture;
            if (!string.IsNullOrEmpty(g) && !eyesView && body.Has(g) && !(g != "sit_talk" && _rest == "sit"))
            {
                _gesture = Acting = true;
                Clip = g;
                body.Pace = 1f;
                body.Play(g, 0.3f);
            }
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
            SayMouth(0, 0, 0);
            Speak(0f, 0.15f).Forget();
            if (!_gesture) return;
            _gesture = false;
            if (_rest == "idle") Idle();
            else Act(_rest, 0.35f).Forget();
        }
    }
}
