using System;
using System.Collections.Generic;
using UnityEngine;

namespace Sapuwa
{
    /// <summary>
    /// The Ludo board under the peepal tree. Sapuwa sits on the platform on one side, Bholu stands on the other. The
    /// rules are in LudoRules; this shows them: dice, pieces, camera, voices. A game that was left goes on later.
    /// </summary>
    public class LudoTable : MonoBehaviour
    {
        internal const float Top = 0.46f, Paper = 0.4745f, Cell = 0.04f;       // the wood; the printed board on it; one field
        internal const float Half = 0.026f;                                    // half a dice
        const float Hop = 0.13f;                                      // seconds from one field to the next
        const float Sofa = 0.4147f;                                   // the seat height the sitting clip was made for
        static readonly Vector3 Sit = new(0, 0, -0.737f), Stand = new(0, 0, 1.55f);
        // where 1 to 6 are on the model
        static readonly Vector3[] Faces = { Vector3.zero, Vector3.up, Vector3.forward, Vector3.left, Vector3.right, Vector3.back, Vector3.down };

        readonly struct View
        {
            public readonly Vector3 From, At; public readonly float Fov;
            public View(Vector3 from, Vector3 at, float fov) { From = from; At = at; Fov = fov; }
        }
        static readonly View Board = new(new(0f, 1.27f, -0.76f), new(0.02f, 0.56f, 0.05f), 51f);
        static readonly View Persons = new(new(2.25f, 1.35f, 0.55f), new(0f, 0.92f, 0.16f), 48f);

        public Bull bull;
        public Interactable spot;
        public Transform dice;
        public Transform[] greenPieces, bluePieces;
        public Material gold;
        public AudioSource shakeSound, hitSound, tickSound;
        public AudioClip[] hits;

        public event Action Sat;                                      // both are in their places, before the first word
        public event Action<bool> Over;
        [NonSerialized] public string greeting = "ludo_again";
        [NonSerialized] public float fast = 1f;                       // tests play faster
        [NonSerialized] public Func<LudoRules, int> auto;             // a test or a demo chooses the piece (-1 = not yet)
        public LudoRules Rules { get; private set; }                  // null = no game begun
        public bool Playing { get; private set; }

        LudoPanel _panel;
        Player _p;
        internal Transform[][] _pieces;
        readonly Transform[] _rings = new Transform[2], _goals = new Transform[2];
        readonly List<Vector2Int> _track = new();
        internal readonly List<int> _can = new();
        Transform _eye, _lens;                                        // what Bholu looks at; where the camera stands
        float _fov;
        bool _left, _asked, _saidSix;
        internal int _picked = -1;
        View _view;

        void Awake()
        {
            for (int r = 13; r > 8; r--) _track.Add(new(6, r));
            for (int c = 5; c >= 0; c--) _track.Add(new(c, 8));
            _track.Add(new(0, 7));
            for (int c = 0; c < 6; c++) _track.Add(new(c, 6));
            for (int r = 5; r >= 0; r--) _track.Add(new(6, r));
            _track.Add(new(7, 0)); _track.Add(new(8, 0));
            for (int k = 0; k < 26; k++) _track.Add(new Vector2Int(14, 14) - _track[k]);      // the other half is the same, turned round
            _pieces = new[] { greenPieces, bluePieces };
            var ring = Torus(0.0195f, 0.0245f); var goal = Torus(0.0125f, 0.0165f);
            for (int k = 0; k < 2; k++) { _rings[k] = Ring(ring); _goals[k] = Ring(goal); }
            _eye = Child("Eye"); _lens = Child("Lens");
            spot.normal = Use;
            PlacePieces();
            dice.localPosition = new Vector3(0.45f, Top + Half, -0.06f);
        }

        Transform Child(string n) { var t = new GameObject(n).transform; t.SetParent(transform, false); return t; }

        Transform Ring(Mesh m)
        {
            var t = Child("Ring");
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = m;
            var r = t.gameObject.AddComponent<MeshRenderer>();
            r.sharedMaterial = gold;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            t.gameObject.SetActive(false);
            return t;
        }

