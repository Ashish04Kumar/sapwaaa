using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;
using Finger = UnityEngine.InputSystem.EnhancedTouch.Touch;

namespace Sapuwa
{
    /// <summary>
    /// Everything on the screen, and the one place where fingers land. Each finger belongs to whatever it touched first:
    /// the joystick, a button, a panel or the camera. A mouse counts as one finger.
    /// </summary>
    [DefaultExecutionOrder(-90)]          // after the UIDocument
    [RequireComponent(typeof(UIDocument))]
    public class Hud : MonoBehaviour
    {
        const int Mouse_ = -1;

        public Player player;
        public FontAsset font;
        public float[] advances;                  // widths of the letters, measured by the editor
        public Portrait[] portraits;

        public Stick stick { get; private set; }
        public RoundButton action { get; private set; }
        public RoundButton horn { get; private set; }
        public Objective objective { get; private set; }
        public Subtitles box { get; private set; }
        public LudoPanel ludo { get; private set; }
        public ShopPanel shop { get; private set; }
        public ChoicePanel choice { get; private set; }
        public ControlsScreen controls { get; private set; }
        public Journal journal { get; private set; }
        public Notices notices { get; private set; }
        public Vector2 Canvas { get; private set; } = new(1920, 1080);

        VisualElement _game, _touch, _gear, _book, _dark;
        readonly Dictionary<int, Role> _fingers = new();
        readonly Dictionary<int, Vector2> _was = new();       // where each finger was in the last picture
        enum Role { None, Stick, Camera, Button, Controls, Choice, Journal }
        Vector2 _gearAt, _last;
        public Vector2 BookAt => _gearAt - new Vector2(92f, 0);
        Vector2Int _screen;
        Rect _safe;

        internal static Vector2Int Pretend;       // tests: another shape of screen
        static Vector2Int Size => Pretend.x > 0 ? Pretend : new Vector2Int(Screen.width, Screen.height);
        static Rect Safe => Pretend.x > 0 ? new Rect(0, 0, Pretend.x, Pretend.y) : Screen.safeArea;

        void Awake()
        {
            Ui.Font = font;
            Ui.Advances = advances;
            var root = GetComponent<UIDocument>().rootVisualElement;
            root.pickingMode = PickingMode.Ignore;
            _game = Ui.Layer(root, new VisualElement());
            _touch = Ui.Layer(_game, new VisualElement());
            var above = Ui.Layer(_game, new VisualElement());
            stick = new Stick(_touch, above, player);
            horn = new RoundButton(_touch, Ctl.Horn, "HORN");
            action = new RoundButton(_touch, Ctl.Action);
            horn.Show(false);
            action.Show(false);
            ludo = new LudoPanel(_game);
            shop = new ShopPanel(_game);
            objective = new Objective(_game, player);
            box = new Subtitles(_game, portraits);
            choice = new ChoicePanel(_game);
            _gear = Ui.Add(_game, new VisualElement());
            _gear.generateVisualContent += DrawGear;
            _book = Ui.Add(_game, new VisualElement());
            _book.generateVisualContent += DrawBook;
            notices = new Notices(_game);
            _dark = Ui.Layer(root, new VisualElement());
            _dark.style.backgroundColor = Color.black;
            _dark.Show(false);
            controls = new ControlsScreen(root);
            journal = new Journal(root, player);
        }

        void Start()
        {
            var d = Game.I.dialogue;
            d.LineStarted += (who, text) => box.Say(who, text, d.Casual, d.Casual && !player.view.Framing && !player.view.Taken);
            d.Asked += choice.Ask;
            player.interactor.Changed += i => { if (i) action.Text = i.verb; action.Appear(i); };
            action.Pressed += player.interactor.Use;
            horn.Pressed += () => { if (player.riding) player.riding.Horn(); };
            controls.Closed += GoOn;
            journal.Closed += GoOn;
            ControlsLayout.Changed += Fit;
            Measure();
            objective.Step();
        }

        void OnEnable() => EnhancedTouchSupport.Enable();
        void OnDisable() { EnhancedTouchSupport.Disable(); Steering.Touch = Vector2.zero; Time.timeScale = 1f; AudioListener.pause = false; }

        /// writing keeps clear of a phone's camera hole and round corners, controls also of the hand that holds it
        void Measure()
        {
            _screen = Size;
            _safe = Safe;
            float k = 1080f / Mathf.Max(_screen.y, 1);
            Canvas = new Vector2(_screen.x * k, 1080f);
            var s = new Rect(_safe.x * k, (_screen.y - _safe.yMax) * k, _safe.width * k, _safe.height * k);
            if (s.width < 100f || s.height < 100f) s = new Rect(Vector2.zero, Canvas);
            ControlsLayout.Fit(new Rect(s.x + 70f, s.y + 20f, s.width - 180f, s.height - 80f), new Rect(s.x + 44f, s.y + 36f, s.width - 88f, s.height - 80f));
        }

