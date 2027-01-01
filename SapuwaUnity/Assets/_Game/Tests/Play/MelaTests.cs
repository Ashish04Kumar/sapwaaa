using System.Linq;
using UnityEngine;

namespace Sapuwa.PlayTests
{
    /// <summary>Driving and answering, for missions 9 to 12.</summary>
    abstract class FairTest : GlassesTest
    {
        protected Dialogue Words => Game.I.dialogue;
        protected abstract int Done { get; }
        protected override void Before() { for (int i = 1; i <= Done; i++) Save.Finish($"M{i:00}"); Save.AddCount("sheru"); }
        protected static T One<T>() where T : Object => Object.FindAnyObjectByType<T>();

        /// plays a scene to its end; the answers are given in turn
        protected async Awaitable Scene(string shot, System.Func<bool> on, params int[] answers)
        {
            int n = 0, a = 0;
            for (int f = 0; on() && f < 60 * 150; f++)
            {
                await Frames(1);
                if (Words.Question != null)
                {
                    await Frames(25); await Snap($"{shot}_ask{a}");
                    await TapAt(hud.choice.RowAt(answers[Mathf.Min(a++, answers.Length - 1)]).center);
                    continue;
                }
                if (said.Count <= n) continue;
                n = said.Count;
                if (shots != null) { await Frames(70); await Snap($"{shot}_{n}"); }
            }
            Check("the end of " + shot, !on(), string.Join(" | ", said.Select(s => s.Length > 34 ? s[..34] : s)));
        }

        protected async Awaitable Ask(Interactable spot, string verb, string shot, params int[] answers)
        {
            await Near(spot, 0.7f);
            Check("button says " + verb, hud.action.Text == verb && p.interactor.Current == spot, $"{hud.action.Text} {p.interactor.Current}");
            said.Clear();
            await Tap(); await Until(() => p.busy, 2f, "busy at " + shot);
            await Scene(shot, () => p.busy, answers);
        }

        protected async Awaitable GetInto()
        {
            await Near(auto.spots[0], 0.6f);
            await Tap(); await Until(() => p.riding && p.interactor.held, 8f, "getting in"); await Frames(5);
        }

        /// one frame of driving there
        protected void Steer(Vector3 to, float gas)
        {
            float off = Mathf.DeltaAngle(auto.transform.eulerAngles.y, M.Yaw(to - auto.transform.position));
            Aim(Mathf.Clamp(off / 25f, -0.9f, 0.9f), Mathf.Abs(off) > 50f ? 0.32f : gas);
        }

        protected async Awaitable Drive(Vector3 to, float gas, float near, System.Func<bool> until = null)
        {
            for (int f = 0; f < 60 * 40 && M.FlatDistance(auto.transform.position, to) > near && (until == null || !until()); f++) { Steer(to, gas); await Frames(1); }
        }

        /// slows down in time and stops in the ring
        protected async Awaitable Park2(Vector3 to)
        {
            await Drive(to, 0.7f, 9f);
            for (int f = 0; f < 60 * 15 && M.FlatDistance(auto.transform.position, to) > 1.2f; f++) { if (auto.speed > 4f) Aim(0, -0.5f); else Steer(to, 0.3f); await Frames(1); }
            await Halt();
        }

        protected async Awaitable Halt() { Aim(0, -1); for (int f = 0; f < 150 && auto.speed > 0.1f; f++) await Frames(1); LetGo(); }
    }

    /// <summary>Mission 9: catch eight pages, stay honest or take the money.</summary>
    class DiaryTest : FairTest
    {
        protected override int Done => 8;
        protected virtual bool Honest => true;