        static Mesh Torus(float inner, float outer)
        {
            const int N = 24, K = 6;
            float mid = (inner + outer) / 2f, r = (outer - inner) / 2f;
            var v = new Vector3[N * K]; var ix = new int[N * K * 6]; int q = 0;
            for (int i = 0; i < N; i++)
                for (int k = 0; k < K; k++)
                {
                    float a = i * Mathf.PI * 2f / N, b = k * Mathf.PI * 2f / K, w = mid + Mathf.Cos(b) * r;
                    v[i * K + k] = new Vector3(Mathf.Cos(a) * w, Mathf.Sin(b) * r * 0.4f, Mathf.Sin(a) * w);
                    int c = i * K + k, d = i * K + (k + 1) % K, e = (i + 1) % N * K + k, f = (i + 1) % N * K + (k + 1) % K;
                    ix[q++] = c; ix[q++] = d; ix[q++] = e; ix[q++] = d; ix[q++] = f; ix[q++] = e;
                }
            return new Mesh { vertices = v, triangles = ix };
        }

        void Update()
        {
            for (int k = 0; k < 2; k++)
            {
                bool on = k < _can.Count;
                if (_rings[k].gameObject.activeSelf != on) { _rings[k].gameObject.SetActive(on); _goals[k].gameObject.SetActive(on); }
                if (!on) continue;
                Vector3 p = _pieces[0][_can[k]].localPosition, to = Place(0, _can[k], Rules.Goal(0, _can[k], Rules.rolled));
                float big = 1f + 0.10f * Mathf.Sin(Time.time * 7f);
                _rings[k].localPosition = new Vector3(p.x, Paper + 0.002f, p.z);
                _rings[k].localScale = new Vector3(big, 1f, big);
                _goals[k].localPosition = new Vector3(to.x, Paper + 0.002f, to.z);
            }
        }

        // --- where things are -----------------------------------------------------------------------

        static Vector3 Field(Vector2 c) => new((c.x - 7f) * Cell, Paper, -(c.y - 7f) * Cell);

        /// where a piece stands when it is at this point of its way
        internal Vector3 Place(int player, int n, int at)
        {
            float turn = player == 0 ? 1f : -1f;                      // the second player's side is the same picture turned round
            Vector2 c = new(7, 7);
            if (at == LudoRules.Yard) c += new Vector2(-6f + 2f * n, 6f) * turn;
            else if (at == LudoRules.Home) c += new Vector2(-0.42f + 0.84f * n, 1f) * turn;
            else if (at > LudoRules.Last) c += new Vector2(0, 6 - (at - LudoRules.Last - 1)) * turn;
            else c = _track[LudoRules.Track(player, at)];
            return Field(c);
        }

        /// all pieces to their places; two on one field stand side by side
        internal void PlacePieces(float time = 0f)
        {
            var spots = new Dictionary<Vector2Int, List<(Transform t, Vector3 v)>>();
            for (int p = 0; p < 2; p++)
                for (int n = 0; n < 2; n++)
                {
                    Vector3 v = Place(p, n, Rules != null ? Rules.pieces[p][n] : n == 0 ? 0 : LudoRules.Yard);
                    var k = new Vector2Int(Mathf.RoundToInt(v.x * 1000f), Mathf.RoundToInt(v.z * 1000f));
                    if (!spots.TryGetValue(k, out var l)) spots[k] = l = new();
                    l.Add((_pieces[p][n], v));
                }
            foreach (var here in spots.Values)
                for (int i = 0; i < here.Count; i++)
                {
                    float a = Mathf.PI * 2f * i / here.Count + 0.6f;
                    Vector3 to = here[i].v + (here.Count == 1 ? Vector3.zero : new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 0.0105f), from = here[i].t.localPosition;
                    var t = here[i].t;
                    if (time <= 0f) t.localPosition = to;
                    else Async.Over(time, k => t.localPosition = Vector3.Lerp(from, to, k), Ease.Linear).Forget();
                }
        }

        // --- a visit to the table -------------------------------------------------------------------

