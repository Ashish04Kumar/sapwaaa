using System;
using UnityEngine;

namespace Sapuwa
{
    /// <summary>
    /// Mission 6, "VIP Savaari": Sheru sits in the back of the rickshaw and wants to see the village. Knocks and too much wind
    /// ruin his hair; when nothing is left of it, he walks home. Good hair at the end brings a little more.
    /// </summary>
    [DefaultExecutionOrder(50)]
    public class MissionRide : MonoBehaviour
    {
        const string Id = "M06";
        internal const float Windy = 9f;          // metres per second; slower than this the hair does not mind
        const float Good = 0.7f;                  // so much hair at the end is worth the bonus
        const float Ring = 2.5f;                  // metres
        internal static readonly Vector3 Seat = new(0.17f, 0.215f, -0.41f);     // his feet, as if he sat on a chair, in the space of the shell
        const float Floor = 0.10f;                // the floor is so much higher than that
        static readonly string[] Stops = { "shop", "tank", "fan" };

        public Player player;
        public Sheru sheru;
        public AutoRickshaw auto;
        public Keeper keeper;
        public Bull bull;
        public Transform[] rings;                 // on the ground, one for each stop

        internal bool _in, _moving;
        internal float _hair = 1f;
        bool _tried;
        float _quiet;

        void Start()
        {
            auto.Crashed += Knocked;
            auto.GotIn += () => { if (Missions.IsOn(Id, "fetch")) Missions.Go("pick"); };
            auto.GotOut += () =>
            {
                if (Missions.IsOn(Id, "pick") && !_moving) Missions.Go("fetch");
                else if (_in && Missions.IsRunning(Id)) Say("m06_left");
            };
            AutoRickshaw.Horned += Horn;
            Missions.StepChanged += SetUp;
            SetUp();
        }

        void OnDestroy() { Missions.StepChanged -= SetUp; AutoRickshaw.Horned -= Horn; }

        void SetUp()
        {
            if (Missions.IsNew(Id)) sheru.spot.instead = Begin;
            for (int i = 0; i < rings.Length; i++) rings[i].gameObject.SetActive(Missions.IsOn(Id, Stops[i]));
        }

        /// it stands, and nobody gets out in the middle of a scene
        void Hold(bool on)
        {
            auto.hold = on;
            if (auto.driver) player.interactor.held = on ? null : auto.spots[0];
        }

        static void Say(string talk) { Game.I.dialogue.Play(talk, true).Forget(); }

        async Awaitable Begin(Player p)
        {
            if (await p.GoTo(sheru.spot.transform))
            {
                await sheru.Scene(p, _tried ? "m06_again" : "m06_start");
                _tried = true;
                Missions.Start(Id);
            }
            p.busy = false;
        }

        // --- on the way -----------------------------------------------------------------------------

        void Update()
        {
            if (!Missions.IsRunning(Id) || _moving) return;
            float dt = Time.deltaTime, v = Mathf.Abs(auto.speed);
            _quiet -= dt;
            if (!_in)
            {
                if (Missions.Step.id == "pick" && auto.driver && !sheru.Walking && v < 0.4f && M.FlatDistance(auto.transform.position, sheru.transform.position) < 5f) GetIn().Forget();
                return;
            }
            if (v > Windy && !auto.hold)
            {
                Hair(-(v - Windy) * 0.028f * dt);
                if (_quiet < 0f && !_moving) { _quiet = 9f; Say("m06_wind"); }
            }
            int i = Array.IndexOf(Stops, Missions.Step.id);
            if (i is 0 or 1 && auto.driver && v < 0.5f && Inside(i)) Stop(i).Forget();
        }

        bool Inside(int i) => M.FlatDistance(auto.transform.position, rings[i].position) < Ring;

        void Knocked(float hard)
        {
            if (!_in || _moving || !Missions.IsRunning(Id)) return;
            Hair(-Mathf.Clamp(hard * 0.06f, 0.1f, 0.5f));
            _quiet = 5f;
            sheru.Feel("scared");
            if (!_moving) Say("m06_knock");
        }

        void Hair(float by)
        {
            _hair = Mathf.Clamp01(_hair + by);
            Missions.Meter = _hair;
            if (_hair <= 0f) Lost().Forget();
        }

        void Horn(Vector3 at)
        {
            if (_in && !_moving && Missions.IsOn(Id, "fan") && auto.driver && Mathf.Abs(auto.speed) < 1.5f && Inside(2)) Fan().Forget();
        }

        // --- scenes; the rickshaw stands still meanwhile ----------------------------------------------