        protected override async Awaitable Go()
        {
            MeetSheru();
            var m = One<MissionDiary>();
            Check("Dada has the next mission", Missions.NextGiver() == "dada_diary" && m.dada.usable, Missions.NextGiver());
            await Ask(m.dada, "TALK", "d_start");
            Check("eight pages in the wind", Missions.IsOn("M09", "pages") && m._pages.Count(g => g.t.gameObject.activeInHierarchy) == 8, Missions.Note);
            MissionDiary.Page Nearest() => m._pages.Where(x => !x.had).OrderBy(x => M.FlatDistance(x.t.position, p.transform.position)).First();
            int fled = 0; float worst = 0f;
            for (int i = 0; i < 8 && Missions.IsOn("M09", "pages"); i++)
            {
                var g = Nearest(); float turn = i * 50f;
                Vector3 at = default;
                for (int k = 0; k < 12; k++, turn += 30f)              // from a side where nothing stands between
                {
                    at = g.t.position.Flat() + M.Yaw(turn) * new Vector3(0, 1f, -6f);
                    if (!Physics.CheckSphere(at, 0.4f, Layers.SolidMask) && !Physics.SphereCast(at, 0.35f, M.Yaw(turn) * Vector3.forward, out _, 6f, Layers.SolidMask)) break;
                }
                Place(new Vector3(at.x, 0.1f, at.z), turn);
                await Frames(30);
                g = Nearest();
                if (i == 0) Check("the marker shows the nearest page", M.FlatDistance(Goal.Find("page").transform.position, g.t.position) < 0.5f, hud.objective.TaskText);
                Vector3 was = g.t.position;
                int f = 0;
                for (; f < 60 * 25 && !g.had; f++)
                {
                    Vector2 v = Towards(g.t.position, 1f);
                    Aim(v.x, v.y); await Frames(1);
                    if (i < 2 && f % 25 == 0) await Snap($"d_run{i}_{f / 25:00}");
                }
                LetGo();
                if (M.FlatDistance(was, g.t.position) > 1.5f) fled++;
                worst = Mathf.Max(worst, f / 60f);
                Check("page " + (i + 1), g.had, $"{f / 60f:0.0} s, it went {M.FlatDistance(was, g.t.position):0.0} m, {g.t.position}");
                await Frames(40);
            }
            Check("the pages flee", fled >= 5, $"{fled} of 8, the slowest took {worst:0.0} s");
            await Until(() => Missions.IsOn("M09", "sheru"), 15f, "Sheru's turn");
            await Ask(sheru.spot, "TALK", "d_sheru", Honest ? 1 : 0);
            Check("the offer", Missions.IsOn("M09", "back") && Save.Money == (Honest ? 0 : 50), $"₹{Save.Money}, {Words.Chosen}");
            await Ask(m.dada, "TALK", "d_end");
            Check("the end", Save.Done("M09") && Save.Money == (Honest ? 130 : 150) && Save.Tally("gamchha") == (Honest ? 1 : 0), $"₹{Save.Money}");
            await Frames(10);
            Check("nothing is left over", m._pages.All(g => !g.t.gameObject.activeSelf) && !m.dada.usable && Missions.IsNew("M10") && sheru.spot.instead == null && p.hero.limbs.hand < 0.01f, Missions.NextGiver());
        }
    }

    class SoldDiaryTest : DiaryTest { protected override bool Honest => false; }

    /// <summary>Mission 10: through the rings with Bholu behind.</summary>
    class LaddooTest : FairTest
    {
        protected override int Done => 9;
        protected MissionLaddoo m;

        protected async Awaitable Start()
        {
            m = One<MissionLaddoo>();
            Check("the loudspeaker has the next mission", Missions.NextGiver() == "bhompu", Missions.NextGiver());
            await Ask(m.amma.spot, "TALK", "l_start");
            Check("next: the rickshaw", Missions.IsOn("M10", "auto"), Missions.Step?.id);
            await GetInto();
            Park(m.load.position + new Vector3(-1f, 0, 5f), 170f); await Frames(10);
            Check("one ring", m.load.gameObject.activeSelf && Missions.IsOn("M10", "load") && Goal.Find("laddoo_load")?.transform == m.load, Missions.Step?.id);
            await Drive(m.load.position, 0.4f, 1.2f); await Halt();
            await Until(() => m._busy, 2f, "loading");
            await Scene("l_load", () => m._busy);
            Check("fifty laddoos", m.box.gameObject.activeSelf && m._left == 50 && Missions.Meter == 1f && Missions.IsOn("M10", "run") && !auto.hold, m._left);
        }