        public async Awaitable Use(Player player)
        {
            _p = player;
            Playing = true;
            player.busy = true;
            var hud = Game.I.hud;
            _panel = hud.ludo;
            _left = false;
            Vector3 from = player.transform.position; float yaw = player.Yaw;
            Vector3 bullAt = bull.transform.position; Quaternion bullTurn = bull.transform.rotation;
            var watch = bull.watch;
            await hud.Fade(true);
            SitDown();
            LookNow(Persons);
            _eye.localPosition = dice.localPosition;
            player.view.Take(_lens, () => _fov);
            if (Rules == null || Rules.winner >= 0)
            {
                Rules = new LudoRules();
                _saidSix = false;
                PlacePieces();
            }
            string words = greeting;                                  // a mission that starts now already changes it for the next time
            Sat?.Invoke();
            await Async.Wait(0.25f);
            await hud.Fade(false);
            await Game.I.dialogue.Play(words);
            bull.watch = _eye;
            bull.nod = 1f;
            await LookTo(Board, 0.8f);
            ShowPanel(true);
            _panel.Leave += Leave; _panel.Roll += Ask; _panel.Tapped += Tap;
            while (Rules.winner < 0 && !_left)
            {
                if (Rules.turn == 0) await MyTurn();
                else await HisTurn();
            }
            _panel.Leave -= Leave; _panel.Roll -= Ask; _panel.Tapped -= Tap;
            _can.Clear();
            ShowPanel(false);
            await Game.I.dialogue.Quiet();
            bull.nod = 0f;
            bull.watch = watch;
            bool won = Rules.winner == 0;
            await Scene(Rules.winner < 0 ? "ludo_leave" : won ? "ludo_won" : "ludo_lost", false);
            await hud.Fade(true);
            bull.transform.SetPositionAndRotation(bullAt, bullTurn);
            StandUp(from, yaw);
            await Async.Wait(0.2f);
            await hud.Fade(false);
            player.busy = false;
            Playing = false;
            if (Rules.winner >= 0) Over?.Invoke(won);
        }

        void SitDown()
        {
            _p.Solid = false;
            _p.speed = 0f;
            _p.transform.SetPositionAndRotation(Ground(Sit), transform.rotation);
            float seat = Ground(Sit + new Vector3(0, 0, -0.30f), 0.9f).y - _p.transform.position.y;
            _p.hero.transform.localPosition = Vector3.zero;
            _p.hero.Seat = seat - Sofa;
            _p.hero.Act("sit", 0f).Forget();
            _p.hero.ShowLook("smug");
            bull.transform.SetPositionAndRotation(Ground(Stand), transform.rotation * Quaternion.AngleAxis(180, Vector3.up));
            Physics.SyncTransforms();
        }

        void StandUp(Vector3 at, float yaw)
        {
            var h = _p.hero;
            h.Seat = 0f;
            h.limbs.hand = h.limbs.bend = 0f;
            h.eyesView = false;
            h.Idle();
            _p.Solid = true;
            Physics.SyncTransforms();
            _p.Put(at, yaw);
            _p.view.GiveBack();
        }

        /// the ground, or whatever stands on it, below a point of the table's own space
        Vector3 Ground(Vector3 at, float from = 0.45f)
        {
            Vector3 g = transform.TransformPoint(new Vector3(at.x, 0, at.z));
            return Physics.Raycast(g + Vector3.up * from, Vector3.down, out var hit, from + 1f, Layers.SolidMask, QueryTriggerInteraction.Ignore) ? hit.point : g;
        }

        void ShowPanel(bool on)
        {
            _panel.Show(on);
            _panel.CanRoll(false);
            Game.I.hud.objective.hidden = on;
        }

        void Leave() => _left = true;
        void Ask() => _asked = true;

        /// a tap on the free part of the screen, in canvas pixels
        void Tap(Vector2 at)
        {
            var hud = Game.I.hud;
            if (_can.Count == 0)
            {
                if (_panel.RollShown && Vector2.Distance(at, hud.OnCanvas(dice.position)) < 110f) Ask();
                return;
            }
            float near = 130f;
            foreach (int n in _can)
                foreach (Vector3 v in new[] { _pieces[0][n].position + Vector3.up * 0.02f, transform.TransformPoint(Place(0, n, Rules.Goal(0, n, Rules.rolled))) })
                {
                    float d = Vector2.Distance(at, hud.OnCanvas(v));
                    if (d < near) { near = d; _picked = n; }
                }
        }

