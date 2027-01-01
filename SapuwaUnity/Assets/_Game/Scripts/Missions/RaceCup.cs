using System;
using UnityEngine;

namespace Sapuwa
{
    /// <summary>
    /// The race cup, open after the Grand Prix: three ways against the clock, bronze, silver and gold, best times kept.
    /// Each new medal brings money once, any medal after that a little.
    /// </summary>
    [DefaultExecutionOrder(163)]
    public class RaceCup : MonoBehaviour
    {
        public class Cup : Contest
        {
            public readonly bool big, back; public readonly int laps;
            public Cup(string id, bool big, bool back, int laps, int gold, int silver, int bronze) : base(id, gold, silver, bronze) { this.big = big; this.back = back; this.laps = laps; }
        }

        public static readonly Cup[] All =
        {
            new("cup_small", false, false, 2, 270, 320, 420),
            new("cup_big", true, false, 2, 430, 500, 640),
            new("cup_back", true, true, 2, 400, 480, 620),
        };

        public Player player;
        public AutoRickshaw auto;
        public Interactable spot;                 // between the flags
        public RaceTrack small, big;
        public Transform line;
        public GameObject flags;
        public Transform[] cloths;

        internal bool _racing;
        internal float _time;
        Cup _cup;
        RaceTrack _track;

        void Start()
        {
            spot.normal = Ask;
            Missions.StepChanged += SetUp;
            SetUp();
        }

        void OnDestroy() => Missions.StepChanged -= SetUp;

        void SetUp()
        {
            bool open = Save.Done(MissionGrandPrix.Id), race = Missions.IsRunning(MissionGrandPrix.Id) || _track;
            spot.usable = open && Missions.Running == null;
            if (flags.activeSelf != (open || race)) flags.SetActive(open || race);
        }

        async Awaitable Ask(Player p)
        {
            if (!await p.GoTo(spot.transform)) { p.busy = false; return; }
            p.view.Frame(p.Yaw + 180f - 30f, 3f, 2.6f, p.transform.position + Vector3.up * 1.3f);
            await Game.I.dialogue.Play("cup_ask");
            _cup = Array.Find(All, c => c.id == Game.I.dialogue.Chosen);
            if (_cup == null) { p.view.Release(); p.busy = false; return; }
            _track = _cup.big ? big : small;
            var hud = Game.I.hud;
            await hud.Fade(true);
            p.view.Release();
            Missions.Start(_cup.id);
            line.gameObject.SetActive(true);
            await MissionGrandPrix.Seat(p, auto, _track, 0f, _cup.laps, _cup.back);
            Note();
            _time = Missions.Clock = 0f;
            await hud.Fade(false);
            MissionGrandPrix.Go(p, auto);
            _racing = true;                       // the clock begins with the first push, so nobody has to be quick here
        }

        void Note() => Missions.SetNote($"  ·  lap {Mathf.Min(_track.Lap + 1, _cup.laps)} of {_cup.laps}  ·  {_cup.Aim}");

        void Update()
        {
            if (flags.activeSelf) { float t = Time.time; for (int i = 0; i < cloths.Length; i++) cloths[i].localRotation = M.Yaw(13f * Mathf.Sin(t * 1.7f + i) + 6f * Mathf.Sin(t * 4.3f + i)); }
            if (!_racing) return;
            if (_time > 0f || Mathf.Abs(auto.speed) > 0.2f) _time += Time.deltaTime;
            Missions.Clock = _time;
            if (_track.Follow(auto.transform.position)) Note();
            if (_track.Over || _time > _cup.TooLate) Over(_track.Over).Forget();
        }

        async Awaitable Over(bool there)
        {
            _racing = false;
            auto.hold = true;
            await Async.Wait(1.2f);
            var hud = Game.I.hud;
            await hud.Fade(true);
            _track.Show(false);
            // to the line as it is driven forwards: the other side is where the stage stands
            _track.Begin(1); _track.Show(false);
            auto.StandAt(_track.At(-MissionGrandPrix.Before), M.Yaw(_track.YawAt(-MissionGrandPrix.Before)));
            line.gameObject.SetActive(false);
            _track = null;
            auto.Freeze(false);
            player.view.Snap();
            string talk = _cup.Finish(there, _time);
            await hud.Fade(false);
            Game.I.dialogue.Play(talk, true).Forget();
        }
    }
}
