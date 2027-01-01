using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using Unity.Profiling;
using System.Collections.Generic;
using System.Linq;

namespace Sapuwa.PlayTests
{
    /// <summary>Arranges the screen with real touches: drag, resize, writing, reset, keep, a broken file, and plays with it.</summary>
    class ControlsTest : PlayTest
    {
        protected override void Before() { Save.Finish("M01"); Save.AddMoney(90); }
        ControlsScreen C => hud.controls;
        static Vector2 Of(Ctl c) => ControlsLayout.Centre(c);
        Vector2 Gear => new(ControlsLayout.Edge.xMax - 33f, ControlsLayout.Edge.y + 33f);

        async Awaitable Drag(Vector2 from, Vector2 to)
        {
            Down(4, from); await Frames(2);
            for (int i = 0; i < 8; i++) { Move(4, Vector2.Lerp(from, to, (i + 1) / 8f)); await Frames(1); }
            Up(4, to); await Frames(3);
        }

        protected override async Awaitable Go()
        {
            p.chai = 40f;
            Place(new(0.6f, 0, 2f), 0); await Frames(30); await Snap("c_0");
            Aim(0, 1); await Frames(30);
            Check("he runs", p.speed > 2f, p.speed);
            await TapAt(Gear);
            Check("the screen is open and the game stands", C.Shown && Time.timeScale == 0f, Time.timeScale);
            LetGo();
            Vector3 stood = p.transform.position;
            await Frames(20);
            Check("nothing moves meanwhile", p.transform.position == stood, p.transform.position);
            await Snap("c_1");

            Vector2 was = Of(Ctl.Move);
            await Drag(was + new Vector2(30, 10), was + new Vector2(330, -90));
            Check("the joystick went along", Vector2.Distance(Of(Ctl.Move), was + new Vector2(300, -100)) < 1.5f, Of(Ctl.Move));
            Rect size = C.SliderAt(0);
            await Drag(size.position + new Vector2(170, 30), size.position + new Vector2(420, 30));
            Check("as large as it gets", Mathf.Approximately(ControlsLayout.SizeOf(Ctl.Move), ControlsLayout.Large), ControlsLayout.SizeOf(Ctl.Move));
            await Drag(Of(Ctl.Move), new Vector2(-500, -500));
            float r = ControlsLayout.Wide(Ctl.Move) / 2f; Vector2 at = Of(Ctl.Move); Rect area = ControlsLayout.Area;
            Check("it cannot leave the screen, the lock has room", at.x - r >= area.x - 0.5f && at.y - r * ControlsLayout.Lock - ControlsLayout.LockSize >= area.y - 0.5f, at);
            await Drag(at, new Vector2(560, 700));
            await Drag(Of(Ctl.Action), new Vector2(1500, 640));
            await Drag(size.position + new Vector2(170, 30), size.position + new Vector2(-10, 30));
            Check("small action button", Mathf.Approximately(ControlsLayout.SizeOf(Ctl.Action), ControlsLayout.Small), ControlsLayout.SizeOf(Ctl.Action));
            await Drag(Of(Ctl.Horn), Of(Ctl.Action) + new Vector2(20, 20));
            Check("says that two overlap", C.Overlapping(Ctl.Horn) && C.Overlapping(Ctl.Action), C.Overlapping(Ctl.Horn));
            await Snap("c_2");
            Rect panel = new(510, 44, 900, 366);
            await Drag(Of(Ctl.Horn), panel.center);
            Check("nothing hides behind the panel", !panel.Contains(Of(Ctl.Horn)), Of(Ctl.Horn));
            await Drag(Of(Ctl.Horn), new Vector2(1750, 800));
            Rect text = C.SliderAt(1);
            await Drag(text.center, text.position + new Vector2(420, 30));
            Check("larger writing", Mathf.Approximately(ControlsLayout.Text, ControlsLayout.TextLarge), ControlsLayout.Text);
            await TapAt(C.TabAt(1).center);
            await Drag(Of(Ctl.Leave), new Vector2(300, 600));
            Check("second page moves LEAVE", Vector2.Distance(Of(Ctl.Leave), new Vector2(300, 600)) < 2f, Of(Ctl.Leave));
            await Snap("c_3");
            await TapAt(C.DoneAt.center);
            Check("back in the game", !C.Shown && Time.timeScale == 1f && hud.stick.Shown, Time.timeScale);
            stood = p.transform.position;
            await Frames(60);
            Check("the thumb was lifted meanwhile: he stands", p.speed < 0.05f && Vector3.Distance(p.transform.position, stood) < 1.5f, p.speed);

            Check("the joystick is where he put it", Vector2.Distance(Centre, new Vector2(560, 700)) < 2f && Mathf.Approximately(ControlsLayout.Wide(Ctl.Move), 405f), Centre);
            Check("the button too", Vector2.Distance(hud.action.Centre, new Vector2(1500, 640)) < 2f, hud.action.Centre);
            Place(new(0.6f, 0, 2f), 0);
            await Stick(0, 1, 60);
            Down(0, Centre); await Frames(2); Move(0, Centre + new Vector2(0, -262)); await Frames(60);
            Check("he runs with the large ring", p.speed > 3f && !p.sprinting, p.speed);
            Move(0, Centre + new Vector2(0, -410)); await Frames(60);
            Check("and sprints past it", p.sprinting && p.speed > 6f, p.speed);
            await Snap("c_4");
            Up(0, Centre); await Frames(60);
            await Near(bull.spot, 0.7f);
            Check("TALK at its new place", p.interactor.Current && hud.action.Text == "TALK", hud.action.Text);
            await Tap();
            await Until(() => Game.I.dialogue.Running, 4f); await Frames(30); await Snap("c_5");
            while (p.busy) { Down(4, new(960, 300)); await Frames(4); Up(4, new(960, 300)); await Frames(10); }

            ControlsLayout.Put(Ctl.Move, new Vector2(1500, 850), 1f); await Frames(2);      // a joystick on the right: the other half turns the view
            float yaw = cam.yaw;
            Down(6, new(500, 500)); await Frames(2);
            for (int i = 0; i < 12; i++) { Move(6, new(500 + i * 12, 500)); await Frames(1); }
            Up(6, new(640, 500)); await Frames(1);
            Check("left hand turns the view then", Mathf.Abs(Mathf.DeltaAngle(yaw, cam.yaw)) > 6f, Mathf.DeltaAngle(yaw, cam.yaw));

            ControlsLayout.Load();
            Check("kept in the file", Vector2.Distance(Of(Ctl.Move), new Vector2(560, 700)) < 2f && Mathf.Approximately(ControlsLayout.Text, ControlsLayout.TextLarge), Of(Ctl.Move));
            string file = Path.Combine(Application.persistentDataPath, ControlsLayout.FileName);
            foreach (string broken in new[] { "", "{", "[1]", "{\"text\":\"big\",\"own\":[{\"id\":1,\"x\":\"a\"}]}", "{\"text\":99,\"own\":[{\"id\":0,\"x\":-5,\"y\":9,\"size\":70},{\"id\":77}]}" })
            {
                File.WriteAllText(file, broken);
                ControlsLayout.Load();
                Check("a broken file does no harm", OnScreen(ControlsLayout.Area) && ControlsLayout.Text <= ControlsLayout.TextLarge, broken);
            }
            hud.OpenControls(); await Frames(3);
            await TapAt(C.ResetAt.center);
            Check("reset", ControlsLayout.Text == 1f && Vector2.Distance(Of(Ctl.Move), was) < 1f, Of(Ctl.Move));
            await TapAt(C.DoneAt.center);

            foreach (var v in new[] { new Vector2Int(2400, 1080), new Vector2Int(1600, 1200), new Vector2Int(1280, 720) })
            {
                Hud.Pretend = v; await Frames(4);
                Check($"all on the screen at {v.x} x {v.y}", OnScreen(new Rect(Vector2.zero, hud.Canvas)) && C.TabAt(1).xMax < hud.Canvas.x, hud.Canvas);
            }
        }