        // --- turns ----------------------------------------------------------------------------------

        Awaitable Wait(float s) => Async.Wait(s * fast);

        async Awaitable MyTurn()
        {
            _panel.Say(0, "YOUR TURN", Rules.sixes == 0 ? "Tap ROLL" : "Six! Roll again");
            _panel.CanRoll(true);
            _asked = auto != null;
            while (!_asked && !_left) await Async.Frame();
            _panel.CanRoll(false);
            if (_left) return;
            var r = Rules.Roll();
            _panel.Say(0, "YOUR TURN", "");
            await HandThrow(r.value);
            if (r.lost)
            {
                _panel.Say(0, "THREE SIXES!", "Turn lost");
                await Game.I.dialogue.Quiet();
                await Scene("ludo_three");
                return;
            }
            if (r.value == 6 && (!_saidSix || Rules.sixes == 2 || UnityEngine.Random.value < 0.25f)) { _saidSix = true; Word("ludo_six"); }
            if (r.moves.Count == 0)
            {
                _panel.Say(0, $"YOU ROLLED {r.value}", "No piece can move");
                await Wait(0.9f);
                return;
            }
            int n = r.moves[0];
            bool same = r.moves.TrueForAll(k => Rules.pieces[0][k] == Rules.pieces[0][n]);
            if (r.moves.Count > 1 && !same)
            {
                _panel.Say(0, $"YOU ROLLED {r.value}", "Tap a green piece");
                _picked = -1;
                _can.AddRange(r.moves);
                while (_picked < 0 && !_left)
                {
                    if (auto != null) _picked = auto(Rules);
                    await Async.Frame();
                }
                _can.Clear();
                n = _picked >= 0 ? _picked : Rules.Choose(1f);        // left in the middle of a move: it still counts
            }
            else
            {
                _panel.Say(0, $"YOU ROLLED {r.value}", "");
                await Wait(0.2f);
            }
            await Go(Rules.Move(n));
        }

        async Awaitable HisTurn()
        {
            _panel.Say(1, "BHOLU'S TURN", Rules.sixes == 0 ? "" : "Six! He rolls again");
            _eye.localPosition = dice.localPosition;
            await Wait(0.5f);
            var r = Rules.Roll();
            await NoseThrow(r.value);
            _panel.Say(1, $"BHOLU ROLLED {r.value}", r.lost ? "Three sixes! Turn lost" : r.moves.Count == 0 ? "No piece can move" : "");
            if (r.moves.Count == 0) { await Wait(0.8f); return; }
            await Wait(0.35f);
            await Go(Rules.Move(Rules.Choose()));
        }

        /// shows one move
        async Awaitable Go(LudoRules.MoveResult m)
        {
            var piece = _pieces[m.player][m.piece];
            for (int k = 0; k < m.path.Count; k++)
            {
                Vector3 from = piece.localPosition, to = Place(m.player, m.piece, m.path[k]);
                await Async.Over(Hop * fast, x =>
                {
                    piece.localPosition = Vector3.Lerp(from, to, x) + Vector3.up * (Mathf.Sin(x * Mathf.PI) * 0.028f);
                    _eye.localPosition = piece.localPosition;
                }, Ease.Linear);
                tickSound.pitch = 1f + 0.03f * k;
                tickSound.PlayOneShot(tickSound.clip, Levels.Of(Bus.Sfx));
            }
            foreach (int n in m.cut)
            {
                var gone = _pieces[1 - m.player][n];
                Vector3 from = gone.localPosition, to = Place(1 - m.player, n, LudoRules.Yard);
                Hit(0f);
                await Async.Over(0.6f * fast, x =>
                {
                    gone.localPosition = Vector3.Lerp(from, to, x) + Vector3.up * (Mathf.Sin(x * Mathf.PI) * 0.16f);
                    gone.localRotation = Quaternion.Euler(-x * 720f, 0, x * 360f);
                }, Ease.Linear);
                gone.localRotation = Quaternion.identity;
                tickSound.PlayOneShot(tickSound.clip, Levels.Of(Bus.Sfx));
            }
            PlacePieces(0.1f);
            for (int p = 0; p < 2; p++) _panel.Home(p, Array.FindAll(Rules.pieces[p], at => at == LudoRules.Home).Length);
            await Wait(0.2f);
            if (Rules.winner >= 0) return;
            if (m.cut.Count > 0)
            {
                await Game.I.dialogue.Quiet();
                await Scene(m.player == 0 ? "ludo_cut" : "ludo_was_cut");
            }
            else if (m.home && m.player == 0) Word("ludo_home");
        }

