using System;
using System.Collections.Generic;
using UnityEngine;

namespace Sapuwa
{
    /// <summary>
    /// The rickshaw. Stick up: drive, sideways: steer, down: brake, then backwards. It rides on three measured points of
    /// the ground instead of a wheel simulation: cheap on a phone, and it can never tip over or get stuck upside down.
    /// </summary>
    public class AutoRickshaw : MonoBehaviour
    {
        const float Top = 11f;                    // metres per second, about 40 km/h
        const float Back = 3f, Pull = 4.2f, Brake = 9f, Roll = 1.6f;      // backwards; gained, braked and lost in one second
        const float Base = 1.94f, RearAxle = -0.757f, FrontWheel = 1.182f, Wheel = 0.217f;
        const float SteerSlow = 0.72f, SteerFast = 0.13f;                 // radians; slow, it turns in less than 6 metres, as a real one does
        const float Hard = 2.2f;                  // a knock of this many metres per second counts as a crash
        const float Seat = -0.031f;               // his seat against the chair the clip was made for
        const float Reach = 0.55f;                // how far from its ends wheels feel the ground
        static readonly Vector3 Grip = new(0.262f, 0.045f, -0.115f);      // his wrists, from the middle of the handlebar, in the space of the model
        static readonly Vector3 Column = new(0, 0.763f, -0.646f);         // the handlebar turns round this
        static readonly Vector3[] Feelers = { new(0, 0, FrontWheel), new(-0.56f, 0, RearAxle), new(0.56f, 0, RearAxle) };

        public static event Action<Vector3> Horned;
        public event Action<float> Crashed;       // metres per second lost against something
        public event Action GotIn, GotOut;

        public BoxCollider body;
        public Transform shell, model, place, handle;     // the shell leans; everything that is drawn hangs on it
        public Transform[] wheels;                        // front, left, right
        public Interactable[] spots;
        public AudioSource engine, knock, peep;
        public ParticleSystem dust;

        [NonSerialized] public Player driver;
        [NonSerialized] public float speed;       // forwards is more than 0
        [NonSerialized] public float steer;       // radians, right is more than 0
        [NonSerialized] public bool hold;         // a scene is playing: the stick does nothing, it brakes

        internal readonly List<(Vector3 at, float yaw)> _trail = new();            // where it has been, about every 60 cm
        int _trailLeft;
        internal bool _goingBack, _leaving;
        float _jam, _spin, _roll, _nose, _calm, _t;
        readonly Quaternion[] _wheelRest = new Quaternion[3];
        Quaternion _handleRest;
        float _pitchNow = 1f, _loud;

        float Yaw { get => transform.eulerAngles.y; set => transform.rotation = M.Yaw(value); }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset_() => Horned = null;

        void Awake()
        {
            Quaternion back = Quaternion.Inverse(model.rotation);
            for (int i = 0; i < 3; i++) _wheelRest[i] = back * wheels[i].rotation;
            _handleRest = back * handle.rotation;
            foreach (var s in spots) { s.normal = Use; s.withLoad = false; }
        }

        void Start() { Physics.SyncTransforms(); Ride(1f); Physics.SyncTransforms(); }

        /// it stands, and nobody gets out in the middle of a scene
        public void Freeze(bool on)
        {
            hold = on;
            if (driver) driver.interactor.held = on ? null : spots[0];
        }

        /// at once to another place, without a driver
        public void StandAt(Vector3 at, Quaternion turn)
        {
            speed = steer = _calm = 0f;
            _trail.Clear();
            _goingBack = false;
            transform.SetPositionAndRotation(at, turn);
            Physics.SyncTransforms();
        }

