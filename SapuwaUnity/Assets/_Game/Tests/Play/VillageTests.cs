using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Sapuwa.PlayTests
{
    /// <summary>Mission 5 the long way: bed, pump, Dada, Bholu, hay, and the glasses back on Sheru's nose.</summary>
    class GlassesTest : SheruTest
    {
        protected MissionGlasses it;
        protected override void Before() { foreach (string m in new[] { "M01", "M02", "M03", "M04" }) Save.Finish(m); Save.AddCount("sheru"); }
        protected Transform Wearer => it.glasses.parent;

        protected override async Awaitable Go()
        {
            MeetSheru();
            it = Object.FindAnyObjectByType<MissionGlasses>();
            await Snap("g_0");
            Check("Sheru has the next mission, Bholu has the glasses", Missions.NextGiver() == "sheru" && sheru.Bare && Wearer == it.onBull && it.glasses.gameObject.activeInHierarchy, Missions.NextGiver());
            Check("places are where they belong", M.FlatDistance(it.cot.transform.position, cot.transform.position) < 2f && M.FlatDistance(it.pump.transform.position, pump.transform.position) < 2f && M.FlatDistance(it.dada.transform.position, it.keeper.transform.position) < 2.5f, "");
            await Talk(sheru.spot, 0.8f, "g_start");
            Check("he tells his sorrow", said.Count == 6 && Missions.IsOn("M05", "cot"), said.Count + " lines, " + Missions.Step?.id);
            await Near(sheru.spot, 0.8f); await Talk(sheru.spot, 0.8f, "g_wait");
            Check("asked again he only wails", said.Count == 1 && Missions.IsOn("M05", "cot"), said.FirstOrDefault());
            foreach (var (spot, verb, next) in new[] { (it.cot, "SEARCH", "pump"), (it.pump, "SEARCH", "dada"), (it.dada, "ASK", "bholu") })
            {
                string id = Missions.Step.id;
                Check("the marker shows " + id, Goal.Find(Missions.Step.target)?.transform == spot.transform, Missions.Step.text);
                await Near(spot, 0.7f);
                Check("button says " + verb, hud.action.Text == verb && p.interactor.Current == spot, $"{hud.action.Text} {p.interactor.Current}");
                await Talk(spot, 0.7f, "g_" + id);
                Check(id + " done", Missions.IsOn("M05", next) && said.Count > 0 && Mathf.Abs(p.hero.Seat) < 0.01f && p.hero.limbs.bend < 0.5f, Missions.Step?.id);
            }
            await ToTheEnd(false);
        }

        protected async Awaitable ToTheEnd(bool early)
        {
            int had = Save.Money;
            await Talk(bull.spot, 1f, "g_bull");
            Check("Bholu wants hay", Missions.IsOn("M05", "hay") && said.Count == 5, said.FirstOrDefault());
            await Near(it.stack, 0.6f);
            Check("button says TAKE", hud.action.Text == "TAKE" && p.interactor.Current == it.stack, $"{hud.action.Text} {p.interactor.Current}");
            await Tap(); await Until(() => p.busy, 2f); await Until(() => !p.busy, 9f, "taking hay"); await Frames(8);
            var l = p.hero.limbs;
            Check("he carries hay with both hands", p.carrying == it && it.bundle.gameObject.activeInHierarchy && l.miss < 0.03f && l.missL < 0.03f, Hands);
            await Snap("g_hay");
            await Until(() => !Game.I.dialogue.Running, 6f);
            await Near(bull.spot, 1f);
            Check("button says GIVE", hud.action.Text == "GIVE" && p.interactor.Current == bull.spot, hud.action.Text);
            said.Clear();
            await Tap(); await Until(() => p.busy, 2f);
            float worst = 0f;
            for (int f = 0; p.busy && f < 60 * 30; f++)
            {
                await Frames(1);
                if (f % 40 == 0) await Snap($"g_feed_{f / 40:00}");
                if (l.hand > 0.99f) worst = Mathf.Max(worst, l.miss);
            }
            Check("Bholu has eaten, Sapuwa wears the glasses", Missions.IsOn("M05", "back") && Wearer == it.onHero && !p.carrying && !it.bundle.gameObject.activeSelf && bull.drink == 0f && l.hold < 0.01f && l.hand < 0.01f, $"{Missions.Step?.id}, on {Wearer?.name}, hand at most {worst * 100:0} cm away");
            await Frames(20); await Snap("g_worn");
            await Stick(0.3f, 1f, 40); await Snap("g_worn_run");
            await Talk(sheru.spot, 0.8f, "g_back");
            Check("Sheru has his glasses again", !sheru.Bare && !it.glasses.gameObject.activeSelf && Save.Done("M05"), said.LastOrDefault());
            Check("money", Save.Money - had == (early ? 80 : 60), "₹" + (Save.Money - had));
            Check("everything is as before", !it.cot.usable && !it.pump.usable && !it.dada.usable && !it.stack.usable && cot.spot.usable && pump.spot.usable && !bull.spot.withLoad && bull.spot.verb == "TALK", bull.spot.verb);
            Check("the ride is next", Missions.NextGiver() == "sheru" && Missions.IsNew("M06"), Missions.NextGiver());
            await Frames(30); await Snap("g_end");
        }

        /// uses it and takes a picture of every line
        protected async Awaitable Talk(Interactable spot, float back, string shot)
        {
            await Near(spot, back);
            said.Clear();
            await Tap();
            await Until(() => p.busy, 2f, "busy at " + shot);
            int n = 0;
            for (int f = 0; p.busy && f < 60 * 45; f++)
            {
                await Frames(1);
                if (said.Count <= n) continue;
                n = said.Count;
                if (shots != null) { await Frames(60); await Snap($"{shot}_{n}"); }
            }
            Check("the end of " + shot, !p.busy, said.Count + " lines");
        }
    }

    /// <summary>Mission 5 for sharp eyes: straight after the race, and at once to Bholu.</summary>
    class EarlyGlassesTest : GlassesTest
    {
        protected override void Before() { foreach (string m in new[] { "M01", "M02", "M03" }) Save.Finish(m); Save.AddCount("sheru"); }

        protected override async Awaitable Go()
        {
            MeetSheru();
            it = Object.FindAnyObjectByType<MissionGlasses>();
            Check("the glasses are where they belong", !sheru.Bare && !it.glasses.gameObject.activeSelf && !it._gone, sheru.Bare);
            Place(sheru.transform.position + sheru.transform.forward * 3f, sheru.transform.eulerAngles.y + 180f);
            await Frames(20);
            Save.Finish("M04"); Missions.SetNote("");
            await Frames(30);
            Check("nobody sees them vanish", !sheru.Bare, sheru.Bare);
            await Talk(sheru.spot, 0.8f, "e_start");
            Check("some time went by", sheru.Bare && Missions.IsOn("M05", "cot"), Missions.Step?.id);
            await ToTheEnd(true);
        }
    }

    /// <summary>Mission 6 with a driver from hell.</summary>
    class RideTest : GlassesTest
    {
        protected MissionRide ride;
        protected override void Before() { base.Before(); Save.Finish("M05"); }

        protected override async Awaitable Go()
        {
            MeetSheru();
            ride = Object.FindAnyObjectByType<MissionRide>();
            Check("no ring lies about", ride.rings.All(r => !r.gameObject.activeSelf), Missions.NextGiver());
            await Talk(sheru.spot, 0.8f, "v_start");
            Check("he wants a car", said.Count == 4 && Missions.IsOn("M06", "fetch"), said.Count);
            await Pick("v");
            // against the house, again and again
            for (int i = 0; i < 9 && Missions.IsRunning("M06") && !ride._moving; i++)
            {
                float before = ride._hair;
                Park(new(3.2f, 0, 5.4f), -90); await Frames(15);
                Aim(0, 1); await Frames(125); LetGo(); await Frames(10);
                if (i > 0) continue;
                Check("a knock costs hair", ride._hair < before - 0.08f && Missions.Meter == ride._hair, $"{before:0.00} to {ride._hair:0.00}");
                await Snap("v_knock");
            }
            int n = 0;
            for (int f = 0; Missions.IsRunning("M06") && f < 60 * 30; f++) { await Frames(1); if (said.Count > n && Game.I.dialogue.LastTalk == "m06_fail") { n = said.Count; await Frames(60); await Snap("v_fail_" + n); } }
            Check("no hair left: failed", !Save.Done("M06") && Missions.IsNew("M06") && Save.Money == 0 && said.Any(x => x.Contains("Rok! Rok gaadi")), said.LastOrDefault());
            await Frames(20);
            Check("Sheru is home, on the ground", M.FlatDistance(sheru.transform.position, sheru.HomeAt) < 0.1f && Mathf.Abs(Height) < 0.03f && !sheru.Seated && sheru.Clip == "fold_arms" && sheru.spot.usable && sheru.solid.enabled, $"{sheru.Clip} {Height:0.000}");
            Check("the driver can go on", auto.driver == p && !auto.hold && p.interactor.held, p.interactor.held);
            await Snap("v_failed");
            await Out();
            await Talk(sheru.spot, 0.8f, "v_again");
            Check("the second time it is short", said.Count == 2 && Missions.IsOn("M06", "fetch"), said.Count);
        }

        protected async Awaitable Out()
        {
            await Tap();
            await Until(() => !p.riding && !p.busy, 6f, "getting out"); await Frames(10);
        }

        protected async Awaitable Pick(string shot)
        {
            await Near(auto.spots[0], 0.6f);
            await Tap(); await Until(() => p.riding && p.interactor.held, 8f, "getting in"); await Frames(5);
            Check("next: Sheru", Missions.IsOn("M06", "pick"), Missions.Step?.id);
            Vector3 beside = shot == "v" ? new(0.5f, 0, -1f) : new(-1.6f, 0, 2.6f);              // beside him; in front of him
            Park(beside, shot == "v" ? 0f : 185f);
            await Until(() => sheru.Seated, 25f, "Sheru to sit"); await Frames(45);
            await Until(() => !ride._moving, 5f);
            Vector3 at = auto.shell.InverseTransformPoint(sheru.transform.position);
            Check("Sheru sits in the back", ride._in && Vector3.Distance(at, Sheru.BackSeat) < 0.01f && sheru.transform.parent == auto.shell && !sheru.solid.enabled && Missions.IsOn("M06", "shop"), at);
            Check("the bar is full", hud.objective.TaskText.StartsWith(Missions.Step.text) && Missions.Meter == 1f && !auto.hold, Missions.Meter);
            await Frames(40); await Snap(shot + "_in");
            await Until(() => !Game.I.dialogue.Running, 8f);
        }
    }

    /// <summary>Mission 6 as he likes it: gently from ring to ring, once fast enough for the wind.</summary>
    class GoodRideTest : RideTest
    {
        protected override async Awaitable Go()
        {
            MeetSheru();
            ride = Object.FindAnyObjectByType<MissionRide>();
            Park(new(1.9f, 0, 14f), 180); await Frames(10);
            await Talk(sheru.spot, 0.8f, "v_again");
            await Pick("w");
            foreach (var (from, ring, next) in new[] { (new Vector3(0.8f, 0, 1.5f), 0, "tank"), (new Vector3(-3f, 0, 38f), 1, "fan"), (new Vector3(1.2f, 0, -11.5f), 2, "fan") })
            {
                Vector3 to = ride.rings[ring].position;
                Check("ring and marker " + ring, ride.rings[ring].gameObject.activeSelf && ride.rings.Count(r => r.gameObject.activeSelf) == 1 && Goal.Find(Missions.Step.target)?.transform == ride.rings[ring], Missions.Step.text);
                Park(from, M.Yaw(to - from)); await Frames(10);
                said.Clear();
                for (int f = 0; f < 60 * 20 && M.FlatDistance(auto.transform.position, to) > 1.2f; f++)
                {
                    float off = Mathf.DeltaAngle(auto.transform.eulerAngles.y, M.Yaw(to - auto.transform.position));
                    Aim(Mathf.Clamp(off / 25f, -0.7f, 0.7f), M.FlatDistance(auto.transform.position, to) < 4f ? 0.12f : 0.45f);
                    await Frames(1);
                    if (f == 60) await Snap("w_drive_" + ring);
                }
                Aim(0, -1); for (int f = 0; f < 120 && auto.speed > 0.1f; f++) await Frames(1); LetGo();
                await Frames(20);
                if (ring == 2)
                {
                    Check("standing there is not enough", Missions.IsOn("M06", "fan") && !ride._moving, Missions.Step.id);
                    Vector2 c = hud.horn.Centre; Down(2, c); await Frames(2); Up(2, c); await Frames(2);
                }
                Check("scene at ring " + ring, ride._moving && auto.hold && !p.interactor.held, ride._moving);
                await Frames(60); await Snap($"w_talk{ring}_0");
                int k = said.Count;
                for (int f = 0; ride._moving && f < 60 * 40; f++) { await Frames(1); if (said.Count > k) { k = said.Count; await Frames(65); await Snap($"w_talk{ring}_{k}"); } }
                if (ring < 2) Check("on to " + next, Missions.IsOn("M06", next) && !auto.hold && p.interactor.held, Missions.Step?.id);
            }
            Check("good hair, more money", Save.Done("M06") && Save.Money == 120 && ride._hair > 0.7f, $"₹{Save.Money}, hair {ride._hair:0.00}");
            Check("he stands beside the rickshaw", !sheru.Seated && Mathf.Abs(Height) < 0.05f && Missions.Meter < 0f, $"{Height:0.000}");
            await Until(() => !sheru.Walking && M.FlatDistance(sheru.transform.position, sheru.HomeAt) < 0.1f, 25f, "Sheru at home");
            await Out();
            Check("the pots are next", Missions.IsNew("M07") && Missions.NextGiver() == "sheru", Missions.NextGiver());
        }
    }

    /// <summary>Mission 7 with closed eyes.</summary>
    class PotsTest : GlassesTest
    {
        protected MissionPots pots7;
        protected override void Before() { base.Before(); Save.Finish("M05"); Save.Finish("M06"); }

        protected override async Awaitable Go()
        {
            MeetSheru();
            pots7 = Object.FindAnyObjectByType<MissionPots>();
            await Frames(10); await Snap("p_0");
            await Talk(sheru.spot, 0.8f, "p_start");
            Check("six pots on the wall", Missions.IsOn("M07", "come") && pots7._pots.Count(c => c && c.Whole) == 6, said.Count);
            float off = pots7._pots.Max(c => Mathf.Abs(c.transform.position.y - GroundAt(c.transform.position + Vector3.back * 0.0f, 1f)));
            Check("they stand on it", off < 0.05f, $"{off * 1000:0} mm");
            await Contest(false, "p");
            Check("lost", !Save.Done("M07") && Save.Money == 0 && Missions.IsNew("M07") && said.Any(x => x.Contains("sher ka mukut")), $"{pots7._mine} : {pots7._his}");
            Place(new(0.4f, 0.1f, -9f), 90f);
            await Until(() => !sheru.Walking && M.FlatDistance(sheru.transform.position, sheru.HomeAt) < 0.1f, 30f, "Sheru at home");
            await Talk(sheru.spot, 0.8f, "p_again");
            Check("new pots", pots7._pots.Count(c => c && c.Whole) == 6 && said.Count == 2, said.Count);
        }

        protected async Awaitable Contest(bool well, string shot)
        {
            await Near(pots7.begin, 0.8f);
            Check("button says START", hud.action.Text == "START" && p.interactor.Current == pots7.begin, hud.action.Text);
            said.Clear();
            await Tap();
            await Until(() => cam.Taken, 25f, "the view");
            await Frames(30); await Snap(shot + "_ready");
            int round = 0, mine = 0;
            for (int f = 0; cam.Taken && f < 60 * 200; f++)
            {
                await Frames(1);
                if (!pots7._aiming) continue;
                if (round == pots7._round) continue;                  // the finger is still on its way
                await Frames(20);
                if (round == 0) Check("only THROW on the screen", hud.action.Text == "THROW" && hud.action.Shown() && !hud.stick.Shown && hud.objective.TaskText.Contains(": "), hud.objective.TaskText);
                await Until(() => pots7._aiming && (pots7.PotAt(pots7._x) != null) == well && pots7.PotAt(pots7._x + 0.05f) != null == well && pots7.PotAt(pots7._x - 0.05f) != null == well, 20f, "the right moment");
                round = pots7._round;
                if (round is 1 or 2) await Snap($"{shot}_aim{round}");
                if (round % 2 == 1) { Down(5, new(700, 500)); await Frames(1); Up(5, new(700, 500)); }           // anywhere on the screen
                else { Vector2 c = hud.action.Centre; Down(2, c); await Frames(1); Up(2, c); }
                await Until(() => !pots7._aiming, 1f, "the throw");
                if (round == 1) for (int k = 0; k < 6; k++) { await Frames(7); await Snap($"{shot}_throw{k}"); }
                int was = mine;
                await Until(() => pots7._round != round || pots7._aiming || Game.I.dialogue.Running || !cam.Taken, 5f);
                mine = pots7._mine;
                if (round == 1) { await Until(() => sheru.Clip == "throw", 8f, "Sheru's throw"); for (int k = 0; k < 6; k++) { await Frames(7); await Snap($"{shot}_his{k}"); } }
            }
            Note($"{shot}: {pots7._mine} : {pots7._his} after {pots7._round} rounds; {string.Join(" | ", said)}");
            Check(shot + ": the count is right", well ? pots7._mine >= 5 && pots7._mine > pots7._his : pots7._mine == 0 && pots7._his > 0, $"{pots7._mine} : {pots7._his}");
            int n = said.Count;
            for (int f = 0; p.busy && f < 60 * 40; f++) { await Frames(1); if (said.Count > n) { n = said.Count; await Frames(60); await Snap($"{shot}_end{n}"); } }
            Check(shot + ": the scene ends", !p.busy && !Missions.IsRunning("M07"), said.LastOrDefault());
        }
    }

    /// <summary>Mission 7 with a good eye.</summary>
    class WonPotsTest : PotsTest
    {
        protected override async Awaitable Go()
        {
            MeetSheru();
            pots7 = Object.FindAnyObjectByType<MissionPots>();
            await Frames(5);
            Missions.Start("M07");
            sheru.taken = true;
            sheru.WalkTo(pots7.his.position, pots7.his.eulerAngles.y, 2.6f).Forget();
            await Contest(true, "q");
            Check("won", Save.Done("M07") && Save.Money == 100 && said.Any(x => x.Contains("bhaag")), $"{pots7._mine} : {pots7._his}, ₹{Save.Money}");
            Check("nothing is left over", !pots7.ring.gameObject.activeSelf && !pots7.stone.gameObject.activeSelf && !cam.Taken && !p.busy && p.hero.Clip == "idle", p.hero.Clip);
            await Frames(60 * 2); await Snap("q_runs");
            await Until(() => !sheru.Walking && M.FlatDistance(sheru.transform.position, sheru.HomeAt) < 0.1f, 30f, "Sheru at home");
            Check("Sheru is himself again", sheru.Clip == "fold_arms" && sheru.spot.usable && sheru.solid.enabled && sheru.spot.instead == null, sheru.Clip);
        }
    }

    /// <summary>Mission 8: three times SHOO, water, and Sheru comes down from his cart.</summary>
    class BazaarTest : GlassesTest
    {
        protected MissionBazaar b;
        protected Vector3 home;
        protected override void Before() { base.Before(); foreach (string m in new[] { "M05", "M06", "M07" }) Save.Finish(m); }

        protected async Awaitable Begin(string shot, int lines)
        {
            MeetSheru();
            b = Object.FindAnyObjectByType<MissionBazaar>();
            Check("Dada has the next mission", Missions.NextGiver() == "haat_dada" && Goal.Find("haat_dada")?.transform == b.dada.transform, Missions.NextGiver());
            Vector3 dada = Object.FindAnyObjectByType<Keeper>().transform.position;
            Check("places are where they belong", M.FlatDistance(b.dada.transform.position, dada) < 2.5f && M.FlatDistance(b.cart.transform.position, b.stand.position) < 3f && M.FlatDistance(b.down.position, b.stand.position) < 3f,
                $"Dada {M.FlatDistance(b.dada.transform.position, dada):0.0} m, cart {M.FlatDistance(b.cart.transform.position, b.stand.position):0.0} m");
            await Near(b.dada, 0.7f);
            Check("button says TALK, not BUY", hud.action.Text == "TALK" && p.interactor.Current == b.dada, $"{hud.action.Text} {p.interactor.Current}");
            await Talk(b.dada, 0.7f, shot);
            Check("Bholu is in the market, Sheru on the cart", said.Count == lines && Missions.IsOn("M08", "go") && M.FlatDistance(bull.transform.position, b.eats[0].position) < 0.05f && sheru.transform.position.y > 0.8f, $"{said.Count} lines, Sheru {sheru.transform.position.y:0.00} m high");
            await Frames(60);
            Check("he waits for us", b._stock == 1f && Missions.Meter < 0f, b._stock);
            Place(b.outside.position + Vector3.left * 3f, 90f); await Frames(20); await Snap(shot + "_gate");
            said.Clear();
            await Stick(0f, 1f, 90);
            await Until(() => p.busy, 5f, "the scene at the gate");
            Check("through the gate on foot", p.transform.position.x > b.outside.position.x, p.transform.position);
            int n = 0; await Frames(60); await Snap(shot + "_eats");
            for (int f = 0; p.busy && f < 60 * 30; f++) { await Frames(1); if (said.Count > n) { n = said.Count; await Frames(60); await Snap($"{shot}_see{n}"); } }
            Check("the hunt begins", Missions.IsOn("M08", "shoo") && said.Count == 3 && Missions.Meter > 0.98f, Missions.Meter);
        }

        protected override async Awaitable Go()
        {
            home = bull.transform.position;
            await Begin("b_start", 6);
            for (int n = 0; n < 3; n++)
            {
                Place(bull.transform.TransformPoint(n == 1 ? new(-1.5f, 0, -0.9f) : new(0.5f, 0, -1.9f)), 0f);
                p.Yaw = M.Yaw(bull.transform.position - p.transform.position); cam.Snap();
                await Frames(75); await Snap($"b_eats{n}");
                Check("button says SHOO", hud.action.Text == "SHOO" && p.interactor.Current == b.shoo, $"{hud.action.Text} {p.interactor.Current}");
                float left = b._stock;
                await Tap(); await Frames(24); await Snap($"b_shoo{n}");
                float close = 9f, t = 0f, inside = 0f; bool moved = false;
                for (int f = 0; b._stall != n + 1 && f < 60 * 14; f++)
                {
                    await Frames(1); t += 1f / 60f;
                    moved |= bull.Walking;
                    close = Mathf.Min(close, M.FlatDistance(bull.transform.position, p.transform.position));
                    foreach (var c in Physics.OverlapCapsule(bull.transform.position + Vector3.up * 0.7f, bull.transform.position + Vector3.up * 1f, 0.3f, Layers.SolidMask)) if (!c.transform.IsChildOf(bull.transform)) inside++;
                    if (f % 45 == 20) await Snap($"b_run{n}_{f / 45}");
                }
                Check($"he trots to stall {n + 1}", moved && t < 9f && inside == 0f && M.FlatDistance(bull.transform.position, b.eats[n + 1].position) < 0.1f && Mathf.Abs(Mathf.DeltaAngle(bull.Yaw, b.eats[n + 1].eulerAngles.y)) < 1f, $"{t:0.0} s, {close:0.00} m from Sapuwa, {inside} pictures inside something");
                Check("he ate a little, and nothing on the way", b._stock > left - 0.05f && b._stock < 1f, $"{left:0.00} to {b._stock:0.00}");
            }
            Check("the first heaps are smaller now", b.goods.Take(3).Select((g, i) => (int)g.mesh.GetIndexCount(0) < b._all[i] * 0.97f).All(x => x), string.Join(" ", b.goods.Select((g, i) => $"{100f * g.mesh.GetIndexCount(0) / b._all[i]:0} %")));
            said.Clear();
            await Until(() => p.busy, 5f, "the chillies"); await Frames(70); await Snap("b_chilli");
            int k = 0;
            for (int f = 0; p.busy && f < 60 * 30; f++) { await Frames(1); if (said.Count > k) { k = said.Count; await Frames(50); await Snap($"b_hot{k}"); } }
            Check("too hot", said.Count == 4 && Missions.IsOn("M08", "water"), said.LastOrDefault());
            float gone = 0f;
            for (int f = 0; f < 60 * 20 && (bull.Walking || M.FlatDistance(bull.transform.position, b.toPump[^1].position) > 0.1f); f++) { await Frames(1); gone += 1f / 60f; if (f == 60) await Snap("b_away"); }
            await Frames(60);
            Check("he runs to the pump", M.FlatDistance(bull.transform.TransformPoint(Bull.NoseDown), pump.HomeAt) < 0.12f, $"{gone:0.0} s more, nose {M.FlatDistance(bull.transform.TransformPoint(Bull.NoseDown), pump.HomeAt) * 100:0} cm from the bucket");
            await Near(pump.spot, 0.7f); await Snap("b_pump");
            Check("the pump can be used", p.interactor.Current == pump.spot, $"{hud.action.Text} {p.interactor.Current}");
            said.Clear();
            await Tap(); await Until(() => p.busy, 2f);
            float most = 0f, drank = 0f;
            for (int f = 0; p.busy && f < 60 * 40; f++) { await Frames(1); most = Mathf.Max(most, pump.bucket.Fill); drank = Mathf.Max(drank, bull.drink); if (f % 100 == 99) await Snap($"b_water{f / 100}"); }
            Check("he drank", Missions.IsOn("M08", "back") && most > 0.6f && drank > 0.95f && pump.bucket.Fill < 0.1f && said.Count == 3, $"{most:0.00}, {said.Count} lines");
            int had = Save.Money;
            await Talk(b.cart, 0.7f, "b_end");
            Check("done, with the bonus", Save.Done("M08") && Save.Money - had == 150 && said.Count == 4, $"₹{Save.Money - had}, {b._stock:0.00} left");
            Check("Sheru is on the ground", Mathf.Abs(Height) < 0.05f, $"{Height:0.000}");
            await Frames(30); await Snap("b_down");
            await Home();
            Check("the bazaar is over, Dada has the next mission", Missions.NextGiver() == "dada_diary" && pump.spot.instead == null && !b.shoo.usable && !b.cart.usable && !b.dada.usable, Missions.NextGiver());
        }

        protected async Awaitable Home()
        {
            Place(new(0.4f, 0.1f, -14f), 180f);
            await Until(() => !sheru.Walking && M.FlatDistance(sheru.transform.position, sheru.HomeAt) < 0.1f && !bull.Walking && M.FlatDistance(bull.transform.position, home) < 0.1f, 40f, "both at home");
            await Frames(50);
            Check("both are at home", sheru.Clip == "fold_arms" && sheru.spot.usable && sheru.solid.enabled && bull.spot.usable && bull.nod < 0.01f && Mathf.Abs(Height) < 0.05f, $"{sheru.Clip}, nod {bull.nod:0.00}");
            Check("the baskets are full again", b.goods.Select((g, i) => (int)g.mesh.GetIndexCount(0) == b._all[i]).All(x => x), string.Join(" ", b.goods.Select(g => g.mesh.GetIndexCount(0) / 3)));
            Place(new(1.5f, 0.1f, 5f), 160f); await Frames(30);
            await Talk(bull.spot, 1f, "b_bull");
            Check("Bholu talks as always", said.Count > 0, said.FirstOrDefault());
        }
    }

    /// <summary>Mission 8 for lazy people: he eats everything.</summary>
    class LostBazaarTest : BazaarTest
    {
        protected override async Awaitable Go()
        {
            home = bull.transform.position;
            await Begin("l_start", 6);
            Place(new(13f, 0.1f, -6f), -40f);
            said.Clear();
            await Until(() => p.busy, 45f, "the end of the vegetables"); await Snap("l_empty");
            await Until(() => !p.busy, 30f);
            Check("everything is eaten", !Save.Done("M08") && Missions.IsNew("M08") && Save.Money == 0 && said.Count == 2, said.LastOrDefault());
            await Home();
            await Near(b.dada, 0.7f);
            await Talk(b.dada, 0.7f, "l_again");
            Check("Dada asks again", said.Count == 1 && Missions.IsOn("M08", "go") && b._stock == 1f && sheru.transform.position.y > 0.8f, said.FirstOrDefault());
            // the rickshaw stays outside
            Park(b.outside.position + Vector3.left * 6f, 90f); await Frames(10);
            await Near(auto.spots[0], 0.6f); await Tap(); await Until(() => p.riding && p.interactor.held, 8f, "getting in");
            Aim(0, 1); await Frames(200); LetGo();
            Check("the gate stops the rickshaw", auto.transform.position.x < b.inside.position.x - 0.5f, auto.transform.position);
        }
    }
}