        // --- dice -----------------------------------------------------------------------------------

        /// the dice slides to his hand, he shakes it and throws
        async Awaitable HandThrow(int value)
        {
            var h = _p.hero; var l = h.limbs;
            Vector3 grab = new(0.30f, Top + 0.05f, -0.36f), beside = new(0, 0.03f, -0.05f), was = dice.localPosition;
            l.handAt = transform.TransformPoint(grab + beside);
            await Async.Over(0.25f * fast, k => { l.hand = k; l.bend = 24f * k; dice.localPosition = Vector3.Lerp(was, new Vector3(0.30f, Top + Half, -0.33f), k); });
            shakeSound.PlayAt(shakeSound.clip, -4f);
            void InHand() => dice.position = h.MiddleR.position + Vector3.down * 0.036f;
            h.Posed += InHand;
            await Async.Over(0.5f * fast, x =>
            {
                Vector3 at = Vector3.Lerp(grab, new Vector3(0.27f, Top + 0.26f, -0.40f), Mathf.Min(x * 2.5f, 1f)) + new Vector3(Mathf.Sin(x * 34f) * 0.022f, Mathf.Cos(x * 29f) * 0.014f, 0);
                l.handAt = transform.TransformPoint(at + beside);
                l.grip = Mathf.Min(x * 5f, 1f);
                dice.localRotation = Quaternion.Euler(-x * 516f, -x * 401f, 0);
                dice.localScale = Vector3.one * 0.8f;
            }, Ease.Linear);
            h.Posed -= InHand;
            dice.localScale = Vector3.one;
            l.grip = 0f;
            Vector3 hand = l.handAt, open = transform.TransformPoint(new Vector3(0.33f, Top + 0.20f, -0.24f));
            Async.Over(0.12f * fast, k => l.handAt = Vector3.Lerp(hand, open, k)).Forget();
            Async.Over(0.35f * fast, k => { l.hand = 1f - k; l.bend = 24f * (1f - k); }, Ease.InOut, 0.2f * fast).Forget();
            await RollTo(new Vector3(0.455f + UnityEngine.Random.Range(-0.025f, 0.025f), 0, UnityEngine.Random.Range(-0.05f, 0.06f)), value, 0.13f);
        }

        /// Bholu's way: his nose
        async Awaitable NoseThrow(int value)
        {
            _eye.localPosition = dice.localPosition;
            Nod().Forget();
            await Wait(0.26f);
            await RollTo(new Vector3(0.455f + UnityEngine.Random.Range(-0.025f, 0.025f), 0, UnityEngine.Random.Range(-0.16f, 0.02f)), value, 0.11f);
        }

        async Awaitable Nod()
        {
            await Async.To(1f, 1.4f, 0.28f * fast, v => bull.nod = v);
            await Async.To(1.4f, 1f, 0.22f * fast, v => bull.nod = v);
        }

        static readonly float[] Bumps = { 0.30f, 0.58f, 0.78f };