        // --- driving --------------------------------------------------------------------------------

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (dt <= 0f) return;
            _t += dt;
            if (driver && Steering.HornPressed) Horn();
            if (Wedged(dt)) Physics.SyncTransforms();
            else
            {
                Vector2 push = driver && !hold && !_leaving ? Steering.Move : Vector2.zero;
                float gas = Mathf.Clamp(push.y * 1.35f, -1f, 1f);
                if (driver && (hold || _leaving)) speed = Mathf.MoveTowards(speed, 0f, Brake * dt);
                else if (gas > 0.08f)
                    speed = speed < Top * gas
                        ? Mathf.MoveTowards(speed, Top * gas, (speed >= 0f ? Pull * (1f - 0.55f * speed / Top) : Brake) * dt)
                        : Mathf.MoveTowards(speed, Top * gas, Roll * dt);
                else if (gas < -0.08f) speed = Mathf.MoveTowards(speed, Back * gas, (speed > 0f ? Brake : Pull) * dt);
                else speed = Mathf.MoveTowards(speed, 0f, (driver ? Roll : Brake) * dt);
                float most = Mathf.Lerp(SteerSlow, SteerFast, Mathf.Pow(Mathf.Clamp01(Mathf.Abs(speed) / Top), 0.85f));
                steer = Mathf.Lerp(steer, Mathf.Clamp(push.x * 1.25f, -1f, 1f) * most, 1f - Mathf.Exp(-dt * 7f));
                if (Mathf.Abs(speed) > 0.01f || Mathf.Abs(steer) > 0.001f || _calm < 0.5f)
                {
                    _calm = Mathf.Abs(speed) > 0.01f ? 0f : _calm + dt;
                    RollOn(dt);
                    Ride(1f - Mathf.Exp(-dt * 14f));
                    Physics.SyncTransforms();
                }
            }
            Look(dt);
            if (driver) CarryDriver();
        }

        /// Jammed in a corner for some seconds although the driver pushes: it rolls back the way it came, so nobody ever
        /// has to give up a rickshaw. The places in _trail were all free when it drove there.
        bool Wedged(float dt)
        {
            if (_trail.Count == 0 || Vector3.Distance(transform.position, _trail[^1].at) > 0.6f)
            {
                if (!_goingBack)
                {
                    _trail.Add((transform.position, Yaw));
                    if (_trail.Count > 8) _trail.RemoveAt(0);
                    _jam = 0f;
                }
            }
            else if (driver && !hold && !_leaving && Steering.Move.magnitude > 0.4f) _jam += dt;
            if (_jam > 3f && _trail.Count > 1 && !_goingBack) { _goingBack = true; _trailLeft = 3; _jam = 0f; }
            if (!_goingBack) return false;
            speed = 0f;
            var (at, yaw) = _trail[^1];
            float far = Vector3.Distance(transform.position, at), part = Mathf.Min(1f, 2.4f * dt / Mathf.Max(far, 0.05f));
            transform.SetPositionAndRotation(Vector3.Lerp(transform.position, at, part), M.Yaw(Mathf.LerpAngle(Yaw, yaw, part)));
            if (far < 0.06f)
            {
                _trailLeft--;
                if (_trailLeft <= 0 || _trail.Count < 2) _goingBack = false;
                else _trail.RemoveAt(_trail.Count - 1);
            }
            return true;
        }

        void RollOn(float dt)
        {
            float turn = speed * Mathf.Tan(steer) / Base * dt * Mathf.Rad2Deg;
            if (Mathf.Abs(turn) > 0.0001f)
            {
                // turning happens round the rear axle
                Vector3 was = transform.position; float yaw = Yaw;
                Vector3 axle = transform.TransformPoint(0, 0, RearAxle);
                bool free = !Touches(was, yaw);
                Yaw = yaw + turn;
                transform.position += axle - transform.TransformPoint(0, 0, RearAxle);
                if (free && Touches(transform.position, Yaw)) transform.SetPositionAndRotation(was, M.Yaw(yaw));   // its side would swing into a wall
            }
            Vector3 ahead = transform.forward;
            float before = speed, lost = Slide(ahead * (speed * dt), ahead * before);
            if (lost <= 0.05f) return;
            speed = lost > Mathf.Abs(before) * 0.75f ? -Mathf.Sign(before) * Mathf.Min(lost * 0.18f, 1.2f) : before * Mathf.Clamp01(1f - lost / Mathf.Abs(before) * 0.6f);
            if (lost > Hard) Crash(lost);
        }

