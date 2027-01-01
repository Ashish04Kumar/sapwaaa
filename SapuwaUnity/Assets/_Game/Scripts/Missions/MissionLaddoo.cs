using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Sapuwa
{
    /// <summary>
    /// Mission 10, "Laddoo Express": fifty laddoos on the back seat, rings through the village, and Bholu behind. He follows
    /// the way the rickshaw drove; whenever he comes close, he eats. A horn stops him for a moment.
    /// </summary>
    [DefaultExecutionOrder(160)]                  // Bholu belongs to whoever comes last
    public class MissionLaddoo : MonoBehaviour
    {
        const string Id = "M10";
        internal const int All = 50;
        const float Good = 0.7f;                  // so many of them at the end are worth the bonus
        const float Ring = 2.6f;                  // metres
        const float Near = 3.2f, Bite = 1.1f;     // metres from his shoulders to the rickshaw; seconds from bite to bite
        const float Slow = 3.4f, Fast = 7.4f;     // metres per second: close behind it, and far away
        const float Trail = 0.7f;                 // metres between two points of the way

        public Player player;
        public AutoRickshaw auto;
        public Bull bull;
        public Amma amma;
        public Transform load, end;               // rings on the ground
        public Transform[] rings;
        public Transform box;                     // on the back seat
        public MeshFilter heap;

        internal int _left = All, _ring;
        internal bool _busy;                      // a scene plays
        readonly List<Vector3> _way = new();
        bool _tried, _chasing;
        float _bite, _stop, _stopped, _quiet;
        Collider[] _solid;                        // he never stands in the way of the rickshaw he runs after
        Mesh _mesh; int _each;
        Vector3 _homeAt; float _homeYaw;

        void Start()
        {
            _homeAt = bull.transform.position; _homeYaw = bull.Yaw;
            _solid = bull.GetComponentsInChildren<Collider>();
            _mesh = heap.mesh;
            _each = (int)_mesh.GetIndexCount(0) / All;
            auto.GotIn += () => { if (Missions.IsOn(Id, "auto")) Missions.Go("load"); };
            auto.GotOut += () => { if (Missions.IsOn(Id, "load")) Missions.Go("auto"); };
            AutoRickshaw.Horned += Horn;
            Missions.StepChanged += SetUp;
            SetUp();
        }

        void OnDestroy() { Missions.StepChanged -= SetUp; AutoRickshaw.Horned -= Horn; Destroy(_mesh); }

        void SetUp()
        {
            bool on = Missions.IsRunning(Id);
            amma.spot.instead = Missions.IsNew(Id) ? Begin : null;
            load.gameObject.SetActive(Missions.IsOn(Id, "load"));
            end.gameObject.SetActive(Missions.IsOn(Id, "end"));
            for (int i = 0; i < rings.Length; i++) rings[i].gameObject.SetActive(i == _ring && Missions.IsOn(Id, "run"));
            if (on) bull.spot.usable = false;
        }

        void Show()
        {
            _mesh.SetSubMesh(0, new SubMeshDescriptor(0, _each * _left) { vertexCount = _mesh.vertexCount, bounds = _mesh.bounds },
                MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontNotifyMeshUsers);
            Missions.Meter = _left / (float)All;
        }

        bool Inside(Transform ring) => M.FlatDistance(auto.transform.position, ring.position) < Ring;

        // --- on the way -----------------------------------------------------------------------------

        void Update()
        {
            if (!Missions.IsRunning(Id) || _busy) return;
            float dt = Time.deltaTime;
            bool slow = auto.driver && Mathf.Abs(auto.speed) < 0.6f;
            switch (Missions.Step.id)
            {
                case "load": if (slow && Inside(load)) Load().Forget(); break;
                case "run":
                    if (auto.driver && M.FlatDistance(auto.transform.position, rings[_ring].position) < Ring + 0.9f)      // a wheel in it is enough
                    {
                        if (++_ring < rings.Length) Missions.SetNote($" ({rings.Length - _ring} left)");
                        else { Missions.SetNote(""); Missions.Go("end"); }
                    }
                    break;
                case "end": if (slow && Inside(end)) { End().Forget(); return; } break;
            }
            if (_chasing && !_busy) Hunt(dt);
        }

        void Horn(Vector3 at)
        {
            if (!_chasing || _busy || Time.time - _stopped < 7f || Vector3.Distance(at, bull.transform.position) > 9f) return;
            _stopped = Time.time;
            _stop = 1.3f;
        }

        void Hunt(float dt)
        {
            Vector3 car = auto.transform.position, me = bull.transform.position;
            if (_way.Count == 0 || M.FlatDistance(_way[^1], car) > Trail) _way.Add(car);
            while (_way.Count > 1 && M.FlatDistance(_way[0], me) < 1f) _way.RemoveAt(0);
            float far = M.FlatDistance(car, me);
            // close behind it he goes straight for the box; a path that leads back past him is forgotten
            if (far < Near + 1.2f) _way.Clear();
            _stop -= dt; _bite -= dt; _quiet -= dt;
            bool there = far < Near;
            Vector3 side = auto.transform.InverseTransformPoint(me);
            if (_stop > 0f) bull.Chase(car, 0f);
            else if (far < Near + 1f && side.z > -0.8f) bull.Chase(auto.transform.TransformPoint(side.x < 0f ? -2.5f : 2.5f, 0, side.z > 1.2f && Mathf.Abs(side.x) < 1.9f ? side.z : -2.6f), Slow);      // in front of it: round to the back
            else if (there && far < Near - 0.35f) bull.Chase(car, 0f);
            else bull.Chase(_way.Count > 0 ? _way[0] : car, Mathf.Lerp(Slow, Fast, Mathf.InverseLerp(Near, 13f, far)));
            bull.nod = Mathf.MoveTowards(bull.nod, there ? 0.35f + 0.25f * Mathf.Sin(Time.time * 9f) : 0f, dt * 3f);
            if (there && _bite <= 0f && _stop <= 0f)
            {
                _bite = Bite;
                _left = Mathf.Max(_left - 2, 0);
                Show();
                if (_left == 0) { Lost().Forget(); return; }
                if (_quiet <= 0f) { _quiet = 4f; Say("m10_bite"); }
            }
            else if (!there && far < 9f && _quiet <= 0f) { _quiet = 8f; Say("m10_chase"); }
        }

        static void Say(string talk) => Game.I.dialogue.Play(talk, true).Forget();

        // --- the story ------------------------------------------------------------------------------

        async Awaitable Begin(Player p)
        {
            if (await p.GoTo(amma.spot.transform))
            {
                await amma.Scene(p, _tried ? "m10_again" : "m10_start");
                _tried = true;
                _ring = 0; _left = All;
                Missions.Start(Id);
            }
            p.busy = false;
        }

        async Awaitable Load()
        {
            _busy = true;
            auto.Freeze(true);
            var hud = Game.I.hud;
            await hud.Fade(true);
            auto.StandAt(load.position, M.Yaw(-6f));                  // the way ahead is free, Bholu is behind
            box.gameObject.SetActive(true);
            _left = All;
            Missions.Least = Good;
            Show();
            await hud.Fade(false);
            await Talk("m10_load");
            _way.Clear();
            _chasing = true;
            foreach (var c in _solid) c.enabled = false;
            _stop = 0f; _bite = 2f; _quiet = 6f; _stopped = -9f;
            Missions.Go("run");
            Missions.SetNote($" ({rings.Length} left)");
            auto.Freeze(false);
            _busy = false;
            Say("m10_behind");
        }

        async Awaitable End()
        {
            _busy = true;
            auto.Freeze(true);
            bull.Halt();
            bull.nod = 0f;
            bool good = _left >= Mathf.RoundToInt(All * Good);
            await Talk(good ? "m10_good" : "m10_end");
            await Clear();
            _tried = false;
            Missions.Complete(good ? Missions.Running.bonus : 0);
        }

        async Awaitable Lost()
        {
            _busy = true;
            auto.Freeze(true);
            bull.Halt();
            bull.nod = 0f;
            while (Mathf.Abs(auto.speed) > 0.1f || player.busy && !player.riding) await Async.Frame();
            await Talk("m10_lost");
            await Clear();
            Missions.Fail();
        }

        /// in the dark the box goes, and Bholu walks home with a full belly
        async Awaitable Clear()
        {
            var hud = Game.I.hud;
            await hud.Fade(true);
            box.gameObject.SetActive(false);
            bull.PutAt(_homeAt, _homeYaw);
            bull.spot.usable = true;
            _chasing = false;
            foreach (var c in _solid) c.enabled = true;
            await hud.Fade(false);
            auto.Freeze(false);
            _busy = false;
        }

        /// in the rickshaw: his face, the loudspeaker for Amma, or the laddoos
        async Awaitable Talk(string talk)
        {
            var d = Game.I.dialogue;
            await d.Room(talk);
            float yaw = auto.transform.eulerAngles.y;
            void Cut(string who, string text)
            {
                if (text == "") return;
                if (who == Amma.Name) amma.Show(player, M.Yaw(amma.transform.position - auto.transform.position));
                else if (player.riding) player.view.Frame(yaw + 180f - 68f, -5f, 2.2f, auto.transform.TransformPoint(0, 1.27f, 0.2f));
                else player.view.Frame(player.Yaw + 180f - 30f, 3f, 2.4f, player.transform.position + Vector3.up * 1.4f);
            }
            d.LineStarted += Cut;
            try { await d.Play(talk); }
            finally { d.LineStarted -= Cut; }
            player.view.Release();
        }
    }
}
