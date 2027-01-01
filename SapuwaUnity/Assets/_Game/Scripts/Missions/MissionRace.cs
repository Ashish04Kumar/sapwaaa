using System.Collections.Generic;
using UnityEngine;

namespace Sapuwa
{
    /// <summary>
    /// Mission 4, "Sher Ki Race": a race against Sheru, from the chalk line to the flag and back. He starts at "two", stops
    /// on the way because of his hair, and dances if nobody is near. Who sprints wins, who only runs loses and may try again.
    /// </summary>
    public class MissionRace : MonoBehaviour
    {
        const string Id = "M04";
        public const float Fast = 8.4f;           // Sheru, metres per second: faster than Sapuwa, who runs 5.2 and sprints 7.4
        const float Gain = 8f, Brake = 12f;       // metres per second, in one second
        const float HairAt = 17.5f, HairFor = 1.2f;               // metres from the line; seconds, and a little more after each lost race
        const float Step = 0.2f;                  // metres between two points of his way

        public Player player;
        public Sheru sheru;
        public AutoRickshaw auto;
        public Keeper keeper;
        public Transform line, flag, cloth, start;                // the line looks along the lane; start: where Sapuwa stands
        public Vector3[] way;                     // Sheru's way: from the line round the flag and back over the line

        internal readonly List<Vector3> _path = new();
        internal float _s, _v;                    // how far he is, and how fast
        internal bool _racing, _turned, _dancing;
        bool _hair, _dada;
        int _lost;                                // races
        float _rest, _danced, _side, _t;
        Vector3 _autoAt;
        Quaternion _autoTurn;

        internal float Length => (_path.Count - 1) * Step;

        void Start()
        {
            LayPath();
            auto.transform.GetPositionAndRotation(out _autoAt, out _autoTurn);
            Missions.StepChanged += SetUp;
            SetUp();
        }

        void OnDestroy() { Missions.StepChanged -= SetUp; Interactable.none = false; }

        void SetUp()
        {
            bool isNew = Missions.IsNew(Id), on = isNew || Missions.IsRunning(Id);
            sheru.spot.instead = isNew ? Begin : null;
            line.gameObject.SetActive(on);
            flag.gameObject.SetActive(on);
        }

        // --- his way --------------------------------------------------------------------------------

        /// a smooth curve through the points of the way, cut into equal steps
        void LayPath()
        {
            var fine = new List<Vector3>();
            for (int i = 0; i + 1 < way.Length; i++)
            {
                Vector3 a = way[Mathf.Max(i - 1, 0)], b = way[i], c = way[i + 1], d = way[Mathf.Min(i + 2, way.Length - 1)];
                for (int k = 0; k < 40; k++)
                {
                    float t = k / 40f;
                    fine.Add(0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * (t * t) + (3f * b - a - 3f * c + d) * (t * t * t)));
                }
            }
            fine.Add(way[^1]);
            _path.Clear();
            _path.Add(fine[0]);
            float left = Step;
            for (int i = 1; i < fine.Count; i++)
            {
                Vector3 from = fine[i - 1];
                float far = Vector3.Distance(from, fine[i]);
                while (far >= left)
                {
                    from = Vector3.MoveTowards(from, fine[i], left);
                    far -= left;
                    _path.Add(from);
                    left = Step;
                }
                left -= far;
            }
        }

        internal Vector3 At(float s)
        {
            float k = Mathf.Clamp(s / Step, 0f, _path.Count - 1.001f);
            return Vector3.Lerp(_path[(int)k], _path[(int)k + 1], k - (int)k);
        }

        float YawAt(float s) { s = Mathf.Min(s, Length - 0.7f); return M.Yaw(At(s + 0.6f) - At(s)); }

        /// how many metres Sheru is ahead of Sapuwa
        internal float Ahead
        {
            get
            {
                float all = M.FlatDistance(line.position, flag.position);
                Vector3 me = player.transform.position;
                float mine = _turned ? 2f * all - Mathf.Min(M.FlatDistance(me, line.position), all) : Mathf.Max(all - M.FlatDistance(me, flag.position), 0f);
                return _s / Length * 2f * all - mine;
            }
        }

        // --- the story ------------------------------------------------------------------------------

        async Awaitable Begin(Player p)
        {
            if (!await p.GoTo(sheru.spot.transform)) { p.busy = false; return; }
            if (Save.Tally("sheru") == 0) await sheru.Scene(p, "sheru_first");
            await sheru.Scene(p, _lost > 0 ? "m04_again" : "m04_start");
            ClearTheWay();
            sheru.taken = true;
            sheru.WalkTo(_path[0], YawAt(0f)).Forget();
            if (!await p.GoTo(start)) p.Put(start.position, start.eulerAngles.y);        // somebody stands in the way: he just is there
            while (sheru.Walking) await Async.Frame();
            sheru.solid.enabled = sheru.spot.usable = false;
            p.view.Frame(line.eulerAngles.y, 7f, 4.1f, (p.transform.position + sheru.transform.position) / 2f + Vector3.up * 1.42f);
            await Game.I.dialogue.Play("m04_count");
            p.view.Release();
            _s = _v = _rest = _danced = _side = 0f;
            _hair = _dada = _turned = _dancing = false;
            keeper.hush = true;
            Interactable.none = true;                                 // on foot, and no talk on the way
            _racing = true;                                           // "three" never comes
            p.busy = false;
            Missions.Start(Id);
            Game.I.dialogue.Play("m04_go", true).Forget();
        }

