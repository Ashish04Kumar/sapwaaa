using System.Linq;
using UnityEngine;

namespace Sapuwa.PlayTests
{
    /// <summary>Mission 14: six hens, grain, the rooster, and afterwards the hunt against the clock.</summary>
    class MurgiTest : FairTest
    {
        protected override int Done => 13;
        MissionMurgi m;

        // the village in squares of half a metre: where a body fits
        const int W = 92, H = 124; const float X0 = -23f, Z0 = -13f, S = 0.5f;
        sbyte[] free;
        readonly int[] came = new int[W * H];
        readonly System.Collections.Generic.Queue<int> open = new();
        Vector3 step; int age;

        static Vector3 Mid(int c) => new(X0 + c % W * S, 0, Z0 + c / W * S);
        static int Cell(Vector3 v) => Mathf.Clamp(Mathf.RoundToInt((v.x - X0) / S), 1, W - 2) + W * Mathf.Clamp(Mathf.RoundToInt((v.z - Z0) / S), 1, H - 2);
        bool Fits(int c)
        {
            if (free[c] == 0) { Vector3 v = Mid(c); free[c] = (sbyte)(Physics.CheckCapsule(v + Vector3.up * 0.75f, v + Vector3.up * 1.4f, 0.36f, Layers.SolidMask, QueryTriggerInteraction.Ignore) ? -1 : 1); }
            return free[c] > 0;
        }

        /// where to go next on the shortest way, looked for backwards from the goal
        Vector3 Next(Vector3 to)
        {
            free ??= new sbyte[W * H];
            System.Array.Fill(came, -1);
            int me = Cell(p.transform.position), goal = Cell(to);
            open.Clear(); open.Enqueue(goal); came[goal] = goal;
            while (open.Count > 0 && came[me] < 0)
            {
                int c = open.Dequeue(), x = c % W, z = c / W;
                if (x == 0 || z == 0 || x == W - 1 || z == H - 1) continue;
                foreach (int d in new[] { 1, -1, W, -W, W + 1, W - 1, -W + 1, -W - 1 })
                {
                    int n = c + d;
                    if (came[n] >= 0 || n != me && !Fits(n)) continue;
                    came[n] = c; open.Enqueue(n);
                }
            }
            if (came[me] < 0) return to;
            int at = me;
            for (int k = 0; k < 3 && at != goal; k++) at = came[at];
            return at == goal ? to : Mid(at);
        }

        void Run(Vector3 to, float push)
        {
            if (age-- <= 0) { age = 6; step = Next(to); }
            Vector3 go = (step - p.transform.position).Flat();
            float off = Mathf.DeltaAngle(cam.yaw, M.Yaw(go)) * Mathf.Deg2Rad;
            Aim(Mathf.Sin(off) * push, Mathf.Cos(off) * push);
        }

        async Awaitable Hunt(System.Func<bool> on, string shot, float seconds)
        {
            int n = 0;
            for (int f = 0; on() && f < 60 * seconds; f++)
            {
                var h = m._hens.Where(x => !x.had).OrderBy(x => M.FlatDistance(x.b.transform.position, p.transform.position)).FirstOrDefault();
                if (h != null) Run(h.b.transform.position, 1.6f);
                await Frames(1);
                if (f % 200 == 60) await Snap($"{shot}{n++:00}");
            }
            LetGo();
        }

        protected override async Awaitable Go()
        {
            m = One<MissionMurgi>();
            Check("Dada has the next mission", Missions.NextGiver() == "dada_murgi" && m.dada.usable && !m.pen.usable, Missions.NextGiver());
            Place(m.basket.position + new Vector3(-1.7f, 0.1f, -2.2f), 15f); await Frames(50); await Snap("h_basket");
            await Ask(m.dada, "TALK", "h_start");
            Check("six hens are about", Missions.IsOn("M14", "hens") && m._left == 6 && m.hand.usable && m._handful == 3, m._left);
            Check("all of them on the ground", m.hens.All(b => Mathf.Abs(b.transform.position.y - GroundAt(b.transform.position)) < 0.1f), "");

            // grain calls them, and who eats does not run away
            var near = m._hens[0];
            Place(near.b.transform.position + new Vector3(0, 0.1f, -4.6f), 0f); await Frames(20);
            Check("button says DAANA", hud.action.Text == "DAANA", hud.action.Text);
            await Tap(); await Until(() => m._meal > 0f, 3f, "the grain"); await Frames(70);
            await Snap("h_grain");
            Check("she comes to eat", M.FlatDistance(near.b.transform.position, m.grain.position) < 1f && m._handful == 2, $"{M.FlatDistance(near.b.transform.position, m.grain.position):0.0} m");
            float began = Time.time;
            await Hunt(() => Missions.IsOn("M14", "hens") && m._left > 0, "h_", 150f);
            Check("all caught", m._left == 0, $"{m._left} left after {Time.time - began:0} s");
            await Until(() => m._flees, 6f, "the rooster");
            Check("Raja is angry", Missions.IsOn("M14", "murga") && Goal.Find("murgi_dada"), $"{M.FlatDistance(m.cock.transform.position, p.transform.position):0.0} m away");
            await Frames(50); await Snap("h_raja");
            for (int f = 0; f < 60 * 8 && m._pecked == 0; f++) { LetGo(); await Frames(1); }
            Check("who stands still is pecked", m._pecked == 1, m._pecked);
            await Snap("h_peck");
            int n = 0;
            for (int f = 0; m._flees && f < 60 * 60; f++) { Run(m.ring.position, 1.6f); await Frames(1); if (f % 120 == 60) await Snap($"h_run{n++}"); }
            LetGo();
            Check("home", !m._flees, $"pecked {m._pecked} times");
            int money = Save.Money;
            await Scene("h_end", () => p.busy);
            Check("the story is told", Save.Done("M14") && Save.Money - money == 160, $"₹{Save.Money - money}");
            Check("everybody is home", m.hens.All(b => M.FlatDistance(b.transform.position, m.basket.position) < 0.5f) && m.cock.transform.position.y > 0.5f && m.pen.usable && !m.hand.usable, "");

            await Ask(m.pen, "HENS", "h_again");
            Check("the hunt", Missions.IsRunning("murgi_hunt") && Missions.Clock >= 0f, Missions.Running?.id);
            await Hunt(() => Missions.Running != null && m._left > 0, "hh_", 150f);
            float time = m._time;
            await Until(() => Missions.Running == null, 6f, "the end");
            Check("time and medal are kept", Save.Tally("murgi_hunt_best") == (int)(time * 10f) && Save.Tally("murgi_hunt") == MissionMurgi.Hunt.Medal((int)(time * 10f)), $"{time:0.0} s, {hud.objective.BannerText}");
            await Frames(40); await Snap("hh_end");
        }
    }
}
