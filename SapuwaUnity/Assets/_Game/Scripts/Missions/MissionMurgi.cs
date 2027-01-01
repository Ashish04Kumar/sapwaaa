using System;
using UnityEngine;

namespace Sapuwa
{
    /// <summary>
    /// Mission 14, "Murgi Pakdo": Dada's basket fell over and six hens are about. They run from him, come for grain, and whoever
    /// is caught flies into the basket. Then the rooster has his say: run to Dada. Afterwards the hens can be let out again,
    /// against the clock.
    /// </summary>
    [DefaultExecutionOrder(164)]
    public class MissionMurgi : MonoBehaviour
    {
        public const string Id = "M14";
        public static readonly Contest Hunt = new("murgi_hunt", 300, 420, 650);
        const float Shy = 4.2f, Soft = 2.3f;      // metres at which a hen flees from a runner, and from someone who walks slowly
        const float Flies = 6.1f, Breath = 1.7f, Tired = 1.25f;       // metres per second; seconds it flees, and rests
        const float Catch = 0.95f, Leash = 8f;
        const float Smell = 9f, Meal = 5f;        // metres to the grain; seconds until it is eaten
        internal const int Grain = 3;
        const float Chase = 6.3f, Pecks = 0.95f;  // the rooster: faster than a run, slower than a sprint

        public Player player;
        public Keeper keeper;
        public Interactable dada, pen, hand;      // at the shop; at the basket; the grain in his pocket
        public Transform basket, grain, mark, ring;      // ring: before the shop
        public Bird[] hens;
        public Bird cock;

        internal class Hen { public Bird b; public Vector3 home, way; public float flee, rest, turn, idle; public bool had; }
        internal Hen[] _hens = Array.Empty<Hen>();
        internal int _left, _handful, _pecked;
        internal float _time, _meal;
        internal bool _flees;                     // from the rooster
        float _pause, _cried;
        bool _busy;
        Vector3 _cockAt;

        static bool On => Missions.IsOn(Id, "hens") || Missions.IsRunning(Hunt.id);

        void Start()
        {
            _hens = Array.ConvertAll(hens, b => new Hen { b = b, home = b.transform.position });
            _cockAt = cock.transform.position;
            dada.instead = Begin;
            pen.instead = Again;
            hand.normal = Throw;
            hand.transform.SetParent(player.transform, false);
            hand.lead = -2f;                      // anything else that can be used goes first
            InTheBasket();
            Missions.StepChanged += SetUp;
            SetUp();
        }

        void OnDestroy() => Missions.StepChanged -= SetUp;

        void SetUp()
        {
            dada.usable = Missions.IsNew(Id);
            pen.usable = Save.Done(Id) && Missions.Running == null;
            hand.usable = On && _handful > 0;
            ring.gameObject.SetActive(Missions.IsOn(Id, "murga"));
            if (!On && !_busy && !Missions.IsRunning(Id)) InTheBasket();
        }

        /// where they live: three beside each other under the basket, the rest on the other side, the rooster on top of it
        void InTheBasket()
        {
            for (int i = 0; i < _hens.Length; i++) { _hens[i].had = true; Sit(_hens[i].b, i); }
            cock.gameObject.SetActive(true);
            cock.speed = cock.flap = 0f;
            cock.transform.SetPositionAndRotation(basket.position + Vector3.up * 0.66f, M.Yaw(200f));
            cock.transform.localScale = Vector3.one * 1.15f;
        }

        Vector3 Place(int i) => basket.position + M.Yaw(i * 60f) * Vector3.forward * 0.31f;

        void Sit(Bird b, int i)
        {
            b.speed = b.flap = 0f;
            b.transform.SetPositionAndRotation(Place(i), M.Yaw(i * 60f + 100f));
            b.transform.localScale = Vector3.one * 0.9f;
        }

