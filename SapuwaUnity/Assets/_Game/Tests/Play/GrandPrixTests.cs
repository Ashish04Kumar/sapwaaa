using System.Linq;
using UnityEngine;

namespace Sapuwa.PlayTests
{
    /// <summary>Mission 13: three laps against the bull cart, driven well.</summary>
    class GrandPrixTest : FairTest
    {
        protected override int Done => 12;
        protected MissionGrandPrix m;
        protected float gas = 1f;
        protected int had;

        /// drives along the track as a person would: looks ahead, brakes before a bend, and backs off from what it hits
        protected async Awaitable Race(RaceTrack t, System.Func<bool> on, string shot, float seconds)
        {
            int stuck = 0, n = 0;
            for (int f = 0; on() && f < 60 * seconds; f++)
            {
                float s = t.Metres, v = Mathf.Abs(auto.speed);
                Vector3 to = t.At(s + 3.2f + v * 0.45f);
                float off = Mathf.DeltaAngle(auto.transform.eulerAngles.y, M.Yaw(to - auto.transform.position));
                stuck = v < 0.3f || stuck > 60 ? stuck + 1 : 0;
                if (stuck > 130) stuck = 0;
                if (stuck > 60) Aim(0f, -1f);
                else Aim(Mathf.Clamp(off / 22f, -0.95f, 0.95f), v > t.Bend(s + 1f, 7.5f) * 1.05f ? -0.2f : gas);
                await Frames(1);
                if (f % 240 == 90) await Snap($"{shot}{n++:00}");
            }
            LetGo();
        }

        protected async Awaitable ToTheLine()
        {
            m = One<MissionGrandPrix>();
            had = Save.Money;
            Check("Sheru has the next mission", Missions.NextGiver() == "sheru", Missions.NextGiver());
            Check("no cup yet", !One<RaceCup>().spot.usable && !One<RaceCup>().flags.activeSelf, "");
            await Near(m.sheru.spot, 0.9f);
            said.Clear();
            await Tap(); await Until(() => p.busy, 2f, "the talk");
            await Scene("gp_start", () => !m._racing);
            Check("he sits in the rickshaw on the line", p.riding && m._racing && Missions.IsOn("M13", "race") && !auto.hold, Missions.Step?.id);
            Check("Sheru stands on the cart", m.sheru.transform.parent == m.cart.deck && m.cart.Out && !One<MissionMela>().fair.activeSelf, m.sheru.transform.parent?.name);
            Check("nobody can get out now", !p.interactor.held, p.interactor.held?.verb);
        }

        protected float sunk, inside;
        protected bool Goes() { Transform b = m.bull.transform; sunk = Mathf.Max(sunk, Mathf.Abs(b.position.y - GroundAt(b.position + Vector3.right * 1.1f))); return m._racing; }

        protected async Awaitable After(bool won)
        {
            said.Clear();
            await Scene("gp_end", () => Missions.Running != null);
            await Frames(60);
            Check("Bholu and Sheru are home", M.FlatDistance(m.bull.transform.position, new Vector3(3.25f, 0, 1.6f)) < 0.5f && M.FlatDistance(m.sheru.transform.position, m.sheru.HomeAt) < 0.1f && m.bull.spot.usable && m.sheru.spot.usable, m.bull.transform.position);
            Check("the cart is gone and the fair stands again", !m.cart.Out && One<MissionMela>().fair.activeSelf && !auto.hold && p.interactor.held, "");
            Check("the rickshaw touches nothing", !auto.Touches(auto.transform.position, auto.transform.eulerAngles.y), auto.transform.position);
            Check(won ? "won" : "lost", Save.Done("M13") == won && Save.Money - had == (won ? 150 : 0), $"₹{Save.Money}");
            await Snap("gp_after");
        }

        protected override async Awaitable Go()
        {
            await ToTheLine();
            float began = Time.time;
            await Race(m.track, Goes, "gp_", 200f);
            Check("three laps", m.track.Lap == 3, $"lap {m.track.Lap}, {Time.time - began:0.0} s, Sheru {m.track.Length * 3 - m.cart._s:0} m before the line");
            Check("Bholu runs on the ground", sunk < 0.12f, sunk);
            await After(true);
            Check("the cup is open", One<RaceCup>().spot.usable && One<RaceCup>().flags.activeSelf, "");
        }
    }

    /// <summary>Mission 13 for somebody who forgot to drive: Bholu has to find his way alone, through the whole village.</summary>
    class LostGrandPrixTest : GrandPrixTest
    {
        protected override async Awaitable Go()
        {
            await ToTheLine();
            int n = 0; float near = 99f, began = Time.time;
            for (int f = 0; Goes() && f < 60 * 160; f++)
            {
                await Frames(1);
                foreach (var w in m.cart.solid)
                {
                    var c = w.GetComponent<BoxCollider>();
                    if (Physics.OverlapBox(c.transform.position, c.size * 0.48f, c.transform.rotation, Layers.VehicleMask, QueryTriggerInteraction.Ignore).Any(x => !x.GetComponent<Mover>())) near = Mathf.Min(near, m.cart._s);
                }
                if (f % 300 == 200) await Snap($"gpl_{n++:00}");
            }
            Check("Sheru wins", m.cart._s >= m.track.Length * 3, $"{Time.time - began:0.0} s");
            Check("cart and bull went through nothing", near > 98f, near > 98f ? "free" : $"first at {near:0} m");
            await After(false);
            Check("he may try again", Missions.IsNew("M13") && m.sheru.spot.instead != null, Missions.NextGiver());
        }
    }

    /// <summary>The race cup: all three ways once, and the time that is kept.</summary>
    class CupTest : GrandPrixTest
    {
        protected override int Done => 13;
        protected override async Awaitable Go()
        {
            var cup = One<RaceCup>();
            Check("open", cup.spot.usable && cup.flags.activeSelf, "");
            await Snap("cup_0");
            int money = Save.Money;
            for (int i = 0; i < 3; i++)
            {
                var c = RaceCup.All[i];
                if (p.riding) { await Tap(); await Until(() => !p.riding, 8f, "getting out"); await Frames(20); }
                await Near(cup.spot, 0.7f);
                Check("button says RACE", hud.action.Text == "RACE", hud.action.Text);
                said.Clear();
                await Tap(); await Until(() => p.busy, 2f, "the question");
                await Scene("cup_ask" + i, () => !cup._racing, i);
                Check("the right way", Missions.IsRunning(c.id) && p.riding && Missions.Clock >= 0f, Missions.Running?.id);
                await Race(c.big ? cup.big : cup.small, () => cup._racing, $"cup{i}_", 120f);
                float time = cup._time;
                await Until(() => Missions.Running == null, 8f, "the end");
                int medal = Save.Tally(c.id);
                Check("time and medal are kept", Save.Tally(c.id + "_best") == (int)(time * 10f) && medal == c.Medal((int)(time * 10f)) && Save.Money >= money + medal * 40, $"{time:0.0} s, {Contest.Medals[medal]}, ₹{Save.Money}, {hud.objective.BannerText}");
                money = Save.Money;
                await Frames(40); await Snap($"cup{i}_end");
                await Frames(120);
                Check("the rickshaw touches nothing", !auto.Touches(auto.transform.position, auto.transform.eulerAngles.y) && !auto.hold, auto.transform.position);
            }
            Check("a game is no mission", Missions.NextGiver() == "dada_murgi" && !Save.Done("cup_small"), Missions.NextGiver());
        }
    }
}
