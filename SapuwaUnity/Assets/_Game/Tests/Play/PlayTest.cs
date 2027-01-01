using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Scripting;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

[assembly: AlwaysLinkAssembly]

namespace Sapuwa.PlayTests
{
    /// <summary>
    /// A robot that plays the real game through real touches on the screen and checks what happens. Only in test builds
    /// (Sapuwa/Build/Test player). Each test runs in a game of its own, so several can run at the same time:
    ///   Sapuwa_Test -batchmode -playtest walk [-seed 3] [-shots folder]
    /// Every picture lasts exactly 1/60 second of game time, however long the computer needs for it.
    /// </summary>
    public abstract class PlayTest
    {
        static readonly Dictionary<string, Func<PlayTest>> All = new()
        {
            { "walk", () => new WalkTest() }, { "porch", () => new PorchTest() }, { "talk", () => new TalkTest() }, { "mission", () => new MissionTest() },
            { "drive", () => new DriveTest() }, { "matka", () => new MatkaTest() }, { "ludo", () => new LudoTest() }, { "sheru", () => new SheruTest() }, { "race", () => new RaceTest() }, { "race_lazy", () => new LazyRaceTest() }, { "glasses", () => new GlassesTest() }, { "glasses_early", () => new EarlyGlassesTest() }, { "bazaar", () => new BazaarTest() }, { "bazaar_lost", () => new LostBazaarTest() }, { "vip_bad", () => new RideTest() }, { "vip", () => new GoodRideTest() }, { "pots_lost", () => new PotsTest() }, { "pots", () => new WonPotsTest() },
            { "journal", () => new JournalTest() }, { "wear", () => new WearTest() }, { "diary", () => new DiaryTest() }, { "diary_sold", () => new SoldDiaryTest() }, { "laddoo", () => new LaddooTest() }, { "laddoo_lost", () => new LostLaddooTest() },
            { "chanda", () => new ChandaTest() }, { "mela", () => new MelaTest() }, { "mela_late", () => new LateMelaTest() },
            { "gp", () => new GrandPrixTest() }, { "gp_lost", () => new LostGrandPrixTest() }, { "cup", () => new CupTest() }, { "murgi", () => new MurgiTest() },
            { "shop", () => new ShopTest() }, { "dialogue", () => new DialogueTest() }, { "controls", () => new ControlsTest() },
            { "look", () => new LookTest() }, { "view", () => new ViewTest() }, { "speed", () => new SpeedTest() },
        };

        protected Player p; protected Hud hud; protected FollowCamera cam;
        protected Bull bull; protected HandPump pump; protected AutoRickshaw auto; protected LudoTable table; protected VillageShop shop;
        protected MissionMatka pots; protected Charpai cot;
        protected readonly List<string> bad = new(), said = new();
        protected static string shots;
        protected static int seed = 3;
        static string _name;
        static RenderTexture _picture;
        static Touchscreen _screen;
        protected static readonly Dictionary<int, Vector2> fingers = new();
        protected float mouth;

        protected abstract Awaitable Go();
        protected virtual void Before() { }                  // the save file, before the village loads
        protected virtual bool RealTime => false;

        static string Arg(string n, string or = null)
        {
            var a = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(a, n);
            return i >= 0 && i + 1 < a.Length ? a[i + 1] : or;
        }

