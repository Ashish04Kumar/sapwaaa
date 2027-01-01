using System;
using System.Collections.Generic;
using UnityEngine;

namespace Sapuwa
{
    /// <summary>
    /// Mission 7, "Matka Phod": clay pots on a wall, five stones each for Sapuwa and Sheru. A ring swings along the wall by
    /// itself, one tap throws. Who breaks more pots wins; if they are equal, each throws once more.
    /// </summary>
    [DefaultExecutionOrder(50)]
    public class MissionPots : MonoBehaviour
    {
        const string Id = "M07";
        const int Stones = 5;
        const float Release = 0.34f;              // seconds into the clip: the stone leaves the hand
        const float Fly = 0.42f;
        internal const float Wide = 0.23f;        // metres beside the middle of a pot that still hit it
        const float Half = 0.19f;                 // the middle of a pot above the wall

        public Player player;
        public Sheru sheru;
        public Keeper keeper;
        public ClayPot potPrefab;
        public Transform row;                     // the middle of the wall's top; its x axis runs along the wall, z away from the thrower
        public Vector3[] places;                  // of the pots, in the space of the row
        public Transform mine, his, eye;          // where they stand, and the camera
        public Transform ring, stone;
        public Interactable begin, throwIt;
        public AudioSource clack;

        internal ClayPot[] _pots;
        internal bool _aiming;
        internal int _mine, _his, _round;
        internal float _x;                        // where the ring is
        bool _tapped, _tried;
        int _lost;
        float _phase, _reach;

        void Start()
        {
            _pots = new ClayPot[places.Length];
            foreach (Vector3 v in places) _reach = Mathf.Max(_reach, Mathf.Abs(v.x));
            begin.instead = Contest;
            throwIt.instead = async p => { _tapped = true; await Async.Frame(); };
            Missions.StepChanged += SetUp;
            SetUp();
        }

        void OnDestroy() => Missions.StepChanged -= SetUp;

        void SetUp()
        {
            if (Missions.IsNew(Id)) sheru.spot.instead = Begin;
            begin.usable = Missions.IsOn(Id, "come");
        }

        void Update()
        {
            // the pots come and go while nobody looks
            bool want = Missions.IsNew(Id) || Missions.IsRunning(Id);
            if (Missions.IsRunning(Id) || Whole() == (want ? places.Length : 0) || InSight()) return;
            if (want) Rack(false);
            else foreach (var c in _pots) if (c) Destroy(c.gameObject);
        }

        int Whole() { int n = 0; foreach (var c in _pots) if (c && c.Whole) n++; return n; }

        bool InSight()
        {
            Vector3 v = player.view.lens.WorldToViewportPoint(row.position);
            return v.z > 0f && v.z < 45f && v.x > -0.15f && v.x < 1.15f;
        }

        /// a pot wherever one is missing
        void Rack(bool grow)
        {
            for (int i = 0; i < places.Length; i++)
            {
                if (_pots[i] && _pots[i].Whole) continue;
                var c = _pots[i] = Instantiate(potPrefab, transform);
                c.transform.SetPositionAndRotation(row.TransformPoint(places[i]), M.Yaw(UnityEngine.Random.Range(0f, 360f)));
                if (grow) Async.Over(0.35f, k => { if (c) c.transform.localScale = Vector3.one * k; }, Ease.BackOut, i * 0.06f).Forget();
            }
        }

        // --- the story ------------------------------------------------------------------------------

        async Awaitable Begin(Player p)
        {
            if (await p.GoTo(sheru.spot.transform))
            {
                Rack(false);
                await sheru.Scene(p, _tried ? "m07_again" : "m07_start");
                _tried = true;
                Missions.Start(Id);
                sheru.taken = true;
                sheru.WalkTo(his.position, his.eulerAngles.y, 2.6f).Forget();
            }
            p.busy = false;
        }

        async Awaitable Contest(Player p)
        {
            p.busy = true;
            if (!await p.GoTo(mine)) p.Put(mine.position, mine.eulerAngles.y);
            while (sheru.Walking) await Async.Frame();
            sheru.solid.enabled = sheru.spot.usable = false;
            var d = Game.I.dialogue;
            keeper.hush = true;
            Missions.Go("throw");
            _mine = _his = _round = 0;
            Tell();
            await d.Room("m07_ready");
            p.view.Take(eye, () => 36f);
            await d.Play("m07_ready");
            bool[] plan = Plan();
            while (_round < Stones || _mine == _his)
            {
                if (Whole() < 2) Rack(true);
                _round++;
                if (await MyThrow(p)) _mine++;
                Tell();
                if (Whole() < 1) Rack(true);
                bool hit = _round <= Stones ? plan[_round - 1] : UnityEngine.Random.value < 0.4f;
                if (await HisThrow(hit)) _his++;
                Tell();
                if (_round == 3) await d.Play("m07_dada", true);
                if (_round >= Stones && _mine == _his) await d.Play("m07_tie", true);
            }
            p.view.GiveBack();
            // face to face
            Transform he = sheru.transform;
            float him = M.Yaw(p.transform.position - he.position);
            await sheru.Turn(Sheru.Sunny(him));
            if (!await p.GoTo(sheru.spot.transform)) await sheru.Turn(M.Yaw(p.transform.position - he.position));
            sheru.solid.enabled = true;
            bool won = _mine > _his;
            await sheru.Scene(p, won ? "m07_won" : "m07_lost");
            sheru.taken = false;
            sheru.Show("fold_arms");
            sheru.spot.usable = true;
            keeper.hush = false;
            if (won) { _tried = false; _lost = 0; Missions.Complete(); } else { _lost++; Missions.Fail(); }
            p.busy = false;
            sheru.GoHome(won ? 5.5f : 1.45f).Forget();                // Dada wants money: he runs
        }

