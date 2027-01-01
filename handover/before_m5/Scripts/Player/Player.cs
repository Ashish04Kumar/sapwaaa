using System;
using System.Collections.Generic;
using UnityEngine;

namespace Sapuwa
{
    /// <summary>
    /// Moves Sapuwa from the joystick, a keyboard or a gamepad. A light push walks, a full push runs, and a long pull
    /// up to the lock sprints (see Stick). No separate run button.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class Player : MonoBehaviour
    {
        internal const float Walk = 1.45f, Run = 5.2f, Sprint = 7.4f;   // metres per second
        const float Chai = 1.18f;                               // so much faster after a chai
        const float SpeedUp = 9f, SlowDown = 13f;               // metres per second, in one second
        const float Turn = 516f;                                // degrees per second
        const float RunPush = 0.72f, WalkPush = 0.60f;          // how far the stick must go to start running, and to fall back to walking
        public const float Step = 0.39f;                        // highest step he climbs, as at the doors of old village houses

        public Hero hero;
        public FollowCamera view;
        public Interactor interactor;
        public AudioSource steps;
        public AudioClip[] stepSounds;

        [NonSerialized] public float speed;
        [NonSerialized] public bool running, sprinting;         // sprinting: the stick is pulled up to its lock
        [NonSerialized] public bool locked;                     // let go on the lock: he keeps sprinting where the camera looks
        [NonSerialized] public bool busy;                       // talking, pumping, sitting: the stick does not move him
        [NonSerialized] public MonoBehaviour carrying;          // a WaterBucket or a ClayPot
        [NonSerialized] public AutoRickshaw riding;
        [NonSerialized] public float chai, paan;                // seconds left: he sprints faster; he keeps smiling

        CharacterController _body;
        float _stepLeft, _still, _fall;
        internal Vector3? _walkTo;
        int _lastStep;

        public float Yaw { get => transform.eulerAngles.y; set => transform.rotation = M.Yaw(value); }

        void Awake()
        {
            _body = GetComponent<CharacterController>();
            hero.Stepped += () =>
            {
                int k = UnityEngine.Random.Range(0, stepSounds.Length - 1);
                if (k >= _lastStep) k++;                        // never the same sound twice in a row
                _lastStep = k;
                steps.PlayAt(stepSounds[k], hero.Clip == "walk" ? -10f : -4f, 0.08f);
            };
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            if (Steering.UsePressed) interactor.Use();
            chai = Mathf.Max(chai - dt, 0f);
            paan = Mathf.Max(paan - dt, 0f);
            if (riding || !_body.enabled) return;               // the rickshaw or a chair moves him
            Vector2 push = busy ? Vector2.zero : Steering.Move;
            if (busy) locked = false;
            else if (locked && push == Vector2.zero) push = Vector2.up;
            float strength = push.magnitude, goal = 0f;
            if (_walkTo is Vector3 to)                          // on his way to something he will use
            {
                Vector3 left = (to - transform.position).Flat();
                float want = M.Yaw(left), turned = Mathf.Abs(Mathf.DeltaAngle(Yaw, want));
                Yaw = Mathf.MoveTowardsAngle(Yaw, want, Turn * dt);
                goal = Mathf.Clamp(left.magnitude * 3f, 0.35f, Walk) * (turned < 29f ? 1f : 0.15f);
            }
            else if (strength > 0.05f)
            {
                running = strength > (running ? WalkPush : RunPush) && !Steering.Walk;
                bool fast = running && (sprinting || locked || Steering.Sprint);
                goal = fast ? Sprint * (chai > 0f ? Chai : 1f) : running ? Run : Walk * Mathf.Clamp(strength / 0.5f, 0.55f, 1f);
                float want = view.yaw + Mathf.Atan2(push.x, push.y) * Mathf.Rad2Deg;
                float off = Mathf.Abs(Mathf.DeltaAngle(Yaw, want)) * Mathf.Deg2Rad;
                Yaw = Mathf.MoveTowardsAngle(Yaw, want, Turn * dt * Mathf.Clamp(off / 0.6f, 0.35f, 1f));
                goal *= Mathf.Clamp01(1.35f * Mathf.Cos(Mathf.Min(off, Mathf.PI / 2f)));      // a sharp turn costs speed, so he never slides sideways
            }
            else running = false;
            speed = Mathf.MoveTowards(speed, goal, (goal > speed ? SpeedUp : SlowDown) * dt);
            _fall = _body.isGrounded ? -3f : Mathf.Max(_fall - 18f * dt, -30f);
            Vector3 was = transform.position;
            _body.Move((transform.forward * speed + Vector3.up * _fall) * dt);
            Vector3 now = transform.position;
            float moved = M.FlatDistance(now, was), real = moved / dt, rise = now.y - was.y;
            if (real < speed * 0.6f) speed = Mathf.Max(real, Mathf.Min(speed, 0.6f));         // pushing against a wall
            if (rise > 0.02f && rise > moved * 1.15f) _stepLeft = Mathf.Min(_stepLeft + rise, Step);   // a doorstep: the body rises softly
            _stepLeft = Mathf.MoveTowards(_stepLeft, 0f, dt * Mathf.Max(1.2f, speed * 0.6f));
            if (!busy) hero.transform.localPosition = new Vector3(0, -_stepLeft, 0);
            hero.Move(real);
            Mood(dt);
            if (now.y < -20f) Put(new Vector3(0.2f, 0.3f, -4f), 0f);                         // never lost below the world
        }

        void Mood(float dt)
        {
            if (busy) return;
            _still = speed > 0.1f ? 0f : _still + dt;
            if (paan > 0f) hero.ShowLook("grin");
            else if (hero.Clip == "sprint") hero.ShowLook("shocked");
            else if (hero.Clip == "run") hero.ShowLook("grin");
            else if (hero.Clip == "walk" || _still > 0.6f) hero.ShowLook("smug");
        }

        /// at once to another place
        public void Put(Vector3 at, float yaw)
        {
            bool on = _body.enabled;
            _body.enabled = false;
            transform.SetPositionAndRotation(at, M.Yaw(yaw));
            _fall = 0f; speed = 0f; _stepLeft = 0f;
            _body.enabled = on;
        }

        /// something else moves him now, such as a chair or a rickshaw
        public bool Solid { get => _body.enabled; set => _body.enabled = value; }

        public void Ride(AutoRickshaw a) { busy = true; riding = a; Solid = false; }

        public void LeaveRide() { riding = null; speed = 0f; _fall = 0f; Solid = true; busy = false; }

        // --- walking to something ---------------------------------------------------------------------

        /// Walk to a marker, round whatever stands in between, and turn its way. False if there is no way.
        public async Awaitable<bool> GoTo(Transform m)
        {
            busy = true;
            foreach (Vector3 v in WayTo(m.position))
            {
                _walkTo = v;
                for (float w = 0; M.FlatDistance(transform.position, v) > 0.25f && w < 2.5f; w += Time.deltaTime) await Async.Frame();
            }
            Vector3 to = m.position;
            _walkTo = to;
            for (float t = 0; M.FlatDistance(transform.position, to) > 0.07f && t < 3f; t += Time.deltaTime) await Async.Frame();
            bool ok = M.FlatDistance(transform.position, to) < 0.5f;
            _walkTo = null;
            speed = 0f;
            if (!ok) return false;
            float face = m.eulerAngles.y;
            for (float t = 0; t < 0.3f; t += Time.deltaTime)     // the last few centimetres, and the turn
            {
                await Async.Frame();
                Vector3 left = (to - transform.position).Flat();
                if (_body.enabled) _body.Move(left * M.Soft(10f));
                Yaw = Mathf.LerpAngle(Yaw, face, M.Soft(12f));
            }
            Yaw = face;
            return true;
        }

        /// Points to pass on the way to a place, none if the straight line is free. Looks one or two corners ahead, which is
        /// enough for a pump, a cart or a rickshaw.
        public List<Vector3> WayTo(Vector3 to)
        {
            Physics.SyncTransforms();
            Vector3 from = transform.position;
            var way = new List<Vector3>();
            if (Free(from, to)) return way;
            float best = 99f;
            List<Vector3> seen = new(), last = new();           // reached straight away; from which the goal is free
            foreach (Vector3 mid in new[] { from, (from + to) / 2f, to })
                foreach (float r in new[] { 0.8f, 1.3f, 2f, 3f })
                    for (int k = 0; k < 12; k++)
                    {
                        Vector3 v = mid + M.Yaw(k * 30f) * new Vector3(r, 0, 0);
                        bool near = Free(from, v), far = Free(v, to);
                        if (near) seen.Add(v);
                        if (far) last.Add(v);
                        float length = Vector3.Distance(from, v) + Vector3.Distance(v, to);
                        if (near && far && length < best) { best = length; way.Clear(); way.Add(v); }
                    }
            if (way.Count > 0) return way;
            foreach (Vector3 a in seen)
                foreach (Vector3 b in last)
                {
                    float length = Vector3.Distance(from, a) + Vector3.Distance(a, b) + Vector3.Distance(b, to);
                    if (length < best && Free(a, b)) { best = length; way.Clear(); way.Add(a); way.Add(b); }
                }
            return way;
        }

        /// room for his body on a straight line, edges he can step over left out
        static bool Free(Vector3 a, Vector3 b)
        {
            Vector3 low = a + Vector3.up * (Step + 0.1f + 0.26f), high = a + Vector3.up * (Step + 0.1f + 0.94f), go = (b - a).Flat();
            return !Physics.CheckCapsule(low, high, 0.26f, Layers.SolidMask, QueryTriggerInteraction.Ignore)
                && !Physics.CapsuleCast(low, high, 0.26f, go.normalized, go.magnitude, Layers.SolidMask, QueryTriggerInteraction.Ignore);
        }

        // --- things in his hands ----------------------------------------------------------------------

        /// squat, take the grip, get up with it. The bucket must stand in front of his right hand.
        public async Awaitable PickUp(WaterBucket b)
        {
            var l = hero.limbs;
            l.handAt = b.transform.position + Vector3.up * (WaterBucket.Handle + 0.075f);
            await Squat(1f, 0.5f);
            b.HangOn(this);
            carrying = b;
            Async.To(0f, 1f, 0.45f, v => l.carry = v, Ease.Linear).Forget();
            await Squat(0f, 0.5f);
        }

        /// the same backwards
        public async Awaitable PutDown(Transform parent, Vector3 at, Quaternion turn)
        {
            var l = hero.limbs;
            l.handAt = at + Vector3.up * (WaterBucket.Handle + 0.075f);
            Async.To(1f, 0f, 0.45f, v => l.carry = v, Ease.Linear).Forget();
            await Squat(1f, 0.5f);
            ((WaterBucket)carrying).StandAt(parent, at, turn);
            carrying = null;
            await Squat(0f, 0.5f);
        }

        /// take a clay pot from wherever it stands: both hands go there, then it rides in front of his belly
        public async Awaitable TakePot(ClayPot pot)
        {
            var l = hero.limbs;
            pot.GuideHands(this);
            await Async.Over(0.3f, k => { l.hand = l.handL = k; l.bend = 26f * k; }, Ease.Linear);
            carrying = pot;
            pot.ComeTo(this).Forget();
            await Async.Over(0.45f, k => { l.hold = k; l.bend = 26f * (1f - k); }, Ease.Linear);
            l.hand = l.handL = 0f;
        }

        /// set it down in front of his feet
        public async Awaitable PutPot(Transform parent, Vector3 at, Quaternion turn)
        {
            var pot = (ClayPot)carrying;
            var l = hero.limbs;
            pot.GuideHands(this);
            pot.GoTo(parent, at, turn, 0.6f).Forget();
            Async.To(1f, 0f, 0.25f, v => l.hold = v, Ease.Linear).Forget();
            l.handL = 1f;
            await Squat(1f, 0.6f);
            pot.GuideHands(null);
            carrying = null;
            Async.To(1f, 0f, 0.4f, v => l.handL = v, Ease.Linear).Forget();
            await Squat(0f, 0.5f);
        }

        async Awaitable Squat(float deep, float time)
        {
            var l = hero.limbs;
            float hand = l.hand, bend = l.bend, seat = hero.Seat;
            await Async.Over(time, k => { l.hand = Mathf.Lerp(hand, deep, k); l.bend = Mathf.Lerp(bend, 66f * deep, k); hero.Seat = Mathf.Lerp(seat, -0.43f * deep, k); });
        }
    }
}
