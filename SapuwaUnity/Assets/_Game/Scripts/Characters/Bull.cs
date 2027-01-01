using System;
using UnityEngine;

namespace Sapuwa
{
    /// <summary>Bholu. Watches Sapuwa, snorts back when spoken to, drinks, and plays Ludo with his nose.</summary>
    [DefaultExecutionOrder(100)]
    public class Bull : MonoBehaviour, IActor
    {
        public static readonly Vector3 NoseDown = new(0.01f, 0f, 1.15f);     // where the nose ends up when he drinks, in his own space
        const float Stretch = 0.027f, Far = 6f, Most = 43f;                   // the neck gets longer at each joint; metres; degrees to either side

        static readonly string[] Bones = { "DEF-spine.009_06", "DEF-spine.010_07", "DEF-spine.011_08", "DEF-spine.012_09" };
        static readonly float[] Part = { 0f, 0.3f, 0.35f, 0.35f }, DrinkTurn = { 70f, 0f, 0f, -30f };

        public Body body;
        public Interactable spot;
        public AudioSource voice, gulp;
        public AudioClip shortSnort;

        [NonSerialized] public Transform watch;
        [NonSerialized] public float shake;       // 1 = a hard snort, fades by itself
        [NonSerialized] public float drink;       // 1 = nose down in the bucket
        [NonSerialized] public float nod;         // 1 = head low, as over a table; 1.4 = nose almost on it
        readonly Transform[] _bones = new Transform[4];
        float _yaw, _pitch, _t;

        void Awake()
        {
            for (int i = 0; i < 4; i++) _bones[i] = body.Touch(Bones[i]);
            spot.normal = async p => await Talk(p, "bull");
        }

        void OnEnable() => AutoRickshaw.Horned += Hear;
        void OnDisable() => AutoRickshaw.Horned -= Hear;

        void Start()
        {
            body.Play("idle", 0f);
            Game.I.dialogue.Join("Bholu", this);
            if (!watch) watch = Game.I.player.transform;
        }

        void Hear(Vector3 from)
        {
            if (Vector3.Distance(from, transform.position) > 9f || voice.isPlaying) return;
            Answer().Forget();
        }

        async Awaitable Answer()
        {
            await Async.Wait(0.7f);
            Snort(shortSnort, false);
        }

        /// walk up to him and have this talk. False if the way was blocked.
        public async Awaitable<bool> Talk(Player p, string which)
        {
            bool there = await p.GoTo(spot.transform);
            if (there)
            {
                Vector3 mid = Vector3.Lerp(p.transform.position, transform.TransformPoint(new Vector3(0, 0, 1f)), 0.42f);
                p.view.Frame(p.Yaw + 180f + 54.4f, 3.4f, 2.7f, new Vector3(mid.x, p.transform.position.y + 1.25f, mid.z));
                await Game.I.dialogue.Play(which);
                p.view.Release();
            }
            p.busy = false;
            return there;
        }

        // --- moving ---------------------------------------------------------------------------------

        public const float WalkStride = 1.3f, TrotStride = 3.35f;       // metres per second at which his feet do not slide
        public bool Walking { get; private set; }
        public float Yaw { get => transform.eulerAngles.y; set => transform.rotation = M.Yaw(value); }
        float _speed;

        /// Straight to a place, round Sapuwa if he stands there. "on": he will go on from there and does not slow down.
        public async Awaitable Go(Vector3 to, float pace, bool on = false)
        {
            Walking = true;
            Transform me = Game.I.player.transform;
            while (M.FlatDistance(transform.position, to) > (on ? 0.5f : 0.06f))
            {
                float dt = Time.deltaTime;
                Vector3 left = (to - transform.position).Flat(), way = left.normalized, him = (me.position - transform.position).Flat();
                float ahead = Vector3.Dot(him, way), aside = Vector3.Dot(him, new Vector3(way.z, 0, -way.x));
                if (ahead > 0f && ahead < Mathf.Min(3f, left.magnitude + 0.5f) && Mathf.Abs(aside) < 1.1f)
                    way = (way - new Vector3(way.z, 0, -way.x) * ((aside < 0f ? -1f : 1f) * (1.1f - Mathf.Abs(aside)) * 0.9f)).normalized;
                float want = M.Yaw(way), off = Mathf.Abs(Mathf.DeltaAngle(Yaw, want));
                Yaw = Mathf.MoveTowardsAngle(Yaw, want, 230f * dt);
                float top = off > 60f ? 0.4f : off > 25f ? pace * 0.5f : pace;
                _speed = Mathf.MoveTowards(_speed, on ? top : Mathf.Min(top, 0.3f + left.magnitude * 2.2f), 6f * dt);
                float step = Mathf.Min(_speed * dt, left.magnitude);
                Put(transform.position + (left.magnitude < 0.6f && !on ? left.normalized : transform.forward) * step);
                Step(_speed);
                await Async.Frame();
            }
            if (on) return;
            _speed = 0f;
            Step(0f);
            Walking = false;
        }