        protected override async Awaitable Go()
        {
            await Start();
            float close = 99f, sunk = 0f; int shot = 0, at = 0, stuck = 0;
            for (int f = 0; Missions.IsOn("M10", "run") && f < 60 * 120; f++)
            {
                Vector3 to = m.rings[m._ring].position;
                float off = Mathf.Abs(Mathf.DeltaAngle(auto.transform.eulerAngles.y, M.Yaw(to - auto.transform.position)));
                stuck = Mathf.Abs(auto.speed) < 0.3f || stuck > 60 ? stuck + 1 : 0;                                         // against a tree: back a little, as a person would
                if (stuck > 130) stuck = 0;
                if (stuck > 60) Aim(0f, -1f);
                else if (off > 40f && auto.speed > 4f) Aim(Mathf.Sign(Mathf.DeltaAngle(auto.transform.eulerAngles.y, M.Yaw(to - auto.transform.position))) * 0.9f, -0.25f);      // brake into the bend
                else Steer(to, 0.8f);
                await Frames(1);
                close = Mathf.Min(close, M.FlatDistance(auto.transform.position, bull.transform.position));
                sunk = Mathf.Max(sunk, Mathf.Abs(bull.transform.position.y - GroundAt(bull.transform.position + Vector3.right * 0.9f)));
                if (m._ring != at) { at = m._ring; Note($"ring {at} after {f / 60f:0.0} s, {m._left} laddoos, Bholu {M.FlatDistance(auto.transform.position, bull.transform.position):0.0} m away"); }
                if (f % 150 == 60) await Snap($"l_run{shot++:00}");
                if (f is 200 or 700) { cam.yaw = auto.transform.eulerAngles.y + 150f; cam.finger = true; await Frames(25); await Snap("l_back" + f); cam.finger = false; }
            }
            Check("through all rings", Missions.IsOn("M10", "end"), $"ring {m._ring}, {m._left} left");
            await Drive(new Vector3(-0.2f, 0, 13f), 0.7f, 3f);
            await Park2(m.end.position);
            await Until(() => m._busy, 2f, "the end ring");
            int left = m._left;
            said.Clear();
            await Scene("l_end", () => m._busy);
            bool good = left >= 35;
            Check("the laddoos are there", Save.Done("M10") && Save.Money == (good ? 140 : 110) && left > 0, $"{left} laddoos, ₹{Save.Money}, Bholu came as near as {close:0.0} m");
            Check("Bholu is home", M.FlatDistance(bull.transform.position, new Vector3(3.25f, 0, 1.6f)) < 0.5f && !bull.Walking && bull.spot.usable && bull.nod == 0f, bull.transform.position);
            Check("the box is gone", !m.box.gameObject.activeSelf && !auto.hold && Missions.Meter < 0f, auto.hold);
        }
    }