        void Out()
        {
            _left = _hens.Length; _handful = Grain; _meal = 0f;
            grain.gameObject.SetActive(false);
            for (int i = 0; i < _hens.Length; i++)
            {
                var h = _hens[i];
                h.had = false; h.flee = h.rest = 0f; h.idle = i * 0.4f;
                h.b.transform.SetPositionAndRotation(h.home, M.Yaw(i * 77f));
                h.b.transform.localScale = Vector3.one * 1.6f;
            }
            cock.gameObject.SetActive(false);
        }

        void Note() => Missions.SetNote($"  ({_left} left)" + (Missions.IsRunning(Hunt.id) ? "  ·  " + Hunt.Aim : _handful > 0 ? $"  ·  {_handful} x daana" : ""));

        static void Say(string talk) => Game.I.dialogue.Play(talk, true).Forget();

        // --- the hens -------------------------------------------------------------------------------

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            if (_flees) { Rooster(dt); return; }
            if (!On || _busy) return;
            if (Missions.IsRunning(Hunt.id))
            {
                Missions.Clock = _time += dt;
                if (_time > Hunt.TooLate) { Over(false).Forget(); return; }
            }
            if (_meal > 0f && (_meal -= dt) <= 0f) grain.gameObject.SetActive(false);
            Vector3 me = player.transform.position;
            float near = float.MaxValue;
            foreach (var h in _hens)
            {
                if (h.had) continue;
                float away = M.FlatDistance(h.b.transform.position, me);
                if (away < near) { near = away; mark.position = h.b.transform.position; }
                if (away < Catch && !player.busy) { Take(h).Forget(); continue; }
                Live(h, me, away, dt);
            }
        }

        void Live(Hen h, Vector3 me, float away, float dt)
        {
            Transform t = h.b.transform;
            Vector3 at = t.position;
            float food = _meal > 0f ? M.FlatDistance(at, grain.position) : 99f;
            float shy = player.riding ? 6f : player.speed < 0.3f ? 0f : player.speed < 2.2f ? Soft : Shy;
            if (food < Smell) shy = 1.05f;        // nothing in the world but the grain
            h.rest -= dt;
            if (h.rest <= 0f && h.flee <= 0f && away < shy)
            {
                h.flee = Breath; h.turn = 0f;
                h.b.Cry();
                if (away < 3.5f && Time.time - _cried > 9f) { _cried = Time.time; Say("m14_flee"); }
            }
            Vector3 go = Vector3.zero; float pace = 0f;
            if (h.flee > 0f)
            {
                // away from him in a zigzag, but not out of its corner of the village
                if ((h.turn -= dt) <= 0f)
                {
                    h.turn = UnityEngine.Random.Range(0.35f, 0.6f);
                    Vector3 off = (at - me).Flat().normalized, home = (h.home - at).Flat();
                    h.way = Free(at, M.Yaw(UnityEngine.Random.Range(-48f, 48f)) * (off + home * (home.magnitude / (Leash * Leash))).normalized);
                }
                go = h.way; pace = Flies * Mathf.Clamp01(h.flee * 3f);
                if ((h.flee -= dt) <= 0f) h.rest = Tired;
            }
            else if (food < Smell)
            {
                if (food > 0.45f) { go = Free(at, (grain.position - at).Flat().normalized, Mathf.Min(food, 2f)); pace = 2.6f; }
            }
            else if (h.rest <= 0f)
            {
                // a few steps, then pecking
                if ((h.idle -= dt) < -1.2f) { h.idle = UnityEngine.Random.Range(1.5f, 4f); Vector3 home = (h.home - at).Flat(); h.way = Free(at, (M.Yaw(UnityEngine.Random.Range(0f, 360f)) * Vector3.forward + home * 0.3f).normalized); }
                if (h.idle < 0f) { go = h.way; pace = 0.7f; }
            }
            bool moves = pace > 0f && go != Vector3.zero;
            h.b.speed = Mathf.MoveTowards(h.b.speed, moves ? pace : 0f, 22f * dt);
            h.b.flap = Mathf.MoveTowards(h.b.flap, h.flee > 0f ? 0.8f : 0f, 5f * dt);
            h.b.peck = Mathf.MoveTowards(h.b.peck, !moves && h.rest <= 0f ? 1f : 0f, 4f * dt);
            if (!moves) return;
            t.rotation = M.Yaw(Mathf.MoveTowardsAngle(t.eulerAngles.y, M.Yaw(go), 720f * dt));
            at += go * (h.b.speed * dt);
            t.position = Grounded(at);
        }