        static readonly Collider[] Near = new Collider[12];

        /// moves the box as far as it is free, along walls if need be. Returns the speed lost against the hardest thing it met
        float Slide(Vector3 go, Vector3 velocity)
        {
            PushOut();
            float lost = 0f;
            Vector3 half = body.size * 0.5f - Vector3.one * 0.02f;
            for (int i = 0; i < 4 && go.sqrMagnitude > 1e-8f; i++)
            {
                Vector3 dir = go.normalized; float far = go.magnitude;
                Vector3 mid = transform.TransformPoint(body.center);
                if (!Physics.BoxCast(mid, half, dir, out var hit, transform.rotation, far + 0.02f, Layers.VehicleMask, QueryTriggerInteraction.Ignore)) { transform.position += go; break; }
                float step = Mathf.Max(hit.distance - 0.02f, 0f);
                transform.position += dir * Mathf.Min(step, far);
                Vector3 n = hit.normal.Flat();
                if (n.magnitude < 0.3f) { transform.position += dir * Mathf.Max(far - step, 0f); break; }          // a bump in the ground, the wheels take it
                n.Normalize();
                lost = Mathf.Max(lost, -Vector3.Dot(hit.collider.TryGetComponent<Mover>(out var other) ? velocity - other.velocity : velocity, n));
                go = Vector3.ProjectOnPlane(dir * Mathf.Max(far - step, 0f), n).Flat();
            }
            return lost;
        }

        /// out of anything it stands in
        void PushOut()
        {
            for (int round = 0; round < 3; round++)
            {
                int n = Physics.OverlapBoxNonAlloc(transform.TransformPoint(body.center), body.size * 0.5f - Vector3.one * 0.02f, Near, transform.rotation, Layers.VehicleMask, QueryTriggerInteraction.Ignore);
                bool moved = false;
                for (int i = 0; i < n; i++)
                {
                    var c = Near[i];
                    if (!Physics.ComputePenetration(body, transform.position, transform.rotation, c, c.transform.position, c.transform.rotation, out var way, out float far)) continue;
                    way = way.Flat();
                    if (way.magnitude < 0.3f) continue;
                    transform.position += way.normalized * Mathf.Min(far, 0.2f);
                    moved = true;
                }
                if (!moved) return;
            }
        }

        void Crash(float lost)
        {
            knock.PlayAt(knock.clip, 20f * Mathf.Log10(Mathf.Clamp(lost / 7f, 0.25f, 1f)), 0.1f);
            _nose += lost * 0.02f;
            if (driver)
            {
                driver.view.Shake(Mathf.Clamp(lost / 8f, 0.15f, 1f));
                driver.hero.ShowLook("shocked");
                Calm().Forget();
            }
            Crashed?.Invoke(lost);
        }

        async Awaitable Calm() { await Async.Wait(1.3f); if (driver) driver.hero.ShowLook("smug"); }

        /// something in its body there? A little smaller than the body, so that sliding along a wall is allowed
        internal bool Touches(Vector3 at, float yaw)
        {
            Quaternion q = M.Yaw(yaw);
            return Physics.CheckBox(at + q * body.center, body.size * 0.5f - Vector3.one * 0.03f, q, Layers.VehicleMask, QueryTriggerInteraction.Ignore);
        }