        static bool OnScreen(Rect a)
        {
            foreach (var c in new[] { Ctl.Move, Ctl.Action, Ctl.Horn, Ctl.Roll, Ctl.Leave })
            {
                float r = ControlsLayout.Wide(c) / 2f - 1f; Vector2 at = Of(c);
                if (at.x - r < a.xMin || at.x + r > a.xMax || at.y - r < a.yMin || at.y + r > a.yMax) return false;
            }
            return true;
        }
    }

    /// <summary>Only pictures: the first minute of the game and the shopkeeper, for looking at.</summary>
    class LookTest : PlayTest
    {
        protected override async Awaitable Go()
        {
            await Snap("a_start");
            // the same place, pose and lens as the benchmark picture of the Godot version, in the running game
            var screen = hud.GetComponent<UnityEngine.UIElements.UIDocument>().rootVisualElement;
            var lens = new GameObject("benchmark lens").transform;
            Vector3 stand = new(0.62f, 1.38f, -5.5f);
            lens.SetPositionAndRotation(stand, Quaternion.LookRotation(new Vector3(0.5f, 1.28f, 0f) - stand));
            Vector3 home = p.transform.position;
            Place(new(-0.72f, 0.02f, -1.35f), 153f);
            cam.Take(lens, () => 42f);
            screen.style.display = UnityEngine.UIElements.DisplayStyle.None;
            await Frames(90); await Snap("a_benchmark");
            screen.style.display = UnityEngine.UIElements.DisplayStyle.Flex;
            cam.GiveBack();
            Place(home, 0f); await Frames(20);
            await Push(0, 1); await Frames(70); await Snap("a_run");
            Aim(0, 1.6f); await Frames(50); await Snap("a_sprint"); LetGo();
            Place(new(-1.4f, 0.1f, 9.1f), -40); await Frames(110); await Snap("k_far");
            await Near(shop.spot, 0.4f); await Frames(30); await Snap("k_near");
            var eye = new GameObject("eye").transform;
            eye.SetParent(shop.transform, false);
            Vector3 from = new(0.35f, 1.55f, -1.55f), to = new(0.05f, 1.42f, -0.25f);
            eye.SetLocalPositionAndRotation(from, Quaternion.LookRotation(to - from));
            cam.Take(eye, () => 38f);
            foreach (string c in new[] { "greet", "give", "laugh" }) { shop.keeper.Act(c); for (int k = 1; k < 4; k++) { await Frames(32); await Snap($"k_{c}_{k}"); } await Frames(60); }
            await Snap("k_idle");
            cam.GiveBack();
        }
    }