        /// tumbles from where it is to a place on the wood and ends with this number on top
        async Awaitable RollTo(Vector3 to, int value, float high)
        {
            Vector3 from = dice.localPosition;
            to.y = Top + Half;
            Vector3 flat = (to - from).Flat();
            if (flat.magnitude < 0.02f) flat = new Vector3(0.05f, 0, 0.1f);
            Vector3 axis = Vector3.Cross(Vector3.up, flat.normalized);
            Quaternion stand = Quaternion.AngleAxis(UnityEngine.Random.Range(-34f, 34f), Vector3.up) * Upright(value);
            float low = Mathf.Max(from.y - Top - Half, 0f);
            int step = 0;
            await Async.Over(0.95f * fast, x =>
            {
                float slow = 1f - Mathf.Pow(1f - x, 2f);
                Quaternion q = Quaternion.AngleAxis(-810f * Mathf.Pow(1f - x, 1.7f), axis) * Quaternion.AngleAxis(74.5f * Mathf.Pow(1f - x, 2f), Vector3.up) * stand;
                float hop = 0f;
                if (x < 0.30f) hop = Mathf.Lerp(low, 0f, x / 0.30f) + high * (1f - low / 0.3f) * Mathf.Sin(x / 0.30f * Mathf.PI);
                else if (x < 0.58f) hop = high * 0.45f * Mathf.Sin((x - 0.30f) / 0.28f * Mathf.PI);
                else if (x < 0.78f) hop = high * 0.14f * Mathf.Sin((x - 0.58f) / 0.20f * Mathf.PI);
                // its lowest corner touches the wood, the edges are round
                float corner = Half * (Mathf.Abs((q * Vector3.right).y) + Mathf.Abs((q * Vector3.up).y) + Mathf.Abs((q * Vector3.forward).y)) * 0.93f;
                dice.SetLocalPositionAndRotation(new Vector3(Mathf.Lerp(from.x, to.x, slow), Top + Mathf.Max(corner, Half) + Mathf.Max(hop, 0f), Mathf.Lerp(from.z, to.z, slow)), q);
                if (step < Bumps.Length && x >= Bumps[step]) Hit(-5f * step++);
            }, Ease.Linear);
            dice.SetLocalPositionAndRotation(to, stand);
            _eye.localPosition = to;
        }

        void Hit(float db) => hitSound.PlayOneShot(hits[UnityEngine.Random.Range(0, hits.Length)], Levels.Db(db) * Levels.Of(Bus.Sfx));

        /// the turn that brings this number to the top
        public static Quaternion Upright(int value) => value switch
        {
            1 => Quaternion.identity, 6 => Quaternion.AngleAxis(180, Vector3.right), _ => Quaternion.FromToRotation(Faces[value], Vector3.up),
        };

        /// the number that is on top now, for tests
        public int OnTop()
        {
            int best = 1;
            for (int v = 2; v <= 6; v++) if ((dice.rotation * Faces[v]).y > (dice.rotation * Faces[best]).y) best = v;
            return best;
        }

        // --- camera and words -----------------------------------------------------------------------

        void LookNow(View v)
        {
            _view = v;
            _p.hero.eyesView = v.Fov == Board.Fov;
            _lens.SetLocalPositionAndRotation(v.From, Quaternion.LookRotation(v.At - v.From));
            _fov = v.Fov;
        }

        async Awaitable LookTo(View v, float time)
        {
            _p.hero.eyesView = v.Fov == Board.Fov;
            Vector3 from = _view.From, at = _view.At; float fov = _view.Fov;
            await Async.Over(time * fast, x =>
            {
                Vector3 p = Vector3.Lerp(from, v.From, x);
                _lens.SetLocalPositionAndRotation(p, Quaternion.LookRotation(Vector3.Lerp(at, v.At, x) - p));
                _fov = Mathf.Lerp(fov, v.Fov, x);
            });
            _view = v;
        }

        /// a talk that shows both faces, then back to the board
        async Awaitable Scene(string talk, bool back = true)
        {
            if (_panel.Shown) ShowPanel(false);
            LookNow(Persons);
            bull.nod = 0f;
            await Game.I.dialogue.Play(talk);
            if (!back) return;
            bull.nod = 1f;
            _p.hero.ShowLook("smug");
            LookNow(Board);
            ShowPanel(true);
        }

        /// a word while the game goes on
        void Word(string talk) { Game.I.dialogue.Play(talk, true).Forget(); }
    }
}