        /// height and slope from the ground under the three wheels. The top of a wall is not ground
        void Ride(float much)
        {
            Quaternion flat = M.Yaw(Yaw);
            Vector3 p = transform.position;
            Vector3 F(int i)
            {
                Vector3 at = p + flat * Feelers[i];
                return Physics.Raycast(at + Vector3.up * Reach, Vector3.down, out var hit, Reach + 1.2f, Layers.VehicleMask, QueryTriggerInteraction.Ignore) && hit.point.y < at.y + 0.3f ? hit.point : at;
            }
            Vector3 a = F(0), b = F(1), c = F(2), rear = (b + c) / 2f;
            float y = Mathf.Lerp(rear.y, a.y, -RearAxle / Base);
            transform.position = new Vector3(p.x, Mathf.Lerp(p.y, y, much), p.z);
            Vector3 up = Vector3.Cross(b - a, c - a).normalized;
            if (up.y < 0f) up = -up;
            if (up.y < 0.75f) up = Vector3.up;
            Quaternion tilt = Quaternion.Inverse(flat) * Quaternion.LookRotation(Vector3.ProjectOnPlane(flat * Vector3.forward, up), up);
            shell.localRotation = Quaternion.Slerp(shell.localRotation, tilt * Quaternion.Euler(-_nose * Mathf.Rad2Deg, 0, _roll * Mathf.Rad2Deg), much);
        }

        void Look(float dt)
        {
            _spin = Mathf.Repeat(_spin + speed * dt / Wheel, Mathf.PI * 2f);
            Quaternion roll = Quaternion.AngleAxis(_spin * Mathf.Rad2Deg, Vector3.right), m = model.rotation;
            for (int i = 0; i < 3; i++) wheels[i].rotation = m * (i == 0 ? Quaternion.AngleAxis(steer * Mathf.Rad2Deg, Vector3.up) * roll : roll) * _wheelRest[i];
            handle.rotation = m * Quaternion.AngleAxis(steer * 0.85f * Mathf.Rad2Deg, Column) * _handleRest;
            float soft = 1f - Mathf.Exp(-dt * 5f);
            _roll = Mathf.Lerp(_roll, Mathf.Clamp(speed * speed * Mathf.Tan(steer) / Base * 0.012f, -0.09f, 0.09f), soft);
            _nose = Mathf.Lerp(_nose, 0f, soft);
            bool on = driver;
            shell.localPosition = new Vector3(0, (on ? Mathf.Sin(_t * 71f) * 0.0016f + Mathf.Sin(_t * 43f) * 0.0012f : 0f) + Mathf.Abs(Mathf.Sin(_t * 9f)) * 0.006f * Mathf.Min(Mathf.Abs(speed) / 6f, 1f), 0);
            if (on && !engine.isPlaying) engine.Play();
            else if (!on && engine.isPlaying) engine.Stop();
            float gas = on ? Mathf.Clamp01(Steering.Move.y) : 0f, go = 1f - Mathf.Exp(-dt * 6f);
            _pitchNow = Mathf.Lerp(_pitchNow, 1.05f + Mathf.Abs(speed) / Top * 1.25f + gas * 0.22f, go);
            _loud = Mathf.Lerp(_loud, -9f + 5f * Mathf.Max(gas, Mathf.Abs(speed) / Top), go);
            engine.pitch = _pitchNow;
            engine.volume = Levels.Db(_loud) * Levels.Of(Bus.Sfx);
            var e = dust.emission;
            bool dusty = Mathf.Abs(speed) > 2.5f;
            if (e.enabled != dusty) e.enabled = dusty;
        }

        // --- getting in and out ---------------------------------------------------------------------

        public Awaitable Use(Player p) => driver ? GetOut() : GetIn(p);

        public void Horn()
        {
            peep.PlayAt(peep.clip, 0f, 0.025f);
            Horned?.Invoke(transform.position);
        }