    /// <summary>How long pictures take on this computer, along a walk through the whole village. In real time, in a window.</summary>
    class SpeedTest : PlayTest
    {
        protected override bool RealTime => true;

        protected override async Awaitable Go()
        {
            var draws = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
            var batches = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
            var tris = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
            var garbage = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            var memory = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "System Used Memory");
            foreach (int rate in new[] { 60, -1 })
            {
                Application.targetFrameRate = rate;
                foreach (var (what, at, yaw) in new[] { ("start", new Vector3(0.2f, 0.1f, -4f), 0f), ("lane", new Vector3(1.2f, 0.1f, 8f), 0f), ("shop", new Vector3(-1.4f, 0.1f, 9f), -40f), ("back", new Vector3(1f, 0.1f, 30f), 180f), ("bazaar", new Vector3(1f, 0.1f, -6.4f), 90f) })
                {
                    p.Put(at, yaw); Physics.SyncTransforms(); cam.Snap();
                    await Frames(30);
                    var ms = new List<float>(); long d = 0, s = 0, t = 0, g = 0; int n = 0;
                    for (float end = Time.unscaledTime + 3f; Time.unscaledTime < end; n++)
                    {
                        if (what != "shop") Aim(0.15f * Mathf.Sin(n * 0.02f), 1);
                        await Frames(1);
                        ms.Add(Time.unscaledDeltaTime * 1000f);
                        d += draws.LastValue; s += batches.LastValue; t += tris.LastValue; g += garbage.LastValue;
                    }
                    LetGo();
                    ms.Sort();
                    Note($"{(rate > 0 ? "60 wanted" : "unlimited")} {what}: {1000f / ms.Average():0.0} pictures a second, middle {ms[ms.Count / 2]:0.0} ms, one in a hundred over {ms[(int)(ms.Count * 0.99f)]:0.0} ms, draws {d / n}, passes {s / n}, triangles {t / n}, garbage {g / n} bytes a picture, memory {memory.LastValue >> 20} MB, scale {Object.FindAnyObjectByType<Quality>().Scale:0.00}");
                }
            }
            foreach (var r in new[] { draws, batches, tris, garbage, memory }) r.Dispose();
            Note($"{SystemInfo.graphicsDeviceName}, {SystemInfo.graphicsDeviceType}, {Screen.width} x {Screen.height}, quality {QualitySettings.names[QualitySettings.GetQualityLevel()]}");
        }
    }
}