        async Awaitable GetIn()
        {
            _moving = true;
            Hold(true);
            sheru.taken = true;
            var d = Game.I.dialogue;
            Vector3 at = auto.transform.InverseTransformPoint(sheru.transform.position);
            float side = at.x < 0f ? -1f : 1f;
            Vector3 door = new(side * 1.12f, 0, -0.55f);
            if (Mathf.Abs(at.x) < 1f) await sheru.WalkTo(auto.transform.TransformPoint(side * 1.5f, 0, Mathf.Clamp(at.z, -2f, 2f)), sheru.Yaw, 2f);      // round the corner first
            await sheru.WalkTo(auto.transform.TransformPoint(door), auto.transform.eulerAngles.y - side * 60f, 2f);
            await sheru.Sit(auto.shell, Seat, Floor);
            _in = true;
            _hair = Missions.Meter = 1f;
            Missions.Least = Good;
            _quiet = 6f;
            Hold(false);
            _moving = false;
            Missions.Go("shop");
            await d.Room("m06_in");
            Say("m06_in");
        }

        async Awaitable Stop(int i)
        {
            _moving = true;
            Hold(true);
            await Talk(i == 0 ? "m06_shop" : "m06_tank");
            Missions.Go(Stops[i + 1]);
            Hold(false);
            _moving = false;
        }

        async Awaitable Fan()
        {
            _moving = true;
            Hold(true);
            player.view.Frame(M.Yaw(bull.transform.position - auto.transform.position), 4f, 4f, bull.transform.position + Vector3.up * 1.2f);
            await Async.Wait(1.7f);                                   // Bholu answers a horn by himself
            await Talk("m06_fan");
            Missions.Go("end");
            // out on the side where he lives, if there is room
            float side = auto.transform.InverseTransformPoint(sheru.HomeAt).x < 0f ? -1f : 1f;
            if (!Free(side) && Free(-side)) side = -side;
            Vector3 out_ = auto.transform.TransformPoint(side * 1.35f, 0, -0.1f);
            _in = false;
            player.view.Frame(auto.transform.eulerAngles.y + 180f + side * 46f, 3f, 3f, Vector3.Lerp(out_, player.transform.position, 0.45f) + Vector3.up * 1.25f);
            await sheru.StandUp(out_, auto.transform.eulerAngles.y + 90f * side);
            await sheru.Turn(M.Yaw(auto.transform.TransformPoint(0, 0, 0.75f) - out_));
            bool good = _hair >= Good;
            await Game.I.dialogue.Play(good ? "m06_end_good" : "m06_end");
            player.view.Release();
            sheru.taken = false;
            sheru.solid.enabled = sheru.spot.usable = true;
            sheru.Show("fold_arms");
            Missions.Complete(good ? Missions.Running.bonus : 0);
            Hold(false);
            _moving = false;
            sheru.GoHome().Forget();
        }

        bool Free(float side)
        {
            Vector3 at = auto.transform.TransformPoint(side * 1.35f, 0, -0.1f);
            return !Physics.CheckCapsule(at + Vector3.up * 0.7f, at + Vector3.up * 1.4f, 0.32f, Layers.VehicleMask, QueryTriggerInteraction.Ignore);
        }

        /// the picture shows whoever speaks
        async Awaitable Talk(string talk)
        {
            var d = Game.I.dialogue;
            await d.Room(talk);
            float yaw = auto.transform.eulerAngles.y;
            void Cut(string who, string text)
            {
                if (text == "") return;
                if (who == Keeper.Name)
                {
                    Vector3 he = keeper.transform.position + Vector3.up * 1.5f;
                    player.view.Frame(M.Yaw(-keeper.transform.forward) + 18f, 3f, 2.1f, he);
                }
                else if (who == Sheru.Name) player.view.Frame(yaw + 180f + 68f, -5f, 2.3f, auto.transform.TransformPoint(0.1f, 1.27f, -0.4f));      // from below, or the roof hides his face
                else player.view.Frame(yaw + 180f - 68f, -5f, 2.2f, auto.transform.TransformPoint(0, 1.27f, 0.2f));
            }
            d.LineStarted += Cut;
            try { await d.Play(talk); }
            finally { d.LineStarted -= Cut; }
            player.view.Release();
        }

        async Awaitable Lost()
        {
            _moving = true;
            Hold(true);
            while (Mathf.Abs(auto.speed) > 0.1f || player.busy && !player.riding) await Async.Frame();
            await Talk("m06_fail");
            var hud = Game.I.hud;
            await hud.Fade(true);
            await sheru.StandUp(sheru.HomeAt, sheru.HomeYaw);
            sheru.BeHome();
            _in = false;
            await hud.Fade(false);
            Hold(false);
            _moving = false;
            Missions.Fail();
        }
    }
}