        static Vector3 Grounded(Vector3 at)
        {
            if (Physics.Raycast(new Vector3(at.x, 1.3f, at.z), Vector3.down, out var hit, 3f, Layers.VehicleMask, QueryTriggerInteraction.Ignore) && hit.point.y < 0.5f) at.y = hit.point.y;
            return at;
        }

        static readonly float[] Turns = { 0f, 40f, -40f, 80f, -80f, 120f, -120f, 180f };
        /// this way, or beside whatever stands there
        static Vector3 Free(Vector3 at, Vector3 way, float ahead = 2f)
        {
            foreach (float turn in Turns)
            {
                Vector3 w = M.Yaw(turn) * way;
                if (!Physics.SphereCast(at.Flat() + Vector3.up * 0.75f, 0.4f, w, out _, ahead, Layers.VehicleMask, QueryTriggerInteraction.Ignore)) return w;
            }
            return Vector3.zero;
        }

        async Awaitable Take(Hen h)
        {
            h.had = true;
            _left--;
            int mine = Array.IndexOf(_hens, h);
            bool race = Missions.IsRunning(Hunt.id);
            if (race && _left == 0) _busy = true;                 // the clock stands
            h.b.Cry(1.15f);
            var l = player.hero.limbs;
            Transform t = h.b.transform;
            Vector3 from = t.position;
            if (_left > 0) { Note(); if (!race) Say("m14_got" + (_hens.Length - _left)); }
            await Async.Over(0.2f, k => { l.handAt = t.position + Vector3.up * 0.2f; l.hand = k; t.position = Vector3.Lerp(from, player.hero.MiddleR.position, k); }, Ease.Linear);
            Async.Over(0.3f, k => l.hand = 1f - k, Ease.Linear).Forget();
            // thrown like a ball, whatever the distance
            Vector3 to = Place(mine) + Vector3.up * 0.05f;
            Basket(h.b, to, mine).Forget();
            if (_left > 0) return;
            if (race) { Over(true).Forget(); return; }
            Missions.SetNote("");
            await Angry();
        }

        async Awaitable Basket(Bird b, Vector3 to, int i)
        {
            await b.Fly(to, 5f + M.FlatDistance(b.transform.position, to) * 0.12f, 1.5f);
            Sit(b, i);
        }

        async Awaitable Throw(Player p)
        {
            if (!On || _handful <= 0) return;
            p.busy = true;
            _handful--;
            Vector3 at = p.transform.position + p.transform.forward * 2.4f;
            if (Physics.SphereCast(p.transform.position + Vector3.up, 0.3f, p.transform.forward, out var hit, 2.4f, Layers.SolidMask, QueryTriggerInteraction.Ignore)) at = p.transform.position + p.transform.forward * Mathf.Max(hit.distance - 0.3f, 0.5f);
            p.hero.Act("throw").Forget();
            await Async.Wait(0.55f);
            grain.position = Grounded(at);
            grain.gameObject.SetActive(true);
            _meal = Meal;
            p.busy = false;
            Note();
            if (!Missions.IsRunning(Hunt.id)) Say("m14_daana");
        }

        // --- the rooster ----------------------------------------------------------------------------