        static PlayTest _now;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Prepare()
        {
            _name = Arg("-playtest");
            if (_name == null) return;
            shots = Arg("-shots");
            seed = int.Parse(Arg("-seed", "3"));
            UnityEngine.Random.InitState(seed);
            Save.FileName = $"test_{_name}_{seed}.json";                 // never the player's own
            ControlsLayout.FileName = $"test_controls_{_name}_{seed}.json";
            foreach (string f in new[] { Save.FileName, Save.FileName + ".old", ControlsLayout.FileName }) File.Delete(Path.Combine(Application.persistentDataPath, f));
            Application.runInBackground = true;
            Application.logMessageReceived += (text, trace, kind) => { if (Application.isBatchMode && text.StartsWith("Screen position out of view frustum (screen pos") && text.Contains("inf")) return;      // the mouse of the computer, over a window that is not there
                if (kind is LogType.Exception or LogType.Error or LogType.Assert) { Console.WriteLine("TEST FAIL error in the log: " + text + "\n" + trace); _now?.bad.Add("log"); } };
            _now = All[_name]();
            if (!_now.RealTime) Time.captureDeltaTime = 1f / 60f;
            _now.Before();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static async void Run()
        {
            if (_now == null) return;
            var t = System.Diagnostics.Stopwatch.StartNew();
            int code = 1;
            try
            {
                InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                InputSystem.settings.maxEventBytesPerUpdate = 0;
                _screen = InputSystem.AddDevice<Touchscreen>();
                if (!_now.RealTime) Hud.Pretend = new Vector2Int(1920, 1080);
                _now.Meet();
                await _now.Frames(20);
                await _now.Go();
                code = _now.bad.Count == 0 ? 0 : 1;
            }
            catch (Exception e) { Console.WriteLine("TEST FAIL broke off: " + e); }
            Console.WriteLine($"TEST {_name} {seed}: {(code == 0 ? "all good" : "problems: " + string.Join(", ", _now.bad))}, {t.Elapsed.TotalSeconds:0} s, {Time.frameCount} pictures");
            foreach (string f in new[] { Save.FileName, Save.FileName + ".old", ControlsLayout.FileName }) File.Delete(Path.Combine(Application.persistentDataPath, f));
            Application.Quit(code);
        }

        /// finds everybody; again after the village was loaded anew
        protected void Meet()
        {
            var g = Game.I;
            p = g.player; hud = g.hud; cam = g.view; bull = g.bull;
            pump = Object.FindAnyObjectByType<HandPump>(); auto = Object.FindAnyObjectByType<AutoRickshaw>(); table = Object.FindAnyObjectByType<LudoTable>();
            shop = Object.FindAnyObjectByType<VillageShop>(); pots = Object.FindAnyObjectByType<MissionMatka>(); cot = Object.FindAnyObjectByType<Charpai>();
            g.dialogue.LineStarted += (who, text) => { if (text != "") said.Add(who + ": " + text); };
            if (RealTime) return;
            Application.targetFrameRate = -1;
            if (shots == null && !Application.isBatchMode) return;
            // without a window the picture goes into a texture; small when nobody looks at it
            if (!_picture) _picture = shots != null ? new RenderTexture(1920, 1080, 24) : new RenderTexture(320, 180, 24);
            cam.lens.targetTexture = _picture;
            if (Application.isBatchMode) { new GameObject("Eye").AddComponent<Eye>().lens = cam.lens; }
            if (shots != null) hud.GetComponent<UIDocument>().panelSettings.targetTexture = _picture;
        }

        /// Without a window Unity draws no camera by itself, so this does, after everything has moved. Every picture when
        /// somebody looks at them; otherwise every fourth, enough for the game to know what is in sight.
        [DefaultExecutionOrder(1000)]
        class Eye : MonoBehaviour
        {
            public Camera lens;
            void LateUpdate() { if (shots != null || Time.frameCount % 4 == 0) lens.Render(); }
        }

        // --- checking -------------------------------------------------------------------------------

        protected void Check(string what, bool ok, object seen)
        {
            Console.WriteLine($"TEST {(ok ? "ok  " : "FAIL")} {what}: {seen}");
            if (!ok) bad.Add(what);
        }

        protected static void Note(string s) => Console.WriteLine("TEST note " + s);

        protected async Awaitable Frames(int n)
        {
            for (int i = 0; i < n; i++)
            {
                await Awaitable.NextFrameAsync();
                await Awaitable.EndOfFrameAsync();               // now the body has its final pose; earlier it is only the bare clip
                if (p) mouth = Mathf.Max(mouth, p.hero.face.jaw);
            }
        }

        protected async Awaitable Until(Func<bool> f, float seconds, string what = "")
        {
            for (int i = 0; i < seconds * 60f; i++)
            {
                if (f()) return;
                await Frames(1);
            }
            Check("waited too long" + (what != "" ? " for " + what : ""), false, seconds + " s");
        }

        protected async Awaitable Snap(string name)
        {
            if (shots == null) return;
            Directory.CreateDirectory(shots);
            await Awaitable.EndOfFrameAsync();
            var was = RenderTexture.active;
            RenderTexture.active = _picture;
            var t = new Texture2D(_picture.width, _picture.height, TextureFormat.RGB24, false);
            t.ReadPixels(new Rect(0, 0, t.width, t.height), 0, 0);
            t.Apply();
            RenderTexture.active = was;
            File.WriteAllBytes(Path.Combine(shots, name + ".png"), t.EncodeToPNG());
            Object.Destroy(t);
        }

        // --- fingers; places are pixels of the 1080-high canvas, y down --------------------------------

        protected void Touch(int id, Vector2 at, TouchPhase phase)
        {
            float k = (Hud.Pretend.x > 0 ? Hud.Pretend.y : Screen.height) / 1080f;
            Vector2 now = new(at.x * k, (1080f - at.y) * k);
            Vector2 was = fingers.TryGetValue(id, out var w) ? w : now;
            if (phase is TouchPhase.Ended or TouchPhase.Canceled) fingers.Remove(id); else fingers[id] = now;
            InputSystem.QueueStateEvent(_screen, new TouchState { touchId = id + 1, phase = phase, position = now, delta = now - was });
        }

        protected void Down(int id, Vector2 at) => Touch(id, at, TouchPhase.Began);
        protected void Move(int id, Vector2 at) => Touch(id, at, TouchPhase.Moved);
        protected void Up(int id, Vector2 at) => Touch(id, at, TouchPhase.Ended);

        protected async Awaitable TapAt(Vector2 at, int id = 4) { Down(id, at); await Frames(3); Up(id, at); await Frames(3); }
        protected async Awaitable Tap() { Vector2 c = hud.action.Centre; Down(2, c); await Frames(1); Up(2, c); await Frames(1); }

        protected static Vector2 Centre => ControlsLayout.Centre(Ctl.Move);
        bool _down;

        /// the thumb on the joystick; up = forwards, 1 = a full push, a little past the ring
        protected void Aim(float right, float up)
        {
            if (!_down) Down(0, Centre);
            _down = true;
            Move(0, Centre + new Vector2(right, -up) * (ControlsLayout.Wide(Ctl.Move) / 2f * 1.3f));
        }

        /// straight up, measured in rings: what the hand feels
        protected void Pull(float rings) => Aim(0, rings / 1.3f);

        protected void LetGo() { if (_down) Up(0, fingers.TryGetValue(0, out _) ? Centre : Centre); _down = false; }
        protected async Awaitable Stick(float right, float up, int n) { for (int i = 0; i < n; i++) { Aim(right, up); await Frames(1); } LetGo(); }
        /// the thumb lifts and lands anew, then pulls
        protected async Awaitable Push(float right, float up) { LetGo(); await Frames(2); Aim(right, up); }

        // --- places ---------------------------------------------------------------------------------

        protected void Place(Vector3 at, float yaw) { p.Put(at, yaw); Physics.SyncTransforms(); cam.Snap(); }

        /// a little away from a spot, looking at the thing
        protected async Awaitable Near(Interactable i, float back)
        {
            Vector3 at = i.transform.TransformPoint(0.25f, 0.05f, -back);
            Place(at, M.Yaw(i.Focus - at));
            await Frames(20);
        }

        protected async Awaitable Use(Interactable i, float back)
        {
            await Near(i, back);
            await Tap();
            await Until(() => p.busy, 2f, "busy");
            await Until(() => !p.busy, 40f, "the end of " + i.verb);
        }

        protected static float GroundAt(Vector3 at, float from = 1f) =>
            Physics.Raycast(at + Vector3.up * from, Vector3.down, out var hit, from + 3f, Layers.VehicleMask) ? hit.point.y : -9f;

        protected void Park(Vector3 at, float yaw)
        {
            auto.speed = auto.steer = 0f;
            auto._trail.Clear();
            auto._goingBack = false;
            auto.transform.SetPositionAndRotation(new Vector3(at.x, GroundAt(new Vector3(at.x, 0, at.z)), at.z), M.Yaw(yaw));
            Physics.SyncTransforms();
            cam.yaw = yaw;
        }

        protected Vector3 Bone(string n) => p.hero.body.Bone(n).position;
        protected string Hands => $"{p.hero.limbs.miss * 1000:0} and {p.hero.limbs.missL * 1000:0} mm away";

        /// a direction in the world as a push of the joystick
        protected Vector2 Towards(Vector3 to, float much)
        {
            Vector3 v = Quaternion.Inverse(M.Yaw(cam.yaw)) * (to - p.transform.position).Flat().normalized * much;
            return new Vector2(v.x, v.z);
        }
    }
}