        void Tell() => Missions.SetNote($"   You {_mine} : {_his} Sheru");

        /// which of his stones hit: two or three of five, fewer for somebody who has lost already
        bool[] Plan()
        {
            var plan = new bool[Stones];
            int hits = UnityEngine.Random.Range(2, 4) - Mathf.Min(_lost, 1);
            while (hits > 0)
            {
                int i = UnityEngine.Random.Range(0, Stones);
                if (plan[i]) continue;
                plan[i] = true;
                hits--;
            }
            return plan;
        }

        // --- throwing -------------------------------------------------------------------------------

        /// the pot that a stone at this place would hit
        internal ClayPot PotAt(float x)
        {
            ClayPot best = null;
            float near = Wide;
            for (int i = 0; i < places.Length; i++)
            {
                float off = Mathf.Abs(places[i].x - x);
                if (_pots[i] && _pots[i].Whole && off < near) { near = off; best = _pots[i]; }
            }
            return best;
        }

        async Awaitable<bool> MyThrow(Player p)
        {
            _tapped = false;
            _aiming = true;
            throwIt.usable = true;
            p.interactor.held = throwIt;
            p.hero.ShowLook("smug");
            ring.gameObject.SetActive(true);
            float pace = 1.35f + 0.12f * Mathf.Min(_round, 6);        // radians per second, a little faster each time
            while (!_tapped)
            {
                _phase += Time.deltaTime * pace;
                _x = Mathf.Sin(_phase) * (_reach + 0.3f);
                ring.localPosition = new Vector3(_x, Half, -0.22f);
                await Async.Frame();
            }
            _aiming = false;
            p.interactor.held = null;
            p.interactor.Look();
            var pot = PotAt(_x);
            var h = p.hero;
            h.Act("throw", 0.12f).Forget();
            float x = _x;
            bool hit = await Stone(h.MiddleR, pot, x);
            ring.gameObject.SetActive(false);
            h.ShowLook(hit ? "laugh" : "shocked");
            await Async.Wait(0.55f);
            h.Idle();
            await Game.I.dialogue.Play(hit ? "m07_hit" : "m07_miss", true);
            return hit;
        }

        async Awaitable<bool> HisThrow(bool want)
        {
            var whole = new List<int>();
            for (int i = 0; i < places.Length; i++) if (_pots[i] && _pots[i].Whole) whole.Add(i);
            int n = whole[UnityEngine.Random.Range(0, whole.Count)];
            float x = places[n].x;
            if (!want) for (float off = 0.34f; off < 3f && PotAt(x); off += 0.2f) x = places[n].x + (n < places.Length / 2 ? -off : off);
            sheru.Feel("smug");
            await Async.Wait(0.25f);
            sheru.Show("throw", 0.12f);
            var pot = want ? _pots[n] : null;
            bool hit = await Stone(sheru.body.Bone("middle_01_r"), pot, x);
            sheru.Feel(hit ? "laugh" : "shocked");
            await Async.Wait(0.55f);
            sheru.Show("idle");
            await Game.I.dialogue.Play(hit ? "m07_his_hit" : "m07_his_miss", true);
            return hit;
        }

        /// lies in the hand, leaves it, and breaks the pot or flies over the wall
        async Awaitable<bool> Stone(Transform hand, ClayPot pot, float x)
        {
            stone.SetParent(hand, true);
            stone.localPosition = Vector3.zero;
            stone.gameObject.SetActive(true);
            await Async.Wait(Release);
            stone.SetParent(transform, true);
            Vector3 from = stone.position, to = pot ? pot.transform.position + Vector3.up * Half - row.forward * 0.12f : row.TransformPoint(x, Half, 0f);
            await Async.Over(Fly, k => { stone.position = Vector3.Lerp(from, to, k) + Vector3.up * (0.35f * 4f * k * (1f - k)); stone.Rotate(700f * Time.deltaTime, 0, 0); }, Ease.Linear);
            if (pot)
            {
                pot.Break();
                stone.gameObject.SetActive(false);
                return true;
            }
            Over(to).Forget();
            return false;
        }

        async Awaitable Over(Vector3 from)
        {
            Vector3 to = from + row.forward * 2.6f;
            to.y = row.position.y - 1f;
            await Async.Over(0.4f, k => stone.position = Vector3.Lerp(from, to, k) + Vector3.up * (0.9f * k * (1f - k)), Ease.Linear);
            clack.transform.position = to;
            clack.PlayAt(clack.clip, -6f, 0.1f);
            stone.gameObject.SetActive(false);
        }
    }
}
