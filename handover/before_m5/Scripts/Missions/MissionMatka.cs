using System.Collections.Generic;
using UnityEngine;

namespace Sapuwa
{
    /// <summary>
    /// Mission 2, "Matka Express": a letter asks him to take clay pots to three houses in the rickshaw. Four are loaded,
    /// three are needed. Every hard knock breaks one, and so does running with one in his arms.
    /// </summary>
    public class MissionMatka : MonoBehaviour
    {
        const string Id = "M02";
        const float Breaks = 3.2f;                // metres per second lost in a knock: one pot. Small bumps are forgiven
        const float VeryHard = 7f;                // two pots at once
        public const float Ahead = 0.43f;         // from where he stands to where the pot goes

        // in the rickshaw: three on the back seat, one on the floor
        static readonly Vector3[] Load = { new(-0.36f, 0.676f, -0.67f), new(0, 0.676f, -0.67f), new(0.36f, 0.676f, -0.67f), new(0.05f, 0.316f, -0.2f) };
        static readonly string[] Lines = { "m02_one", "m02_two" };

        public Player player;
        public AutoRickshaw auto;
        public ClayPot potPrefab;
        public Interactable letter;               // in front of the letter box
        public Interactable[] drops;              // the houses in turn, he looks at the place for the pot

        public readonly List<ClayPot> pots = new();        // whole and not delivered yet
        public readonly List<ClayPot> given = new();
        internal readonly Interactable[] _takes = new Interactable[2];
        float _lastKnock = -9f;
        bool _busy;

        void Start()
        {
            letter.instead = Read;
            for (int i = 0; i < 2; i++)
            {
                float side = i * 2 - 1;
                _takes[i] = Interactable.Make("TAKE", auto.transform, 1.5f, new Vector3(0, 0.8f, 0.6f), Take);
                _takes[i].transform.SetLocalPositionAndRotation(new Vector3(side * 1.14f, 0, -0.42f), M.Yaw(-side * 90f));
            }
            foreach (var d in drops) { d.instead = Put; d.withLoad = true; }
            auto.Crashed += Knocked;
            auto.GotIn += GotIn;
            Missions.StepChanged += SetUp;
            SetUp();
        }

        void OnDestroy() => Missions.StepChanged -= SetUp;
        void Update() { if (Missions.IsRunning(Id)) SetUp(); }

        int NextDrop => Missions.IsRunning(Id) && Missions.Step.id.StartsWith("drop_") ? Missions.Step.id[5] - '1' : -1;

        void SetUp()
        {
            letter.usable = Missions.IsNew(Id);
            int n = NextDrop;
            for (int i = 0; i < drops.Length; i++) drops[i].usable = i == n && player.carrying is ClayPot;
            bool near = n >= 0 && Vector3.Distance(auto.transform.position, drops[n].transform.position) < 12f;
            foreach (var t in _takes)
            {
                t.usable = n >= 0 && player.carrying == null && pots.Count > 0;
                t.lead = near ? 0.6f : 0f;
            }
        }

        // --- the story ------------------------------------------------------------------------------

        async Awaitable Read(Player p)
        {
            if (await p.GoTo(letter.transform))
            {
                p.view.Frame(p.Yaw + 180f - 65.9f, 2.3f, 2.6f, p.transform.position + Vector3.up * 1.25f);
                await p.hero.Act("use");
                p.hero.Idle();
                LoadUp();
                await Game.I.dialogue.Play("m02_letter");
                p.view.Release();
                Missions.Start(Id);
            }
            p.busy = false;
        }

        void LoadUp()
        {
            foreach (var old in pots) if (old) Destroy(old.gameObject);
            foreach (var old in given) if (old) Destroy(old.gameObject);
            pots.Clear();
            given.Clear();
            foreach (Vector3 at in Load)
            {
                var c = Instantiate(potPrefab, auto.shell);
                c.transform.SetLocalPositionAndRotation(at, M.Yaw(Random.Range(0f, 360f)));
                c.Broke += x => Broken(x).Forget();
                pots.Add(c);
            }
        }