    /// <summary>Mission 10 for a sleepy driver: nothing stays in the box.</summary>
    class LostLaddooTest : LaddooTest
    {
        protected override async Awaitable Go()
        {
            await Start();
            Vector2 c = hud.horn.Centre;
            for (int f = 0; f < 60 * 80 && !m._busy; f++)
            {
                await Frames(1);
                if (f % 240 == 200) await Snap($"x_{f / 240:00}");
                if (f == 1200) { int was = m._left; Down(2, c); await Frames(2); Up(2, c); await Frames(60); Check("a horn stops him", m._left == was, $"{was} to {m._left}"); }
            }
            Check("all eaten", m._left == 0, m._left);
            said.Clear();
            await Scene("x_lost", () => m._busy);
            Check("failed, and new again", !Save.Done("M10") && Missions.IsNew("M10") && Save.Money == 0 && !m.box.gameObject.activeSelf && !auto.hold, said.LastOrDefault());
            await Frames(20);
            await Tap(); await Until(() => !p.riding && !p.busy, 6f, "getting out");
            await Ask(m.amma.spot, "TALK", "x_again");
            Check("short the second time", said.Count == 1 && Missions.IsOn("M10", "auto"), said.Count);
        }
    }

    /// <summary>Mission 11: three clues, two wrong names, and the box out of the hay.</summary>
    class ChandaTest : FairTest
    {
        protected override int Done => 10;
        protected override async Awaitable Go()
        {
            MeetSheru();
            var m = One<MissionChanda>(); var fair = One<MissionMela>();
            Save.AddMoney(15);
            await Ask(m.amma.spot, "TALK", "c_start");
            Check("three clues", Missions.IsOn("M11", "clues") && m.ground.usable && m.dada.usable && !fair.fair.activeSelf, Missions.Note);
            await Ask(m.dada, "ASK", "c_dada");
            Check("two left", Missions.Note == " (2 clues left)" && !m.dada.usable, Missions.Note);
            await Ask(m.ground, "SEARCH", "c_ground");
            await Frames(3);
            Check("the marker goes to Sheru", M.FlatDistance(Goal.Find("clue").transform.position, sheru.transform.position) < 0.2f, Missions.Note);
            await Ask(sheru.spot, "TALK", "c_sheru");
            Check("now he knows enough", Missions.IsOn("M11", "accuse") && p.hero.limbs.bend < 0.5f && Mathf.Abs(p.hero.Seat) < 0.01f, Missions.Step?.id);
            await Ask(m.amma.spot, "TALK", "c_kaun", 0, 1, 2);
            Check("two wrong names cost what he has", m._wrong == 2 && Save.Money == 0 && Missions.IsOn("M11", "hay"), $"₹{Save.Money}, {m._wrong} wrong");
            await Ask(m.stack, "SEARCH", "c_hay");
            await Frames(8); await Snap("c_box");
            Check("he carries the box", p.carrying == m && m.box.gameObject.activeInHierarchy && p.hero.limbs.miss < 0.03f && p.hero.limbs.missL < 0.03f, Hands);
            await Stick(0.3f, 1f, 40); await Snap("c_box_run");
            await Ask(m.amma.spot, "TALK", "c_end");
            Check("solved", Save.Done("M11") && Save.Money == 130 && !p.carrying && !m.box.gameObject.activeSelf && p.hero.limbs.hold < 0.01f, $"₹{Save.Money}");
            Check("the fair stands", fair.fair.activeSelf && Missions.IsNew("M12") && !m.amma.spot.withLoad, Missions.NextGiver());
            Place(new(-5.5f, 0.1f, -13f), 20f); await Frames(30); await Snap("c_fair");
        }
    }

    /// <summary>Mission 12: to the tank, back in time, and onto the stage.</summary>
    class MelaTest : FairTest
    {
        protected override int Done => 11;
        protected MissionMela m;

        protected async Awaitable Fetch()
        {
            MeetSheru();
            m = One<MissionMela>();
            await Ask(m.amma.spot, "TALK", "f_start");
            await Frames(30);
            Check("Sheru is at the tank", M.FlatDistance(sheru.transform.position, m.hide.position) < 0.1f && Mathf.Abs(Height) < 0.05f && Missions.IsOn("M12", "auto"), $"{Height:0.00}");
            await GetInto();
            Check("next: find him", Missions.IsOn("M12", "find"), Missions.Step?.id);
            Park(m.hide.position + new Vector3(4f, 0, -5f), 160f); await Frames(10);
            await Tap(); await Until(() => !p.riding && !p.busy, 6f, "getting out");
            await Ask(sheru.spot, "TALK", "f_find", 0);
            Check("he comes along", Missions.IsOn("M12", "bring"), Words.Chosen);
            await GetInto();
            await Until(() => m._in && !m._busy, 15f, "Sheru to sit");
            Check("he sits, and time runs", sheru.Seated && Missions.Meter > 0.9f && !auto.hold, Missions.Meter);
            await Frames(60); await Snap("f_in");
        }