        /// one step of a chase; call it in every frame, and Halt() at the end
        public void Chase(Vector3 to, float pace)
        {
            Walking = true;
            float dt = Time.deltaTime;
            Vector3 left = (to - transform.position).Flat();
            float want = M.Yaw(left), off = Mathf.Abs(Mathf.DeltaAngle(Yaw, want));
            if (left.magnitude > 0.2f) Yaw = Mathf.MoveTowardsAngle(Yaw, want, 260f * dt);
            _speed = Mathf.MoveTowards(_speed, off > 60f ? Mathf.Min(pace, 1.2f) : pace, 7f * dt);
            Put(transform.position + transform.forward * Mathf.Min(_speed * dt, left.magnitude));
            Step(_speed);
        }

        /// one frame of a run along a given way, before the cart
        public void Trot(Vector3 at, float yaw, float pace) { Walking = pace > 0.1f; _speed = pace; Put(at); Yaw = yaw; Step(pace); }

        public void Halt() { _speed = 0f; Step(0f); Walking = false; }

        /// at once to a place, when nobody can see it
        public void PutAt(Vector3 at, float yaw) { Put(at); Yaw = yaw; Halt(); }

        public async Awaitable Turn(float yaw)
        {
            float from = Yaw, by = Mathf.DeltaAngle(from, yaw);
            if (Mathf.Abs(by) > 20f) Step(0.7f);
            await Async.Over(Mathf.Abs(by) / 170f + 0.1f, k => Yaw = from + by * k);
            Step(0f);
        }

        /// at once to a place, standing on the ground there
        public void Put(Vector3 at)
        {
            if (Physics.Raycast(new Vector3(at.x, 1.6f, at.z), Vector3.down, out var hit, 4f, Layers.CameraMask, QueryTriggerInteraction.Ignore) && hit.point.y < 0.45f) at.y = hit.point.y;
            transform.position = at;
        }

        void Step(float speed)
        {
            bool trot = speed > 1.7f, walk = speed > 0.12f;
            body.Pace = trot ? Mathf.Clamp(speed / TrotStride, 0.5f, 1.6f) : walk ? Mathf.Clamp(speed / WalkStride, 0.4f, 2f) : 1f;
            body.Play(trot ? "trot" : walk ? "walk" : "idle", 0.2f);
        }

        /// empties a bucket that stands under his nose
        public async Awaitable Drink(WaterBucket b)
        {
            await Async.To(0f, 1f, 0.8f, v => drink = v);
            gulp.PlayAt(gulp.clip, 6f);
            gulp.pitch = 0.6f;
            await Async.To(b.Fill, 0.04f, 2.6f, v => b.Fill = v);
            gulp.Stop();
            await Async.To(1f, 0f, 0.7f, v => drink = v);
        }

        public void Snort(bool hard) => Snort(shortSnort, hard);

        void Snort(AudioClip c, bool hard)
        {
            if (c) voice.PlayAt(c);
            shake = hard ? 1.6f : 1f;
        }

        // --- speaking (called by Dialogue) ---
        public void SayBegin(DialogueLine line) => Snort(line.sound, line.hard);
        public void SayMouth(float jaw, float wide, float narrow) { }
        public void SayEnd() { }
        public void ShowLook(string look) { }

        void LateUpdate()
        {
            body.Keep();
            float dt = Time.deltaTime;
            float wantYaw = 0f, wantPitch = 0f;
            if (watch)
            {
                Vector3 p = transform.InverseTransformPoint(watch.position + Vector3.up * 1.45f);
                float ahead = p.z - 0.9f, d = new Vector2(p.x, ahead).magnitude;
                if (d < Far && p.z > -0.6f)
                {
                    wantYaw = Mathf.Clamp(Mathf.Atan2(p.x, ahead) * Mathf.Rad2Deg, -Most, Most);
                    wantPitch = Mathf.Clamp(Mathf.Atan2(p.y - 1.25f, d), -0.3f, 0.3f) * Mathf.Rad2Deg;
                }
            }
            float soft = 1f - Mathf.Exp(-dt * 3f);
            _yaw = Mathf.Lerp(_yaw, wantYaw, soft);
            _pitch = Mathf.Lerp(_pitch, wantPitch, soft);
            shake = Mathf.Max(shake - dt * 0.9f, 0f);
            _t += dt;
            float yaw = _yaw + Mathf.Sin(_t * 24f) * 9.2f * shake;
            float pitch = _pitch - 20f * Mathf.Sin(Mathf.Min(shake, 1f) * Mathf.PI) - nod * 54.4f;
            yaw = Mathf.Lerp(yaw, 0f, drink);
            pitch = Mathf.Lerp(pitch, Mathf.Sin(_t * 5f) * 2.9f, drink);        // small sips
            Vector3 up = Vector3.up, right = transform.right;
            for (int i = 0; i < 4; i++)
            {
                var b = _bones[i];
                if (drink > 0f && Part[i] > 0f) b.position += (b.position - b.parent.position).normalized * (Stretch * drink);
                b.rotation = Quaternion.AngleAxis(yaw * Part[i], up) * Quaternion.AngleAxis(-pitch * Part[i] + DrinkTurn[i] * drink, right) * b.rotation;
            }
        }
    }
}