        void Fit()
        {
            stick.Fit(); action.Fit(); horn.Fit(); objective.Fit(); box.Fit(); ludo.Fit(); choice.Fit();
            if (shop.Shown) shop.Fit();
            _gearAt = new Vector2(ControlsLayout.Edge.xMax - 33f, ControlsLayout.Edge.y + 33f);
            Ui.Place(_gear, _gearAt.x - 52f, _gearAt.y - 52f, 104f, 104f);
            Ui.Place(_book, BookAt.x - 52f, BookAt.y - 52f, 104f, 104f);
            notices.Fit();
            controls.Fit(Canvas);
            journal.Fit(Canvas);
        }

        public Vector2 OnCanvas(Vector3 world)
        {
            Vector3 v = player.view.lens.WorldToViewportPoint(world);
            return v.z <= 0f ? new Vector2(-9999, -9999) : new Vector2(v.x * Canvas.x, (1f - v.y) * Canvas.y);
        }

        void Update()
        {
            if (_screen != Size || _safe != Safe) Measure();
            var d = Game.I.dialogue;
            bool dark = _dark.Shown();
            stick.Shown = !player.view.Taken && (!player.busy || player.interactor.held || player.riding && (!player.riding.hold || !d.Running));
            horn.Show(player.riding && player.riding.driver && !player.riding.hold);
            _gear.Show(!dark && (!d.Running || d.Casual));
            _book.Show(_gear.Shown());
            Fingers();
            if (Steering.BackPressed) { if (controls.Shown) controls.Close(); else if (journal.Shown) journal.Close(); else if (_gear.Shown()) OpenControls(); }
            float dt = Time.deltaTime;
            action.Tick(dt);
            stick.Tick(dt);
            objective.Tick(dt, !objective.hidden && !ludo.Shown && (!box.Shown || d.Casual), Canvas);
            notices.Tick(dt, !objective.hidden && !ludo.Shown && !player.view.Framing && (!box.Shown || d.Casual));
            if (journal.Shown) journal.Tick(Steering.Scroll * Time.unscaledDeltaTime);
            ludo.Tick(dt);
            shop.Tick(dt);
            d.Choose(choice.Tick(dt));
        }

        // --- fingers --------------------------------------------------------------------------------

        void Fingers()
        {
            float k = 1080f / Mathf.Max(_screen.y, 1);
            Vector2 C(Vector2 p) => new(p.x * k, 1080f - p.y * k);
            foreach (var t in Finger.activeTouches)
            {
                // A quick finger lands and moves within one picture, so its way is measured here and not taken from t.delta.
                int id = t.finger.index;
                Vector2 now = C(t.screenPosition);
                if (t.began) { _was[id] = C(t.startScreenPosition); Press(id, _was[id]); }
                if (t.ended) { Lift(id, now); _was.Remove(id); }              // a finger slips a little while it leaves; that is no drag
                else if (_was.TryGetValue(id, out Vector2 was) && was != now) { Drag(id, now, now - was); _was[id] = now; }
            }
            var m = Mouse.current;
            if (m == null) return;
            Vector2 at = C(m.position.ReadValue());
            if (m.leftButton.wasPressedThisFrame) Press(Mouse_, at);
            else if (m.leftButton.wasReleasedThisFrame) Lift(Mouse_, at);
            else if (m.leftButton.isPressed && at != _last) Drag(Mouse_, at, at - _last);
            _last = at;
        }

        public void Press(int id, Vector2 at) => _fingers[id] = Land(at);

        Role Land(Vector2 at)
        {
            if (controls.Shown)
            {
                if (_fingers.ContainsValue(Role.Controls)) return Role.None;
                controls.Press(at);
                return Role.Controls;
            }
            if (journal.Shown)
            {
                if (_fingers.ContainsValue(Role.Journal)) return Role.None;
                journal.Press(at);
                return Role.Journal;
            }
            if (_dark.Shown()) return Role.None;
            if (_gear.Shown() && Vector2.Distance(at, _gearAt) < 52f) { OpenControls(); return Role.None; }
            if (_book.Shown() && Vector2.Distance(at, BookAt) < 46f) { OpenJournal(); return Role.None; }
            var d = Game.I.dialogue;
            if (choice.Shown) { if (_fingers.ContainsValue(Role.Choice)) return Role.None; choice.Press(at); return Role.Choice; }
            if (d.Running && !d.Casual) { d.Next(); return Role.None; }
            if (shop.Shown && shop.Press(at)) return Role.Button;
            if (ludo.Shown)
            {
                if (ludo.leave.Hit(at)) ludo.leave.Press();
                else if (ludo.RollShown && ludo.roll.Hit(at)) ludo.roll.Press();
                else ludo.Tap(at);
                return Role.Button;
            }
            // a scene with its own view and one thing to do: the whole screen is the button
            if (action.Hit(at) || player.view.Taken && action.Shown()) { action.Press(); return Role.Button; }
            if (horn.Hit(at)) { horn.Press(); return Role.Button; }
            if (stick.Shown && stick.Zone.Contains(at) && !_fingers.ContainsValue(Role.Stick)) { stick.Press(at); return Role.Stick; }
            if (_fingers.ContainsValue(Role.Camera)) return Role.None;
            player.view.finger = true;
            return Role.Camera;
        }

