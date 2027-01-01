using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Sapuwa.PlayTests
{
    /// <summary>Walking, running, the sprint lock, walls, the camera, and two minutes of random running.</summary>
    class WalkTest : PlayTest
    {
        protected override async Awaitable Go()
        {
            Check("stands on the ground", Mathf.Abs(p.transform.position.y - GroundAt(p.transform.position)) < 0.06f, p.transform.position);
            Check("starts idle", p.hero.Clip == "idle", p.hero.Clip);
            await Push(0, 0.3f); await Frames(60);
            float slow = p.speed;
            Aim(0, 0.62f); await Frames(60);
            Check("a lighter push is a slower walk", slow > 0.5f && slow < p.speed - 0.3f, $"{slow:0.00}, then {p.speed:0.00} m/s");
            Check("a half push walks", p.hero.Clip == "walk" && Mathf.Abs(p.speed - Player.Walk) < 0.1f, $"{p.hero.Clip} {p.speed:0.00} m/s");
            await Feet("walk", 60);
            LetGo(); await Frames(40);
            Check("stops", p.speed == 0f && p.hero.Clip == "idle", p.speed);

            Place(new(0.4f, 0.3f, -8f), 0); await Push(0, 1);
            float z = p.transform.position.z;
            await Frames(60);
            Check("full push runs", p.hero.Clip == "run" && Mathf.Abs(p.speed - Player.Run) < 0.1f, $"{p.hero.Clip} {p.speed:0.00} m/s");
            await Feet("run", 45);
            Check("runs away from the camera", p.transform.position.z > z + 5f, p.transform.position.z - z);
            LetGo();
            Vector3 from = p.transform.position;
            int n = 0;
            while ((p.speed > 0f || n < 3) && n < 120) { await Frames(1); n++; }
            Check("stops from a run within 1.2 m", Vector3.Distance(from, p.transform.position) < 1.2f, $"{Vector3.Distance(from, p.transform.position):0.00} m in {n / 60f:0.00} s");

            Place(new(0.4f, 0.3f, -11f), 0); await Push(0, 1); await Frames(40);
            Check("a full push only runs", !p.sprinting && Mathf.Abs(p.speed - Player.Run) < 0.1f, p.speed);
            Pull(1.9f); await Frames(45);
            Check("pulled further, but not to the lock, he still only runs", !p.sprinting && Mathf.Abs(p.speed - Player.Run) < 0.1f, p.speed);
            LetGo(); await Frames(50);
            Check("let go before the lock he stops", p.speed == 0f && !p.locked, p.speed);
            Place(new(0.4f, 0.3f, -11f), 0); await Push(0, 0); Pull(0.95f); await Frames(60);
            Check("a light pull upwards never runs", p.hero.Clip == "walk" && p.speed < Player.Walk + 0.1f, $"{p.hero.Clip} {p.speed:0.00} m/s");
            Pull(1.35f); await Frames(30); Pull(1.1f); await Frames(30);
            Check("a trembling thumb keeps running", p.hero.Clip == "run" && Mathf.Abs(p.speed - Player.Run) < 0.1f, $"{p.hero.Clip} {p.speed:0.00} m/s");
            Pull(0.9f); await Frames(40);
            Check("pulled back into the ring he walks again", p.hero.Clip == "walk", p.hero.Clip);
            Place(new(0.4f, 0.3f, -11f), 0); Pull(2.05f); await Frames(60);
            Check("pulled up to the lock he sprints", p.hero.Clip == "sprint" && Mathf.Abs(p.speed - Player.Sprint) < 0.1f, $"{p.hero.Clip} {p.speed:0.00} m/s");
            await Feet("sprint", 30);
            Pull(1.4f); await Frames(30);
            Check("pulled back from the lock he runs again", !p.sprinting && Mathf.Abs(p.speed - Player.Run) < 0.1f, p.speed);
            LetGo(); await Frames(50);
            Check("and let go there he stops", p.speed == 0f && !p.locked, p.speed);
            Place(new(0.4f, 0.3f, -11f), 0); await Push(0, 1); await Frames(2); Aim(0.1f, 1.7f); await Frames(10);
            LetGo(); await Frames(60);
            Check("let go on the lock he keeps sprinting", p.locked && Mathf.Abs(p.speed - Player.Sprint) < 0.1f, p.speed);
            await Push(0, 0); await Frames(50);
            Check("touching the stick unlocks", !p.locked && p.speed == 0f, p.speed);
            LetGo();

            foreach (var (what, start, mid, least) in new[] { ("mud house wall", new Vector3(-3f, 0.4f, -0.8f), new Vector3(-6.9f, 0, 4.6f), 2.6f), ("thatched house", new Vector3(5.5f, 0.4f, 13.5f), new Vector3(10.4f, 0, 9f), 2.2f),
                ("paan shop", new Vector3(0.5f, 0.4f, 9f), new Vector3(-3.75f, 0, 11.9f), 1.0f), ("bull", new Vector3(3.25f, 0.4f, -2.4f), new Vector3(3.25f, 0, 1.6f), 0.5f) })
            {
                await RunAt(start, mid, 200);
                float gap = M.FlatDistance(p.transform.position, mid);
                Check("stopped by the " + what, gap > least && p.transform.position.y < 1.2f, $"{gap:0.00} m from its middle, height {p.transform.position.y:0.00}");
            }

            Place(new(0.4f, 0.3f, -4f), 0); await Frames(5);
            float y = cam.yaw;
            Down(5, new(1300, 500)); await Frames(1);
            for (int i = 0; i < 20; i++) { Move(5, new(1300 + i * 15, 500)); await Frames(1); }
            Up(5, new(1600, 500)); await Frames(3);
            Check("a drag turns the camera", Mathf.DeltaAngle(y, cam.yaw) > 57f, Mathf.DeltaAngle(y, cam.yaw));
            Check("a drag does not move him", p.speed == 0f, p.speed);

            // two minutes of random running
            var r = new System.Random(seed);
            float R(float a, float b) => Mathf.Lerp(a, b, (float)r.NextDouble());
            Place(new(0.4f, 0.3f, -2f), 0);
            float low = 9f, high = -9f;
            int inside = 0, looks = 0, near = 0, nearThumb = 0, stuck = 0;
            Vector3 last = p.transform.position;
            await Push(0, 1);
            for (int k = 0; k < 120; k++)
            {
                float a = R(0, Mathf.PI * 2f), much = R(0.4f, 1f), turn = R(0, 1) < 0.5f ? R(-9f, 9f) : 0f;
                Aim(Mathf.Cos(a) * much, Mathf.Sin(a) * much);
                Vector2 thumb = new(1300, 500);
                if (turn != 0f) Down(5, thumb);
                for (int q = 0; q < 60; q++)
                {
                    if (turn != 0f) { thumb += new Vector2(turn, R(-2f, 2f)); Move(5, thumb); }
                    await Frames(1);
                    if (q % 5 != 0) continue;
                    looks++;
                    if (Hidden()) inside++;
                    if (cam.Room < 0.75f) { if (turn != 0f) nearThumb++; else near++; }
                }
                if (turn != 0f) Up(5, thumb);
                low = Mathf.Min(low, p.transform.position.y); high = Mathf.Max(high, p.transform.position.y);
                if (Vector3.Distance(p.transform.position, last) < 0.05f) stuck++;
                last = p.transform.position;
            }
            LetGo();
            Vector3 e = p.transform.position;
            Check("two minutes: never falls or climbs up", low > -0.3f && high < 1.6f, $"height {low:0.00} to {high:0.00}");
            Check("two minutes: stays in the village", Mathf.Abs(e.x) < 24.5f && e.z < 48.5f && e.z > -14.5f, e);
            Check("two minutes: camera never behind a wall or underground", inside == 0, $"{inside} of {looks} looks");
            Check("two minutes: camera rarely squeezed", near < looks / 40, $"left alone {near}, thumb turning it {nearThumb}, of {looks} looks");
            Check("two minutes: rarely stuck", stuck < 25, $"{stuck} of 120 seconds");
            // along every wall of the four houses, camera turned all the way round
            inside = looks = 0;
            foreach (var (hx, hz, yaw, w, d) in new[] { (-6.9f, 4.6f, -24f, 4.1f, 3.5f), (10.4f, 9f, 34f, 4.5f, 4.1f), (-10.8f, 19f, -30f, 5.6f, 5.6f), (3f, 37f, 8f, 5.4f, 3.6f) })
                for (int i = 0; i < 16; i++)
                {
                    float a = Mathf.PI * 2f * i / 16f;
                    Vector3 side = new(Mathf.Cos(a), 0, Mathf.Sin(a));
                    side /= Mathf.Max(Mathf.Abs(side.x) / w, Mathf.Abs(side.z) / d);
                    Vector3 mid = new(hx, 0.5f, hz), start = mid + M.Yaw(yaw) * side * 1.12f;
                    if (Mathf.Abs(start.x) > 23f) continue;
                    await RunAt(start, mid, 45);
                    for (int k = 0; k < 12; k++) { cam.yaw = 30f * k; await Frames(2); looks++; if (Hidden()) { inside++; Note($"hidden at {p.transform.position} yaw {30 * k}"); } }
                }
            Check("pressed against every house: camera outside", inside == 0, $"{inside} of {looks} looks");
        }

        async Awaitable RunAt(Vector3 from, Vector3 to, int n)
        {
            Place(from, M.Yaw(to - from));
            await Push(0, 1);
            await Frames(n);
            LetGo();
            await Frames(5);
        }

        /// the camera is behind a wall, inside a house or under the ground; both ways, since walls can be one-sided
        bool Hidden()
        {
            Vector3 eye = cam.lens.transform.position, head = p.transform.position + Vector3.up * 1.42f;
            return Physics.Linecast(head, eye, Layers.CameraMask) || Physics.Linecast(eye, head, Layers.CameraMask) || eye.y < p.transform.position.y - 0.6f;
        }

        /// how fast the planted foot moves over the ground, against how fast he moves
        async Awaitable Feet(string what, int n)
        {
            string[] balls = { "ball_l", "ball_r" };
            var slip = new List<float>();
            Vector3[] was = null;
            for (int i = 0; i < n; i++)
            {
                await Frames(1);
                var at = balls.Select(Bone).ToArray();
                float low = at.Min(v => v.y);
                if (was != null)
                    for (int k = 0; k < 2; k++)
                        if (at[k].y < low + 0.004f && was[k].y < p.transform.position.y + 0.06f) slip.Add(M.FlatDistance(at[k], was[k]) * 60f);
                was = at;
            }
            slip.Sort();
            float mid = slip.Count > 0 ? slip[slip.Count / 2] : 99f;
            Check("feet hold the ground in the " + what, mid < p.speed * 0.25f, $"middle value {mid:0.00} m/s at {p.speed:0.00} m/s, {slip.Count} samples");
        }
    }

    /// <summary>Walks up to every house from many places and must get onto the porch.</summary>
    class PorchTest : PlayTest
    {
        protected override void Before() { Save.Finish("M01"); Save.Finish("M02"); }

        protected override async Awaitable Go()
        {
            Park(new(18, 0, -8), 0);
            foreach (var (name, z0, z1, places) in new[] { ("House_Tiled", 7f, 4.2f, new[] { -3.6f, -3f, -2.4f, -1.8f, -0.6f, 0f, 0.6f, 1.8f, 2.4f, 3f }),
                ("House_Mud", 4.6f, 2.4f, new[] { -2.4f, -1.8f, -1.2f, -0.6f, 0f, 0.6f, 1.2f, 1.8f }), ("House_Thatched", 5f, 2.3f, new[] { 0f, 0.6f }) })
            {
                var h = GameObject.Find("World/Houses/" + name).transform;
                string line = "";
                foreach (float x in places)
                {
                    Vector3 At(float z) => h.position + h.rotation * new Vector3(-x, 0, z);          // the model faces its own +Z
                    Vector3 from = At(z0), to = At(z1);
                    p.Put(new Vector3(from.x, GroundAt(new(from.x, 0, from.z), 1.5f) + 0.03f, from.z), M.Yaw(to - from));
                    p.busy = true; p._walkTo = to;
                    await Frames(150);
                    p._walkTo = null; p.busy = false;
                    float z = (Quaternion.Inverse(h.rotation) * (p.transform.position - h.position)).z;
                    if (Mathf.Abs(z - z1) > 0.25f) line += $"  {x:0.0} stops at {z:0.00}";
                }
                Check("onto the porch of " + name, line == "", line == "" ? places.Length + " places" : line);
            }
        }
    }
}
