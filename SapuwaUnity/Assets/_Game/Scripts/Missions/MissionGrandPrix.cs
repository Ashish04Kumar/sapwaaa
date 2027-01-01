using UnityEngine;

namespace Sapuwa
{
    /// <summary>
    /// Mission 13, "Village Grand Prix": three laps in the rickshaw against Sheru on a cart, drawn by Bholu. Bholu makes one
    /// stop for grass, and a horn close behind him makes him wonder for a moment. Each lost race makes him a little slower.
    /// </summary>
    [DefaultExecutionOrder(162)]                  // Sheru belongs to whoever comes last
    public class MissionGrandPrix : MonoBehaviour
    {
        public const string Id = "M13";
        internal const int Laps = 3;
        const float Top = 7.6f;                   // Bholu, metres per second
        const float Near = 9f, Rest = 14f;        // a horn: metres, seconds until he minds it again
        internal const float Before = 2.6f, Aside = 1.25f;       // the places before the line

        public Player player;
        public Sheru sheru;
        public AutoRickshaw auto;
        public Bull bull;
        public BullCart cart;
        public RaceTrack track;
        public Transform line;                    // chalk

        internal bool _racing, _ahead;
        internal float _stop;                     // seconds he still stands
        bool _ate;
        int _lost;
        float _deaf, _quiet, _led;

        void Start()
        {
            AutoRickshaw.Horned += Horn;
            Missions.StepChanged += SetUp;
            SetUp();
        }

        void OnDestroy() { Missions.StepChanged -= SetUp; AutoRickshaw.Horned -= Horn; }

        void SetUp()
        {
            if (Missions.IsNew(Id)) sheru.spot.instead = Begin;
        }

        static void Say(string talk) => Game.I.dialogue.Play(talk, true).Forget();

        // --- to the line ----------------------------------------------------------------------------

        async Awaitable Begin(Player p)
        {
            if (!await p.GoTo(sheru.spot.transform)) { p.busy = false; return; }
            await sheru.Scene(p, _lost > 0 ? "m13_again" : "m13_start");
            var hud = Game.I.hud;
            await hud.Fade(true);
            Missions.Start(Id);
            line.gameObject.SetActive(true);
            cart.Line(track, -Before, Aside);
            await Seat(p, auto, track, -Aside);
            Note();
            p.view.Frame(track.YawAt(0f) + 180f - 62f, 7f, 6.2f, cart.cart.position + cart.cart.forward * 1.4f + Vector3.up * 1.2f);
            await hud.Fade(false);
            await Game.I.dialogue.Play("m13_count");
            p.view.Release();
            _stop = _deaf = _led = 0f; _quiet = 7f;
            _ate = _ahead = false;
            _racing = true;
            Go(p, auto);
            Say("m13_go");
        }

        /// into the rickshaw before the line, while it is dark. Nobody gets out before the race is over.
        internal static async Awaitable Seat(Player p, AutoRickshaw auto, RaceTrack track, float side, int laps = Laps, bool back = false)
        {
            track.Begin(laps, back);
            Vector3 right = M.Yaw(track.YawAt(-Before)) * Vector3.right;
            auto.StandAt(track.At(-Before) + right * side, M.Yaw(track.YawAt(-Before)));
            var door = auto.spots[0].transform;
            while (!p.riding)
            {
                p.Put(door.position, door.eulerAngles.y);
                p.busy = true;
                await auto.Use(p);
            }
            auto.Freeze(true);
            p.view.Snap();
        }

        internal static void Go(Player p, AutoRickshaw auto)
        {
            auto.Freeze(false);
            p.interactor.held = null;
            p.view.Snap();
        }

        // --- the race -------------------------------------------------------------------------------

        void Note() => Missions.SetNote($"  ·  lap {Mathf.Min(track.Lap + 1, Laps)} of {Laps}  ·  {(_ahead ? "1st" : "2nd")}");

        void Horn(Vector3 at)
        {
            if (!_racing || _deaf > 0f || Vector3.Distance(at, bull.transform.position) > Near) return;
            _deaf = Rest;
            _stop = Mathf.Max(_stop, 1.3f);
        }

