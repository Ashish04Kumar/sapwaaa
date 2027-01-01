using System;
using UnityEngine;

namespace Sapuwa
{
    /// <summary>
    /// Mission 12, "Gaon Ka Mela": the guest of honour hides at the water tank, because he is afraid of his speech. Find him,
    /// give him heart, bring him to the fair in time. On the stage the words fail him, and Sapuwa has to help.
    /// </summary>
    [DefaultExecutionOrder(162)]                  // after the others: loudspeaker, Bholu and Sheru belong to whoever comes last
    public class MissionMela : MonoBehaviour
    {
        const string Id = "M12";
        internal const float Time_ = 30f;         // seconds from the tank to the bazaar
        const float Good = 0.4f;                  // so much of it left is worth the bonus
        const float Ring = 2.6f, Waits = 20f;     // metres; so far Sheru runs to the rickshaw

        public Player player;
        public Sheru sheru;
        public AutoRickshaw auto;
        public Keeper keeper;
        public Bull bull;
        public Amma amma;
        public Transform hide;                    // where Sheru sits at the tank
        public Transform end;                     // the ring before the stage
        public GameObject fair;                   // stage and table; they stay when the story is told
        public Transform stage;                   // its middle, looking at the people
        public Transform his, mine, dadas, bulls, leave;   // places of everybody, and where Sapuwa stands afterwards
        public ParticleSystem petals;

        internal float _left;
        internal bool _in, _busy;
        bool _tried, _hurry;

        void Start()
        {
            auto.GotIn += () => { if (Missions.IsOn(Id, "auto")) Missions.Go("find"); };
            auto.Crashed += _ => { if (_in && !_busy) sheru.Feel("scared"); };
            Missions.StepChanged += SetUp;
            SetUp();
        }

        void OnDestroy() => Missions.StepChanged -= SetUp;

        void SetUp()
        {
            if (Missions.IsNew(Id)) amma.spot.instead = Begin;
            if (Missions.IsRunning(Id)) sheru.spot.instead = Missions.IsOn(Id, "auto") || Missions.IsOn(Id, "find") ? Find : null;
            bool on = Save.Done("M11") && !Missions.IsRunning(MissionGrandPrix.Id) && !(Missions.Running?.game ?? false);      // the races need its place
            if (fair.activeSelf != on) fair.SetActive(on);
            end.gameObject.SetActive(Missions.IsOn(Id, "bring"));
        }

        void Update()
        {
            if (_busy || !Missions.IsOn(Id, "bring")) return;
            bool still = auto.driver && Mathf.Abs(auto.speed) < 0.5f;
            if (!_in)
            {
                if (still && !sheru.Walking && M.FlatDistance(auto.transform.position, sheru.transform.position) < Waits) GetIn().Forget();
                return;
            }
            _left -= Time.deltaTime;
            Missions.Meter = Mathf.Clamp01(_left / Time_);
            if (!_hurry && _left < Time_ * 0.45f) { _hurry = true; Game.I.dialogue.Play("m12_hurry", true).Forget(); }
            if (_left <= 0f) Late().Forget();
            else if (still && M.FlatDistance(auto.transform.position, end.position) < Ring) Show().Forget();
        }

        // --- the way --------------------------------------------------------------------------------

        async Awaitable Begin(Player p)
        {
            if (await p.GoTo(amma.spot.transform))
            {
                await amma.Scene(p, _tried ? "m12_again" : "m12_start");
                _tried = true;
                var hud = Game.I.hud;
                await hud.Fade(true);
                sheru.taken = true;
                sheru.Put(hide.position, hide.eulerAngles.y);
                sheru.Show("idle", 0f);
                sheru.Feel("sad");
                _in = _hurry = false;
                Missions.Start(Id);
                await hud.Fade(false);
            }
            p.busy = false;
        }

        async Awaitable Find(Player p)
        {
            if (await p.GoTo(sheru.spot.transform))
            {
                await sheru.Scene(p, "m12_find");
                Missions.Go("bring");
            }
            p.busy = false;
        }

        async Awaitable GetIn()
        {
            _busy = true;
            auto.Freeze(true);
            await sheru.Board(auto, 3.6f);
            _in = true;
            _hurry = false;
            _left = Time_;
            Missions.Least = Good;
            Missions.Meter = 1f;
            auto.Freeze(false);
            _busy = false;
            Game.I.dialogue.Play("m12_drive", true).Forget();
        }

        async Awaitable Late()
        {
            _busy = true;
            auto.Freeze(true);
            while (Mathf.Abs(auto.speed) > 0.1f || player.busy && !player.riding) await Async.Frame();
            float yaw = auto.transform.eulerAngles.y;
            await Game.I.dialogue.Room("m12_late");
            player.view.Frame(yaw + 180f + 68f, -5f, 2.3f, auto.transform.TransformPoint(0.1f, 1.27f, -0.4f));
            await Game.I.dialogue.Play("m12_late");
            player.view.Release();
            var hud = Game.I.hud;
            await hud.Fade(true);
            await SheruHome();
            await hud.Fade(false);
            auto.Freeze(false);
            _busy = false;
            Missions.Fail();
        }