        /// the rickshaw stands wherever the player left it
        void ClearTheWay()
        {
            foreach (Vector3 v in _path)
                if (M.FlatDistance(v, auto.transform.position) < 2.3f) { auto.StandAt(_autoAt, _autoTurn); return; }
        }

        void Say(string talk) { Game.I.dialogue.Play(talk, true).Forget(); }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || !flag.gameObject.activeSelf) return;
            _t += dt;
            cloth.localRotation = M.Yaw(13f * Mathf.Sin(_t * 1.7f) + 6f * Mathf.Sin(_t * 4.3f));
            if (!_racing) return;
            RunOn(dt);
            Vector3 me = player.transform.position;
            if (!_turned && M.FlatDistance(me, flag.position) < 2f) { _turned = true; Missions.Go("back"); }
            if (_turned && !_dada && M.FlatDistance(me, keeper.transform.position) < 7f) { _dada = true; Say("m04_dada"); }
            if (_turned && line.InverseTransformPoint(me).z < 0f) Over(true).Forget();
            else if (_s > Length / 2f && line.InverseTransformPoint(sheru.transform.position).z < 0f) Over(false).Forget();
        }

        void RunOn(float dt)
        {
            float ahead = Ahead, goal = Fast;
            if (!_hair && _s > HairAt) { _hair = true; _rest = HairFor + 0.3f * Mathf.Min(_lost, 3); Say("m04_hair"); }
            if (_rest > 0f) { goal = 0f; if (_v < 0.2f) _rest -= dt; }
            // nobody near just before the line: he dances until somebody comes, but not all day
            _dancing = _racing && _s > Length - 7f && ahead > (_dancing ? 8f : 13f) && _danced < 20f;
            if (_dancing) { goal = 0f; _danced += dt; }
            _v = Mathf.MoveTowards(_v, goal, (goal > _v ? Gain : Brake) * dt);
            _s = Mathf.Min(_s + _v * dt, Length);
            Vector3 at = At(_s), right = M.Yaw(YawAt(_s)) * Vector3.right, him = (player.transform.position - at).Flat();
            float want = him.magnitude < 1.1f && _v > 1f ? Vector3.Dot(him, right) > 0f ? -0.7f : 0.7f : 0f;        // never through Sapuwa
            _side = Mathf.MoveTowards(_side, want, 2.4f * dt);
            sheru.Put(at + right * _side, Mathf.LerpAngle(sheru.Yaw, YawAt(_s), 1f - Mathf.Exp(-dt * 12f)));
            if (goal == 0f && _v < 0.2f) sheru.Show(_dancing ? "dance" : "hair", 0.18f);
            else sheru.Move(_v);
            sheru.Feel(ahead < -1f ? "shocked" : _dancing ? "laugh" : "grin");
        }

        async Awaitable Over(bool won)
        {
            _racing = false;
            Transform he = sheru.transform, me = player.transform;
            if (!won)
            {
                while (_s < Length) { RunOn(Time.deltaTime); await Async.Frame(); }            // over the line and a little further
                sheru.Show("dance");
                sheru.Feel("laugh");
                for (float t = 0; t < 2.5f && M.FlatDistance(me.position, he.position) > 3.5f; t += Time.deltaTime) await Async.Frame();
            }
            while (player.busy) await Async.Frame();
            player.busy = true;
            _rest = 0f;
            while (_s < Length) { RunOn(Time.deltaTime); await Async.Frame(); }                // the loser comes in, too
            sheru.Move(0f);
            float him = M.Yaw(me.position - he.position);
            bool near = M.FlatDistance(me.position, he.position) < 6f;
            await sheru.Turn(near ? Sheru.Sunny(him) : him);
            if (near && !await player.GoTo(sheru.spot.transform)) await sheru.Turn(M.Yaw(me.position - he.position));
            sheru.solid.enabled = true;
            await sheru.Scene(player, won ? "m04_won" : "m04_lost");
            sheru.taken = false;
            sheru.Show("fold_arms");
            sheru.spot.usable = true;
            keeper.hush = Interactable.none = false;
            if (!won) _lost++;
            if (won) { _lost = 0; Missions.Complete(); } else Missions.Fail();
            player.busy = false;
            sheru.GoHome().Forget();
        }
    }
}
