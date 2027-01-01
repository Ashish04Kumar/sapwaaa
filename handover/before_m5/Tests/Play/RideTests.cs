using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Sapuwa.PlayTests
{
    /// <summary>Gets into the rickshaw, drives, steers, brakes, crashes and gets out.</summary>
    class DriveTest : PlayTest
    {
        readonly List<float> _knocks = new();
        protected override void Before() { Save.Finish("M01"); Save.Finish("M02"); }
        Vector3 At => auto.transform.position;

        protected override async Awaitable Go()
        {
            auto.Crashed += _knocks.Add;
            Check("stands on its wheels", Mathf.Abs(GroundAt(At) - At.y) < 0.04f, $"{GroundAt(At) - At.y:0.000} m off");
            await Near(auto.spots[0], 0.7f); await Frames(12);
            Check("button says DRIVE", hud.action.Text == "DRIVE" && p.interactor.Current, hud.action.Text);
            await Snap("d_0");
            await Tap();
            await Until(() => auto.driver && p.interactor.held, 8f, "getting in");
            float top = 0f;
            void Head() { if (auto.driver) foreach (string n in new[] { "eye_l", "eye_r", "Head" }) top = Mathf.Max(top, auto.shell.InverseTransformPoint(Bone(n)).y); }
            p.hero.Posed += Head;
            await Frames(30);
            var l = p.hero.limbs;
            Check("sits inside with a hand on each grip", auto.driver == p && l.miss < 0.03f && l.missL < 0.03f, Hands);
            Check("head is under the roof", top < 1.767f && top > 1f, $"{top:0.00} m, the roof is at 1.77");
            Check("buttons EXIT and HORN", hud.action.Text == "EXIT" && hud.horn.Hit(hud.horn.Centre) && hud.stick.Shown, hud.action.Text);
            await Snap("d_1");
            if (shots != null)
            {
                var eye = new GameObject("eye").transform;
                eye.SetParent(auto.transform, false);
                cam.Take(eye, () => 40f);
                foreach (var (n, from, to) in new[] { ("a", new Vector3(-2.2f, 1.35f, 1.9f), new Vector3(0, 1.1f, 0.5f)), ("b", new Vector3(0.9f, 1.45f, 0.05f), new Vector3(-0.1f, 1.05f, 0.75f)), ("c", new Vector3(-2.6f, 1.2f, 0.45f), new Vector3(0, 1f, 0.3f)) })
                {
                    eye.SetLocalPositionAndRotation(from, Quaternion.LookRotation(to - from));
                    await Frames(4); await Snap("d_close_" + n);
                }
                cam.GiveBack();
            }

            Park(new(0.9f, 0, -11f), 0); await Frames(5);
            Aim(0, 1); await Frames(60);
            float v1 = auto.speed;
            await Frames(85);
            Check("pulls away smoothly", v1 > 2.5f && v1 < 5f && auto.speed > 6f, $"{v1:0.0} m/s after 1 s, {auto.speed:0.0} after 2.4");
            await Snap("d_2");
            float z = At.z;
            Aim(0, -1);
            for (int t = 0; auto.speed > 0.05f && t < 300; t++) await Frames(1);
            Check("brakes", At.z - z < 7f, $"stops in {At.z - z:0.0} m");
            await Frames(60);
            Check("then goes backwards", auto.speed < -1.5f, auto.speed);
            LetGo(); await Frames(150);
            Check("rolls to a stop alone", Mathf.Abs(auto.speed) < 0.05f, auto.speed);

            Park(new(0, 0, -3f), 0); await Frames(5);
            Aim(0.72f, 0.6f); await Frames(100);
            float turned = Mathf.DeltaAngle(0, auto.transform.eulerAngles.y);
            Check("stick to the right steers to the right", turned > 25f, $"{turned:0} degrees in 1.7 s");
            await Snap("d_3");
            LetGo();

            foreach (string w in new[] { "house", "edge", "bull" })
            {
                _knocks.Clear();
                if (w == "edge") Park(new(14, 0, -8), 90);
                else if (w == "bull") Park(new(-1.2f, 0, -2.6f), M.Yaw(bull.transform.position - new Vector3(-1.2f, 0, -2.6f)));
                else Park(new(-1.2f, 0, 5.4f), -90);
                await Frames(5);
                Aim(0, 1); await Frames(170); await Snap("d_hit_" + w); LetGo();
                Check("stops at the " + w, _knocks.Count > 0 && Mathf.Abs(At.x) < 23.5f, $"knock of {(_knocks.Count > 0 ? _knocks[0] : 0):0.0} m/s, now at {At}");
            }
            Check("nothing overlaps", !auto.Touches(At, auto.transform.eulerAngles.y), At);

            var r = new System.Random(seed + 2);
            float R(float a, float b) => Mathf.Lerp(a, b, (float)r.NextDouble());
            Park(new(0.6f, 0, -6f), 0);
            int lost = 0, under = 0, stuck = 0;
            float worst = 0f;
            Vector3 was = At;
            for (int i = 0; i < 240; i++)
            {
                Aim(R(-1, 1), R(0, 1) < 0.75f ? 1f : -0.9f);
                await Frames(30);
                if (Mathf.Abs(At.x) > 24.5f || At.z < -14.5f || At.z > 48.5f) lost++;
                if (Mathf.Abs(At.y - GroundAt(At)) > 0.35f) under++;
                float tilt = Vector3.Angle(auto.shell.up, Vector3.up);
                if (tilt > 15f) Note($"tilt {tilt:0} at {At}");
                worst = Mathf.Max(worst, tilt);
                if (i % 12 != 11) continue;
                if (Vector3.Distance(was, At) < 0.3f)            // a player would now back out
                {
                    Vector3 here = At; int tries = 0;
                    foreach (var (x, y) in new[] { (0.3f, -1f), (0f, -1f), (-0.6f, -1f), (0.6f, 0.8f), (-0.6f, 0.8f) }) { tries++; Aim(x, y); await Frames(120); if (Vector3.Distance(here, At) > 1.2f) break; }
                    float away = Vector3.Distance(here, At);
                    if (away < 1.2f) stuck++;
                    Note($"stood still at {here}, got {away:0.0} m away with try {tries}");
                }
                was = At;
            }
            LetGo();
            Check("two minutes wild: never outside, never off the ground", lost == 0 && under == 0, $"{lost} and {under} of 240");
            Check("never tips over", worst < 22f, $"{worst:0} degrees at most");
            Check("backing out always works", stuck == 0, $"{stuck} of 20");

            Park(new(0.6f, 0, -5f), 0); await Frames(30);
            await Tap();
            await Until(() => !p.riding && !p.busy, 6f, "getting out"); await Frames(20);
            Check("gets out beside it", !auto.driver && Vector3.Distance(p.transform.position, At) < 1.6f, $"{Vector3.Distance(p.transform.position, At):0.00} m from its middle");
            Check("hands and body are his own again", l.hand == 0f && l.handL == 0f && p.hero.transform.localPosition.magnitude < 0.02f && p.hero.Clip == "idle", p.hero.transform.localPosition);
            await Snap("d_4");
            Vector3 stood = p.transform.position;
            await Stick(-0.9f, 0.3f, 80);
            Check("and can walk away", Vector3.Distance(p.transform.position, stood) > 1.5f, $"{Vector3.Distance(p.transform.position, stood):0.0} m");
            Check("the rickshaw stays where it is", Mathf.Abs(auto.speed) < 0.01f && !auto.engine.isPlaying, auto.speed);
        }
    }

    /// <summary>Mission 2: once badly, so that it fails, then well.</summary>
    class MatkaTest : PlayTest
    {
        Dialogue Talk => Game.I.dialogue;

        protected override async Awaitable Go()
        {
            Check("not before mission 1", !Missions.IsNew("M02") && !pots.letter.usable, Missions.NextGiver());
            Save.Finish("M01"); Save.AddMoney(50);
            Missions.SetNote("");
            Check("the marker shows the letter box", Missions.NextGiver() == "letter" && Goal.Find("letter"), Missions.NextGiver());
            Vector3 home = auto.transform.position; float homeYaw = auto.transform.eulerAngles.y;
            await LetterAndIn();
            Check("four pots in the back", pots.pots.Count == 4 && Missions.Step.id == "drop_1", Missions.Step?.text + Missions.Note);
            await Until(() => !Talk.Running, 8f);

            for (int i = 0; i < 2; i++)                             // badly: twice hard into the mud house
            {
                Park(new(3.2f, 0, 5.4f), -90); await Frames(80);
                Aim(0, 1); await Frames(120); LetGo(); await Frames(30);
                Note($"after knock {i + 1}: {pots.pots.Count} pots left");
                if (i == 0) { Check("a hard knock breaks a pot", pots.pots.Count < 4, Missions.Note); await Snap("x_1"); }
            }
            await Until(() => Missions.Running == null, 15f, "the mission to fail");
            Check("too few pots: failed", !Save.Done("M02") && Save.Money == 50 && Missions.IsNew("M02"), said[^1]);
            await Frames(30); await Snap("x_2");
            await Tap();
            await Until(() => !p.riding && !p.busy, 6f, "getting out");

            Park(home, homeYaw);
            await LetterAndIn();
            Check("four new pots", pots.pots.Count == 4, pots.pots.Count);
            await Until(() => !Talk.Running, 8f); await Frames(10); await Snap("x_3");
            Vector3[] stop = { new(1.8f, 0, -3.4f), new(0.6f, 0, -4.4f), new(0.5f, 0, -4.8f) };
            for (int n = 0; n < 3; n++)
            {
                var d = pots.drops[n];
                Check($"the marker shows house {n + 1}", Missions.Step.target == "drop_" + (n + 1) && Goal.Find(Missions.Step.target).transform == d.transform, Missions.Step.text);
                Park(d.transform.TransformPoint(stop[n]), d.transform.eulerAngles.y - 90f); await Frames(20);
                await Tap();                                            // EXIT
                await Until(() => !p.riding && !p.busy, 6f, "getting out"); await Frames(15);
                Vector3 to = d.transform.position;
                var t = pots._takes.OrderBy(x => Vector3.Distance(x.transform.position, to)).First();
                await Near(t, 0.35f); await Frames(15);
                Check("button says TAKE", hud.action.Text == "TAKE", hud.action.Text);
                await Tap();
                await Until(() => p.busy, 2f); await Until(() => !p.busy, 9f); await Frames(6);
                var l = p.hero.limbs;
                Check("carries it with both hands", p.carrying is ClayPot && l.miss < 0.03f && l.missL < 0.03f, Hands);
                Sees("after TAKE " + (n + 1)); await Snap("x_4_" + n);
                Vector3 from = p.transform.position;
                var way = p.WayTo(to);
                way.Add(to);
                foreach (Vector3 v in way)                              // on foot with the stick, no jumps
                    for (int i = 0; M.FlatDistance(p.transform.position, v) > (v == to ? 0.9f : 0.35f) && i < 900; i++) { Vector2 a = Towards(v, 0.6f); Aim(a.x, a.y); await Frames(1); }
                LetGo(); await Frames(20);
                Check($"walks to the door of house {n + 1}", hud.action.Text == "PUT" && p.interactor.Current == d, $"{Vector3.Distance(from, p.transform.position):0.0} m, button {hud.action.Text}");
                int before = said.Count;
                await Tap();
                await Until(() => l.bend > 60f, 6f, "bending down"); await Snap("x_5_" + n);
                await Until(() => cam.Framing, 6f); await Frames(75); Sees("talking at house " + (n + 1)); await Snap("x_7_" + n);
                await Until(() => !p.busy, 15f);
                Vector3 pot = pots.given[n].transform.position;
                Check($"pot stands on the ground at house {n + 1}", Mathf.Abs(pot.y - GroundAt(pot, 0.5f)) < 0.03f && said.Count > before, $"{(pot.y - GroundAt(pot, 0.5f)) * 1000f:0} mm off; {said[^1]}");
                await Snap("x_6_" + n);
                await Frames(40); Sees("after house " + (n + 1));
                if (n == 2) break;
                await Near(auto.spots[t == pots._takes[1] ? 1 : 0], 0.3f); await Frames(15);
                Check("button says DRIVE again", hud.action.Text == "DRIVE", hud.action.Text);
                await Tap();
                await Until(() => p.riding && p.interactor.held, 8f, "getting in"); await Frames(10);
            }
            Check("done, with the extra pot", Save.Done("M02") && Save.Money == 160, "₹" + Save.Money);
            Check("the next mission is Ludo", Missions.NextGiver() == "ludo", Missions.NextGiver());
        }

        async Awaitable LetterAndIn()
        {
            await Near(pots.letter, 0.6f); await Frames(12);
            Check("button says READ", hud.action.Text == "READ", hud.action.Text);
            await Tap();
            await Until(() => Talk.Running, 8f); await Frames(60); await Snap("x_0");
            await Until(() => Missions.IsRunning("M02") && !p.busy, 30f);
            Check("objective: get in", Missions.IsOn("M02", "auto") && Missions.Step.target == "auto", Missions.Step?.text);
            await Near(auto.spots[0], 0.6f); await Frames(12);
            await Tap();
            await Until(() => p.riding && p.interactor.held, 8f, "getting in"); await Frames(10);
        }

        /// the camera is above the ground, not too close, and nothing hides his chest
        void Sees(string when)
        {
            Vector3 c = cam.lens.transform.position, chest = p.transform.position + Vector3.up * 1.2f;
            bool hidden = Physics.Linecast(chest, c, out var hit, Layers.VehicleMask);
            float up = c.y - GroundAt(new Vector3(c.x, p.transform.position.y, c.z), 0.3f);
            Check("camera " + when, Vector3.Distance(c, chest) > 1.2f && up > 0.15f && !hidden, $"{Vector3.Distance(c, chest):0.0} m away, {up:0.0} m up, {(hidden ? "behind " + hit.collider.name : "free")}");
        }
    }

    /// <summary>Whole games of Ludo against Bholu: mission 3, leaving, going on, a second game.</summary>
    class LudoTest : PlayTest
    {
        readonly List<bool> _results = new();
        protected override void Before() { Save.Finish("M01"); Save.Finish("M02"); }

        protected override async Awaitable Go()
        {
            table.Over += _results.Add;
            Check("the marker shows the table", Missions.NextGiver() == "ludo" && Goal.Find("ludo"), Missions.NextGiver());
            Vector3 bullAt = bull.transform.position; Quaternion bullTurn = bull.transform.rotation;
            await Near(table.spot, 0.6f); await Snap("l_0");
            Check("button says PLAY", hud.action.Text == "PLAY" && p.interactor.Current == table.spot, hud.action.Text);
            Vector3 from = p.transform.position;
            await Tap();
            await Until(() => Game.I.dialogue.Running, 4f);
            Check("mission 3 starts", Missions.IsOn("M03", "win"), Missions.Step?.text);
            await Frames(50); await Snap("l_1");
            float foot = Bone("foot_l").y - p.transform.position.y;
            Check("his feet are on the ground", Mathf.Abs(foot - 0.114f) < 0.03f, $"ankle at {foot:0.000} m, seat raised {p.hero.Seat:0.000}");
            await Until(() => hud.ludo.Shown, 25f, "the board");
            Check("the mission's own opening was said", said[0].Contains("main gadha hoon"), said[0]);
            await Frames(45); await Snap("l_board");
            Check("Bholu bends over the board", bull.nod == 1f, bull.nod);
            table.fast = shots != null ? 1f : 0.35f;
            await Play(6);
            var was = table.Rules.pieces.Select(a => a.ToArray()).ToArray();
            await PressIt(hud.ludo.leave);
            await Until(() => !p.busy, 25f); await Frames(3);
            Check("he stands where he was", Vector3.Distance(p.transform.position, from) < 0.3f && p.hero.Clip == "idle" && Mathf.Abs(p.hero.transform.localPosition.y) < 0.02f, $"{Vector3.Distance(p.transform.position, from):0.00} m, {p.hero.Clip}");
            Check("Bholu is back too", bull.transform.position == bullAt && Quaternion.Angle(bull.transform.rotation, bullTurn) < 0.1f && bull.nod == 0f, bull.transform.position);
            Check("the panel is gone, the stick is back", !hud.ludo.Shown && hud.stick.Shown && !cam.Taken, hud.stick.Shown);
            Check("no result yet", _results.Count == 0 && Missions.IsOn("M03", "win"), _results.Count);
            await Sit();
            int moved = 0;
            for (int q = 0; q < 2; q++) for (int n = 0; n < 2; n++) moved += Mathf.Abs(table.Rules.pieces[q][n] - was[q][n]);
            Check("the game goes on where it was", moved <= 24, moved + " fields between");
            int games = 0;
            while (games < 8 && !Save.Done("M03"))
            {
                games++;
                int before = Save.Money, target = games;
                await Play(4000);
                await Until(() => !p.busy && _results.Count == target, 40f, "the result");
                if (_results.Count < target) return;
                bool won = _results[^1];
                Note($"game {games} {(won ? "won" : "lost")}, pieces {Pieces}");
                Check("money after game " + games, Save.Money - before == (won ? 60 : 0), Save.Money - before);
                Check("mission after game " + games, Save.Done("M03") == won && Missions.IsOn("M03", "win") != won, Save.Done("M03"));
                if (won) break;
                await Frames(20);
                await Sit();
            }
            await Frames(30); await Snap("l_9");
            Check("the mission was won in the end", Save.Done("M03"), games + " games");
            Check("counted", Save.Tally("ludo_won") == 1 && Save.Tally("ludo_lost") == games - 1, Save.Tally("ludo_lost"));
            await Frames(120);
            await Sit();
            Check("a fresh board", table.Rules.winner < 0 && Pieces == "0 -1 | 0 -1", Pieces);
            var s = table.Rules.pieces;
            s[0][0] = 56; s[0][1] = 50; s[1][0] = 3; s[1][1] = -1;
            table.Rules.turn = 0;
            table.PlacePieces();
            int had = Save.Money, done = _results.Count;
            await Play(4000);
            await Until(() => !p.busy && _results.Count > done, 40f, "the last result");
            Check("ten rupees for a later win", Save.Money - had == (_results[^1] ? 10 : 0), Save.Money - had);
        }

        string Pieces => string.Join(" | ", table.Rules.pieces.Select(a => string.Join(" ", a)));

        async Awaitable Sit()
        {
            await Near(table.spot, 0.6f);
            await Tap();
            await Until(() => hud.ludo.Shown, 25f, "the board");
        }

        async Awaitable PressIt(RoundButton b) { Vector2 c = b.Centre; Down(2, c); await Frames(1); Up(2, c); }

        /// taps ROLL and the pieces, for this many of his own rolls, and looks at the board after every move
        async Awaitable Play(int rolls)
        {
            int n = 0, asleep = 0;
            while (n < rolls && table.Rules.winner < 0 && p.busy)
            {
                asleep++;
                if (hud.ludo.RollShown && table.Rules.rolled == 0 && table.Rules.turn == 0)
                {
                    Board();
                    if (n < 7) await Snap("l_board_" + n);
                    await PressIt(hud.ludo.roll);
                    n++; asleep = 0;
                    if (shots != null && n < 4) for (int k = 0; k < 5; k++) { await Frames(14); await Snap($"l_roll_{n}_{k}"); }
                    await Frames(4);
                }
                else if (hud.ludo.Shown && table._can.Count > 0 && table._picked < 0)
                {
                    await Frames(3);
                    int pick = table.Rules.Choose(0.95f);
                    await Frames(1); await Snap("l_pick");
                    Vector2 at = hud.OnCanvas(table._pieces[0][pick].position + Vector3.up * 0.02f);
                    Down(2, at); await Frames(1); Up(2, at); await Frames(1);
                    int got = table._picked;
                    if (got != pick && got >= 0 && Vector3.Distance(table._pieces[0][pick].position, table._pieces[0][got].position) > 0.03f) Check("tapped piece moves", false, $"{got} instead of {pick}");
                    asleep = 0;
                    await Frames(3);
                }
                else await Frames(2);
                if (asleep > 1500) { Check("the game stands still", false, $"{Pieces} turn {table.Rules.turn} rolled {table.Rules.rolled}"); return; }
            }
        }

        /// pieces lie where the rules say, the dice lies on the wood
        void Board()
        {
            for (int q = 0; q < 2; q++)
                for (int n = 0; n < 2; n++)
                {
                    float d = Vector3.Distance(table._pieces[q][n].localPosition, table.Place(q, n, table.Rules.pieces[q][n]));
                    if (d > 0.012f) Check($"piece {q} {n} is in its place", false, $"{d:0.000} m away");
                }
            float y = table.dice.localPosition.y;
            if (Mathf.Abs(y - LudoTable.Top - LudoTable.Half) > 0.001f) Check("the dice lies on the wood", false, y);
        }
    }
}