        async Awaitable GetIn(Player p)
        {
            Vector3 me = p.transform.position;
            var door = Vector3.Distance(me, spots[0].transform.position) < Vector3.Distance(me, spots[1].transform.position) ? spots[0] : spots[1];
            if (!await p.GoTo(door.transform)) { p.busy = false; return; }
            var h = p.hero; var l = h.limbs; var t = h.transform;
            p.Ride(this);
            t.SetParent(place, true);
            h.Act("sit", 0.3f).Forget();
            h.ShowLook("smug");
            Vector3 from = t.localPosition; Quaternion turn = t.localRotation;
            await Async.Over(0.45f, k =>
            {
                t.SetLocalPositionAndRotation(Vector3.Lerp(from, new Vector3(0, Seat, 0), k) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * 0.12f), Quaternion.Slerp(turn, Quaternion.identity, k));
                l.feetDown = Seat * k;
            });
            driver = p;
            hold = true;
            await Async.Over(0.25f, k => { l.hand = l.handL = l.grip = k; l.bend = 7f * k; }, Ease.Linear);
            h.Seat = Seat;
            hold = false;
            foreach (var s in spots) s.verb = "EXIT";
            p.interactor.held = door;
            p.view.Ride();
            GotIn?.Invoke();
        }

        async Awaitable GetOut()
        {
            if (_leaving) return;
            _leaving = true;
            while (Mathf.Abs(speed) > 0.1f) await Async.Frame();
            var p = driver;
            if (!FreeSide(out Vector3 side))                          // walls on both sides: drive on a little first
            {
                Horn();
                _leaving = false;
                p.interactor.held = spots[0];
                p.interactor.Refresh();
                return;
            }
            p.interactor.held = null;
            foreach (var s in spots) s.verb = "DRIVE";
            var h = p.hero; var l = h.limbs; var t = h.transform;
            driver = null;
            t.SetParent(null, true);
            p.transform.SetPositionAndRotation(side, M.Yaw(Yaw));
            t.SetParent(p.transform, true);
            h.Idle();
            h.ShowLook("neutral");
            Vector3 from = t.localPosition; Quaternion turn = t.localRotation;
            p.view.Leave();
            Async.Over(0.2f, k => { l.hand = l.handL = l.grip = 1f - k; l.bend = 7f * (1f - k); }, Ease.Linear).Forget();
            await Async.Over(0.45f, k =>
            {
                t.SetLocalPositionAndRotation(Vector3.Lerp(from, Vector3.zero, k) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * 0.12f), Quaternion.Slerp(turn, Quaternion.identity, k));
                l.feetDown = Seat * (1f - k);
            });
            h.Seat = 0f;
            t.localRotation = Quaternion.identity;
            p.LeaveRide();
            _leaving = false;
            GotOut?.Invoke();
        }

        /// a place beside the rickshaw where he fits: the two doors first, then behind it and in front of it
        bool FreeSide(out Vector3 place)
        {
            foreach (Vector3 at in new[] { spots[0].transform.position, spots[1].transform.position, transform.TransformPoint(0, 0, -1.85f), transform.TransformPoint(0, 0, 1.95f) })
            {
                if (!Physics.Raycast(at + Vector3.up * 1.2f, Vector3.down, out var hit, 2.2f, Layers.VehicleMask, QueryTriggerInteraction.Ignore)) continue;
                Vector3 mid = hit.point + Vector3.up * 1.05f;
                if (Physics.CheckCapsule(mid - Vector3.up * 0.37f, mid + Vector3.up * 0.37f, 0.28f, Layers.VehicleMask, QueryTriggerInteraction.Ignore)) continue;
                place = hit.point;
                return true;
            }
            place = default;
            return false;
        }

        /// the player himself goes along inside, so the camera, the marker and the distances stay right
        void CarryDriver()
        {
            driver.transform.SetPositionAndRotation(transform.TransformPoint(0, 0.1f, 0.25f), M.Yaw(Yaw));
            driver.speed = Mathf.Abs(speed);
            var l = driver.hero.limbs;
            Quaternion bar = handle.rotation * Quaternion.Inverse(_handleRest);
            l.handAt = handle.position + bar * Grip;
            l.handLAt = handle.position + bar * new Vector3(-Grip.x, Grip.y, Grip.z);
        }
    }
}