        public void Drag(int id, Vector2 at, Vector2 by)
        {
            if (!_fingers.TryGetValue(id, out var r)) return;
            if (r == Role.Stick) stick.Drag(at);
            else if (r == Role.Controls) controls.Drag(at);
            else if (r == Role.Journal) journal.Drag(at);
            else if (r == Role.Camera && !player.view.Taken) player.view.DragBy(by);
        }

        public void Lift(int id, Vector2 at)
        {
            if (!_fingers.Remove(id, out var r)) return;
            if (r == Role.Stick) stick.Lift();
            else if (r == Role.Camera) player.view.finger = false;
            else if (r == Role.Controls) controls.Lift(at);
            else if (r == Role.Journal) journal.Lift(at);
            else if (r == Role.Choice) Game.I.dialogue.Choose(choice.Lift(at));
            else if (r == Role.Button) { action.Held = horn.Held = ludo.roll.Held = ludo.leave.Held = false; shop.Lift(); }
        }

        // --- controls screen, darkness --------------------------------------------------------------

        /// everything stands still while the player arranges the screen
        public void OpenControls()
        {
            if (controls.Shown || journal.Shown) return;
            StandStill();
            controls.Open(Canvas);
        }

        public void OpenJournal()
        {
            if (controls.Shown || journal.Shown) return;
            StandStill();
            journal.Open(Canvas);
        }

        void StandStill()
        {
            stick.Drop();
            player.view.finger = false;
            _fingers.Clear();
            _game.Show(false);
            Time.timeScale = 0f;
            AudioListener.pause = true;
        }

        void GoOn() { _game.Show(true); Time.timeScale = 1f; AudioListener.pause = false; }

        /// the picture goes dark, or comes back
        public async Awaitable Fade(bool toDark, float time = 0.3f)
        {
            _dark.Show(true);
            await Async.To(toDark ? 0f : 1f, toDark ? 1f : 0f, time, v => _dark.style.opacity = v);
            _dark.Show(toDark);
        }

        /// an open book
        static void DrawBook(MeshGenerationContext m)
        {
            var g = m.painter2D;
            Vector2 c = new(52f, 52f);
            g.fillColor = Ui.Dark(0.36f); g.strokeColor = Ui.Light(0.40f); g.lineWidth = 2f;
            g.BeginPath(); g.Arc(c, 33f, 0f, 360f); g.ClosePath(); g.Fill(); g.Stroke();
            g.strokeColor = Ui.White; g.lineWidth = 2.5f; g.lineJoin = LineJoin.Round;
            foreach (float s in new[] { -1f, 1f })
            {
                g.BeginPath();
                g.MoveTo(c + new Vector2(0, -8f));
                g.BezierCurveTo(c + new Vector2(5f * s, -13f), c + new Vector2(12f * s, -13f), c + new Vector2(17f * s, -11f));
                g.LineTo(c + new Vector2(17f * s, 9f));
                g.BezierCurveTo(c + new Vector2(12f * s, 7f), c + new Vector2(5f * s, 7f), c + new Vector2(0, 12f));
                g.ClosePath(); g.Stroke();
            }
        }

        static void DrawGear(MeshGenerationContext m)
        {
            var g = m.painter2D;
            Vector2 c = new(52f, 52f);
            g.fillColor = Ui.Dark(0.36f); g.strokeColor = Ui.Light(0.40f); g.lineWidth = 2f;
            g.BeginPath(); g.Arc(c, 33f, 0f, 360f); g.ClosePath(); g.Fill(); g.Stroke();
            g.strokeColor = g.fillColor = Ui.White; g.lineWidth = 2.5f;
            float[] knob = { 6f, -7f, 2f };
            for (int k = 0; k < 3; k++)
            {
                float y = c.y + (k - 1) * 11f;
                g.BeginPath(); g.MoveTo(new Vector2(c.x - 15f, y)); g.LineTo(new Vector2(c.x + 15f, y)); g.Stroke();
                g.BeginPath(); g.Arc(new Vector2(c.x + knob[k], y), 4.6f, 0f, 360f); g.ClosePath(); g.Fill();
            }
        }
    }
}