        void Update()
        {
            if (!_racing) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            _deaf -= dt; _quiet -= dt;
            int lap = track.Lap;
            if (track.Follow(auto.transform.position)) Note();
            if (track.Lap > lap && track.Lap < Laps) Say(track.Lap == Laps - 1 ? "m13_last" : "m13_lap");
            float lead = track.Metres - cart._s;
            Pull(dt, lead);
            // who is first; a little lead does not count, or the word on the screen would flicker
            bool ahead = _ahead ? lead > -1f : lead > 2f;
            _led = ahead == _ahead ? 0f : _led + dt;
            if (_led > 0.5f)
            {
                _ahead = ahead; _led = 0f;
                Note();
                if (_quiet <= 0f) { _quiet = 9f; Say(ahead ? "m13_past" : "m13_passed"); }
            }
            if (track.Over) Over(true).Forget();
            else if (cart._s >= track.Length * Laps) Over(false).Forget();
        }

        void Pull(float dt, float lead)
        {
            // green grass beside the way, in the second lap
            if (!_ate && cart._s > track.Length * 1.55f) { _ate = true; _stop = 3f + 0.6f * Mathf.Min(_lost, 4); Say("m13_grass"); }
            _stop -= dt;
            bull.nod = Mathf.MoveTowards(bull.nod, _stop > 0f && cart._v < 0.5f ? 1.2f : 0f, dt * 2.5f);
            float top = Top - 0.3f * Mathf.Min(_lost, 4);
            top *= 1f + Mathf.Clamp(lead * 0.007f, -0.14f, 0.22f);     // neither far ahead nor hopelessly behind
            cart.Run(dt, _stop > 0f ? 0f : top, auto);
            sheru.Show(lead < -25f ? "dance" : "fold_arms");
            sheru.Feel(_stop > 0f ? "angry" : lead > 2f ? "shocked" : "grin");
        }

        // --- afterwards -----------------------------------------------------------------------------

        async Awaitable Over(bool won)
        {
            _racing = false;
            auto.hold = true;
            var hud = Game.I.hud;
            Missions.SetNote(won ? "  ·  1st!" : "  ·  2nd");
            for (float t = 0f; t < 1.6f; t += Time.deltaTime) { cart.Run(Time.deltaTime, 4f, auto); await Async.Frame(); }
            await hud.Fade(true);
            track.Show(false);
            auto.StandAt(track.At(-Before) + M.Yaw(track.YawAt(-Before)) * Vector3.left * Aside, M.Yaw(track.YawAt(-Before)));
            cart.Line(track, -Before + 2.2f, Aside);
            bull.nod = 0f;
            auto.Freeze(true);
            player.view.Snap();
            await hud.Fade(false);
            if (won) sheru.Show("idle"); else sheru.Show("dance");
            await Talk(won ? "m13_won" : "m13_lost");
            await hud.Fade(true);
            player.view.Release();
            cart.Home();
            line.gameObject.SetActive(false);
            auto.Freeze(false);
            player.view.Snap();
            _lost = won ? 0 : _lost + 1;
            if (won) Missions.Complete(); else Missions.Fail();
            await hud.Fade(false);
        }

        /// the picture shows whoever speaks: one on the cart, the other in the rickshaw
        async Awaitable Talk(string talk)
        {
            var d = Game.I.dialogue;
            await d.Room(talk);
            void Cut(string who, string text)
            {
                if (text == "") return;
                float yaw = auto.transform.eulerAngles.y;
                if (who == Sheru.Name) player.view.Frame(cart.deck.eulerAngles.y + 180f + 30f, -4f, 2.9f, cart.deck.position + Vector3.up * 1.35f);
                else player.view.Frame(yaw + 180f - 68f, -5f, 2.2f, auto.transform.TransformPoint(0, 1.27f, 0.2f));
            }
            d.LineStarted += Cut;
            try { await d.Play(talk); }
            finally { d.LineStarted -= Cut; }
        }
    }
}