        void GotIn()
        {
            if (!Missions.IsOn(Id, "auto")) return;
            Missions.Go("drop_1");
            Tell();
            Game.I.dialogue.Play("m02_start", true).Forget();
        }

        void Tell() => Missions.SetNote($"  ({pots.Count} left)");

        async Awaitable Take(Player p)
        {
            Vector3 me = p.transform.position;
            var door = Vector3.Distance(me, _takes[0].transform.position) < Vector3.Distance(me, _takes[1].transform.position) ? _takes[0] : _takes[1];
            if (Mathf.Abs(auto.speed) < 0.1f && await p.GoTo(door.transform))
            {
                ClayPot best = null;
                float near = float.MaxValue;
                foreach (var c in pots)
                {
                    float d = Vector3.Distance(c.transform.position, p.transform.position);
                    if (c.transform.parent == auto.shell && d < near) { near = d; best = c; }
                }
                if (best) await p.TakePot(best);
            }
            p.busy = false;
        }

        async Awaitable Put(Player p)
        {
            int n = NextDrop;
            if (n >= 0 && p.carrying is ClayPot && await p.GoTo(drops[n].transform) && p.carrying is ClayPot c)
            {
                Vector3 at = drops[n].transform.TransformPoint(0, 0, Ahead);
                at.y = p.transform.position.y;
                if (Physics.Raycast(at + Vector3.up * 0.4f, Vector3.down, out var hit, 0.8f, Layers.SolidMask, QueryTriggerInteraction.Ignore)) at.y = hit.point.y;      // the ground there, not the one he stands on
                p.view.Frame(p.Yaw + 180f + 51.6f, 6.9f, 2.9f, p.transform.position + Vector3.up * 0.95f);
                await p.PutPot(transform, at, M.Yaw(-n * 74.5f));
                pots.Remove(c);
                given.Add(c);
                if (n < Lines.Length)
                {
                    await Game.I.dialogue.Play(Lines[n]);
                    Missions.Go("drop_" + (n + 2));
                    Tell();
                }
                else
                {
                    bool more = pots.Count > 0;
                    await Game.I.dialogue.Play(more ? "m02_end_extra" : "m02_end");
                    Missions.Complete(more ? Missions.Running.bonus : 0);
                }
                p.view.Release();
            }
            p.busy = false;
        }

        // --- breaking -------------------------------------------------------------------------------

        void Knocked(float hard)
        {
            if (!Missions.IsRunning(Id) || hard < Breaks || Time.time - _lastKnock < 1.2f) return;
            _lastKnock = Time.time;
            for (int i = 0; i < (hard > VeryHard ? 2 : 1); i++)
            {
                var c = pots.Find(x => x.transform.parent == auto.shell);
                if (c) c.Break();
            }
        }

        async Awaitable Broken(ClayPot c)
        {
            pots.Remove(c);
            if (!Missions.IsRunning(Id) || _busy) return;
            var d = Game.I.dialogue;
            if (pots.Count >= drops.Length - Mathf.Max(NextDrop, 0))
            {
                Tell();
                await d.Play("m02_broken", true);
                return;
            }
            _busy = true;                         // not enough left: from the beginning
            Tell();
            while (d.Running || (player.busy && !player.riding)) await Async.Frame();
            auto.hold = true;
            if (!player.riding) player.busy = true;
            await d.Play("m02_failed");
            auto.hold = false;
            if (!player.riding) player.busy = false;
            foreach (var left in pots)
            {
                if (player.carrying == left) { player.carrying = null; player.hero.limbs.hold = 0f; }
                Destroy(left.gameObject);
            }
            pots.Clear();
            _busy = false;
            Missions.Fail();
        }
    }
}