        async Awaitable Angry()
        {
            _busy = true;
            await Async.Wait(1.1f);
            // from behind, some metres away, where there is room
            Vector3 me = player.transform.position, at = _cockAt;
            float far = -1f;
            for (int k = 0; k < 16; k++)
            {
                Vector3 p = Grounded(me + M.Yaw(k * 22.5f) * Vector3.forward * 9f);
                if (Mathf.Abs(p.x) > 21f || p.z < -11f || p.z > 46f || Physics.CheckSphere(p + Vector3.up * 0.9f, 0.6f, Layers.VehicleMask, QueryTriggerInteraction.Ignore)) continue;
                float d = M.FlatDistance(p, ring.position);
                if (d > far) { far = d; at = p; }
            }
            cock.gameObject.SetActive(true);
            cock.transform.SetPositionAndRotation(at, M.Yaw(M.Yaw(me - at)));
            cock.transform.localScale = Vector3.one * 1.9f;
            cock.Cry(0.6f);
            _pecked = 0; _pause = 1.4f;
            Missions.Go("murga");
            _flees = true;
            _busy = false;
            Say("m14_raja");
        }

        void Rooster(float dt)
        {
            Transform t = cock.transform;
            Vector3 me = player.transform.position, at = t.position;
            float away = M.FlatDistance(me, at);
            _pause -= dt;
            bool runs = _pause <= 0f;
            cock.flap = Mathf.MoveTowards(cock.flap, runs ? 0.7f : 0.1f, 4f * dt);
            cock.speed = Mathf.MoveTowards(cock.speed, runs ? away > 14f ? Chase + 2f : Chase : 0f, 14f * dt);
            // what stands behind Sapuwa does not matter
            Vector3 go = away < 1.4f ? (me - at).Flat().normalized : Free(at, (me - at).Flat().normalized, Mathf.Min(2f, away - 0.6f));
            if (go != Vector3.zero) t.rotation = M.Yaw(Mathf.MoveTowardsAngle(t.eulerAngles.y, M.Yaw(go), 500f * dt));
            if (runs) t.position = Grounded(at + go * (Mathf.Min(cock.speed * dt, Mathf.Max(away - 0.6f, 0f))));
            if (runs && away < Pecks && !player.busy)
            {
                _pecked++;
                _pause = 2.4f;
                cock.Cry(0.7f);
                player.view.Shake(0.5f);
                player.hero.ShowLook("shocked");
                Say("m14_peck");
            }
            if (M.FlatDistance(me, ring.position) < 2.6f && !player.busy) Home().Forget();
        }

        async Awaitable Home()
        {
            _flees = false; _busy = true;
            player.busy = true;
            cock.speed = 0f; cock.flap = 0f;
            bool good = _pecked == 0;
            await player.GoTo(dada.transform);
            await keeper.Scene(player, good ? "m14_end_good" : "m14_end");
            var hud = Game.I.hud;
            await hud.Fade(true);
            _busy = false;
            Missions.Complete(good ? Missions.Running.bonus : 0);
            InTheBasket();
            await hud.Fade(false);
            player.busy = false;
        }

        // --- beginnings and ends --------------------------------------------------------------------

        async Awaitable Begin(Player p)
        {
            if (await p.GoTo(dada.transform))
            {
                await keeper.Scene(p, "m14_start");
                Out();
                Missions.Start(Id);
                Note();
            }
            p.busy = false;
        }

        async Awaitable Again(Player p)
        {
            if (await p.GoTo(pen.transform))
            {
                await Game.I.dialogue.Play("murgi_go");
                var hud = Game.I.hud;
                await hud.Fade(true);
                Out();
                _time = 0f;
                Missions.Start(Hunt.id);
                Missions.Clock = 0f;
                Note();
                await hud.Fade(false);
            }
            p.busy = false;
        }

        async Awaitable Over(bool all)
        {
            _busy = true;
            hand.usable = false;
            float time = _time;
            await Async.Wait(all ? 1.7f : 0.1f);
            string talk = Hunt.Finish(all, time);
            _busy = false;
            InTheBasket();
            Say(talk);
        }
    }
}