        async Awaitable SheruHome()
        {
            if (sheru.Seated) await sheru.StandUp(sheru.HomeAt, sheru.HomeYaw);
            sheru.BeHome();
            _in = false;
        }

        // --- the fair -------------------------------------------------------------------------------

        async Awaitable Show()
        {
            _busy = true;
            bool good = _left >= Time_ * Good;
            var p = player; var hud = Game.I.hud; var v = p.view;
            auto.Freeze(true);
            Missions.Go("stage");
            Missions.Meter = -1f;
            await hud.Fade(true, 0.5f);
            await auto.Use(p);                                        // out of the rickshaw
            while (p.riding) await Async.Frame();
            auto.hold = false;
            p.busy = true;
            await sheru.StandUp(his.position, his.eulerAngles.y);
            sheru.solid.enabled = sheru.spot.usable = false;
            sheru.transform.SetPositionAndRotation(his.position, his.rotation);
            sheru.Show("idle", 0f);
            p.Put(mine.position, mine.eulerAngles.y);
            Transform k = keeper.transform;
            k.GetLocalPositionAndRotation(out Vector3 kAt, out Quaternion kTurn);
            k.SetPositionAndRotation(dadas.position, dadas.rotation);
            Vector3 bAt = bull.transform.position; float bYaw = bull.Yaw;
            bull.PutAt(bulls.position, bulls.eulerAngles.y);
            bull.spot.usable = false;
            bool hush = keeper.hush;
            keeper.hush = true;
            Wide(6.6f);
            await Async.Wait(0.9f);                                   // the camera is there before the light
            await hud.Fade(false, 0.6f);

            await Talk("m12_stage");
            await Talk("m12_hero");
            await Talk("m12_maala");
            if (!Save.Owns("maala")) { Save.Own("maala"); Wardrobe.Put("maala", true); }      // the first time; he can take it off at the trunk
            petals.Play();
            Wide(5.6f);
            if (p.hero.body.Has("dance")) p.hero.Act("dance").Forget();
            sheru.Show("dance");
            keeper.Act("laugh");
            Game.I.dialogue.Play("m12_naacho").Forget();
            await Async.Over(7.5f, x => bull.nod = 0.5f - 0.5f * Mathf.Cos(x * Mathf.PI * 2f * 12f), Ease.Linear);
            bull.nod = 0f;
            petals.Stop();

            await hud.Fade(true, 0.6f);
            p.hero.Idle();
            p.hero.ShowLook("grin");
            sheru.Show("fold_arms", 0f);
            _in = false;
            sheru.BeHome();
            k.SetLocalPositionAndRotation(kAt, kTurn);
            keeper.hush = hush;
            bull.PutAt(bAt, bYaw);
            bull.spot.usable = true;
            p.Put(leave.position, leave.eulerAngles.y);
            v.Release();
            v.Snap();
            await hud.Fade(false, 0.6f);
            p.busy = false;
            _busy = _tried = false;
            Missions.Complete(good ? Missions.Running.bonus : 0);
        }

        /// the whole stage
        void Wide(float far) => player.view.Frame(stage.eulerAngles.y + 180f, 5f, far, stage.position + stage.right * -0.5f + Vector3.up * 1.35f);

        async Awaitable Talk(string talk)
        {
            var d = Game.I.dialogue;
            await d.Room(talk);
            float at = stage.eulerAngles.y + 180f;                    // the way the camera looks when it stands before the stage
            void Cut(string who, string text)
            {
                if (text == "") return;
                var v = player.view;
                if (who == Sheru.Name) v.Frame(at + 16f, 2f, 2.5f, his.position + Vector3.up * 1.45f);
                else if (who == Hero.Name) v.Frame(at - 16f, 2f, 2.5f, mine.position + Vector3.up * 1.42f);
                else if (who == Keeper.Name) v.Frame(at - 10f, 3f, 2.3f, dadas.position + Vector3.up * 1.42f);
                else if (who == Amma.Name) Wide(6.6f);
                else v.Frame(bulls.eulerAngles.y + 180f - 42f, 4f, 3.1f, bulls.position + bulls.forward * 0.8f + Vector3.up * 1.1f);
            }
            void Away(ChoiceDef c) { if (c != null) player.view.Frame(at - 16f, 2f, 2.5f, mine.position + Vector3.up * 1.42f); }
            d.LineStarted += Cut;
            d.Asked += Away;
            try { await d.Play(talk); }
            finally { d.LineStarted -= Cut; d.Asked -= Away; }
        }
    }
}