        protected override async Awaitable Go()
        {
            await Fetch();
            foreach (var v in new[] { new Vector3(-4f, 0, 31f), new Vector3(-0.3f, 0, 21.5f), new Vector3(-0.2f, 0, 13f) }) await Drive(v, 0.8f, 3f);
            await Park2(m.end.position);
            Note($"{m._left:0} of {MissionMela.Time_:0} seconds left");
            await Until(() => m._busy, 2f, "the end ring");
            said.Clear();
            bool good = m._left >= MissionMela.Time_ * 0.4f;
            await Until(() => Words.Running, 15f, "the first word");
            await Frames(5);
            Check("everybody is there", Mathf.Abs(sheru.transform.position.y - p.transform.position.y) < 0.1f && !p.riding && M.FlatDistance(bull.transform.position, m.bulls.position) < 0.1f && M.FlatDistance(Object.FindAnyObjectByType<Keeper>().transform.position, m.dadas.position) < 0.1f, $"Sheru {sheru.transform.position}, Sapuwa {p.transform.position}");
            await Scene("f_stage", () => Words.Running || Words.LastTalk != "m12_naacho", 0, 0);
            Check("they dance", sheru.Clip == "dance" && p.hero.Clip == "dance", p.hero.Clip);
            for (int i = 0; i < 4; i++) { await Snap("f_dance" + i); await Frames(11); }
            await Until(() => !m._busy, 15f, "the end");
            Check("the story is told", Save.Done("M12") && Save.Money == (good ? 350 : 300), $"₹{Save.Money}");
            await Frames(30); await Snap("f_after");
            Check("everybody is home", M.FlatDistance(sheru.transform.position, sheru.HomeAt) < 0.1f && sheru.spot.usable && !sheru.taken && !p.busy && p.hero.Clip == "idle" && M.FlatDistance(bull.transform.position, new Vector3(3.25f, 0, 1.6f)) < 0.5f && !cam.Framing, p.transform.position);
            Check("Dada is in his shop", Vector3.Distance(Object.FindAnyObjectByType<Keeper>().transform.localPosition, new Vector3(0.05f, 0.03f, -0.28f)) < 0.001f && shop.spot.usable, "");
            Vector3 from = p.transform.position;
            await Stick(0, 1, 60); Check("and the game goes on", M.FlatDistance(from, p.transform.position) > 1f, Missions.NextGiver() ?? "nobody has a mission");
            Missions.Repeat("M12");
            Check("it can be played again", Missions.IsNew("M12") && Missions.NextGiver() == "bhompu" && m.amma.spot.instead != null, Missions.NextGiver());
        }
    }

    /// <summary>Mission 12 much too late.</summary>
    class LateMelaTest : MelaTest
    {
        protected override async Awaitable Go()
        {
            await Fetch();
            bool warned = false;
            for (int f = 0; f < 60 * 60 && !m._busy; f++) { await Frames(1); warned |= Words.LastTalk == "m12_hurry"; }
            Check("Amma warns him", warned, warned);
            said.Clear();
            await Scene("f_late", () => m._busy);
            Check("failed", !Save.Done("M12") && Missions.IsNew("M12") && !sheru.Seated && M.FlatDistance(sheru.transform.position, sheru.HomeAt) < 0.1f && !auto.hold, said.LastOrDefault());
        }
    }
}
