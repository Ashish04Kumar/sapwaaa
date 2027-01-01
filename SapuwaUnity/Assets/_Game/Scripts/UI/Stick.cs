using UnityEngine;
using UnityEngine.UIElements;

namespace Sapuwa
{
    /// <summary>
    /// The joystick. It starts wherever the thumb lands in its corner. A light pull walks, a pull past the ring runs, and
    /// only a long pull up to the lock sprints. Let go there and he keeps sprinting, while a drag on the right side
    /// steers. Touching the joystick again, or pulling back, ends it. Each step falls back a little later than it starts,
    /// so a thumb that trembles does not switch to and fro.
    /// </summary>
    public class Stick
    {
        // all in times the ring's radius, which is about 8 mm on a phone
        public const float Run = 1.25f, Sprint = 2f;
        const float Dead = 0.12f, RunStay = 1f, SprintStay = 1.65f;
        const float WalkMost = 0.5f;              // how hard a push the player still walks with, see Player.RunPush

        readonly VisualElement _ring, _tip, _lock;
        readonly Player _p;
        Vector2 _centre, _start;
        float _radius = 135f, _glow, _sprint = Sprint;
        bool _held, _onLock, _run, _near;

        public Stick(VisualElement layer, VisualElement above, Player p)
        {
            _p = p;
            _ring = Ui.Add(layer, new VisualElement { usageHints = UsageHints.DynamicTransform });
            _tip = Ui.Add(layer, new VisualElement { usageHints = UsageHints.DynamicTransform });
            _lock = Ui.Add(above, new VisualElement());
            _lock.generateVisualContent += DrawLock;
            _lock.Show(false);
        }

        public bool Shown { get => _ring.Shown(); set { if (value == Shown) return; _ring.Show(value); _tip.Show(value); if (!value) Drop(); } }

        public void Fit()
        {
            _centre = ControlsLayout.Centre(Ctl.Move);
            _radius = ControlsLayout.Wide(Ctl.Move) / 2f;
            if (!_held) _start = _centre;
            Ui.Circle(_ring, Vector2.zero, _radius);
            Ui.Circle(_tip, Vector2.zero, _radius * 0.4f);
            Move(_start, Vector2.zero);
            Paint();
        }

        void Paint()
        {
            _ring.style.backgroundColor = Ui.Dark(_held ? 0.26f : 0.2f);
            Ui.Border(_ring, 3f, Ui.Light(_held ? 0.72f : 0.5f));
            _tip.style.backgroundColor = Ui.Light(_held ? 0.66f : 0.34f);
        }

        void Move(Vector2 at, Vector2 off)
        {
            _ring.style.translate = new Translate(at.x, at.y);
            _tip.style.translate = new Translate(at.x + off.x, at.y + off.y);
        }

        /// the corner in which a thumb means the joystick
        public Rect Zone { get { float k = ControlsLayout.SizeOf(Ctl.Move); return new Rect(_centre.x - 460f * 0.38f * k, _centre.y - 420f * 0.6f * k, 460f * k, 420f * k); } }

        public void Press(Vector2 at)
        {
            _held = true;
            _start = at;
            _p.locked = _run = _near = false;
            // a thumb that lands high up, on a large joystick, must still find room for the long pull
            _sprint = Mathf.Clamp((at.y - ControlsLayout.Area.yMin) / _radius - 0.2f, Run + 0.2f, Sprint);
            Move(at, Vector2.zero);
            Paint();
        }

        public void Drag(Vector2 at)
        {
            Vector2 d = (at - _start) / _radius;
            float up = -d.y, far = d.magnitude;
            Vector2 v = Vector2.ClampMagnitude(d, 1f);
            Move(_start, v * _radius);
            _run = far > (_run ? RunStay : Run);
            float push = _p.riding ? Mathf.InverseLerp(Dead, 1f, far)                   // the rickshaw wants every shade in between
                : _run ? 1f : Mathf.InverseLerp(Dead, 0.75f, far) * WalkMost;
            Steering.Touch = far < Dead ? Vector2.zero : v.normalized * push * new Vector2(1, -1);
            bool was = _p.sprinting;
            float aside = Mathf.Abs(d.x);
            _p.sprinting = !_p.busy && up > (was ? Mathf.Min(SprintStay, _sprint - 0.2f) : _sprint) && aside < up * (was ? 1.2f : 0.7f);     // 35 degrees to either side to start, 50 to stay
            _onLock = _p.sprinting;
            _near = _run && !_p.riding && up > aside * 1.4f;          // shows where the lock is
        }

        public void Lift()
        {
            _p.locked = _onLock && !_p.busy;
            Free();
        }

        /// the finger is forgotten, as when the game is stopped
        public void Drop() { _p.locked = false; Free(); }

        void Free()
        {
            _p.sprinting = _onLock = _held = _run = _near = false;
            Steering.Touch = Vector2.zero;
            Vector2 was = _start;
            _start = _centre;
            Move(_centre, Vector2.zero);
            if (_p.locked) _start = was;                              // the lock stays where it was
            Paint();
        }

        public void Tick(float dt)
        {
            if (_p.busy) _p.sprinting = _onLock = _near = false;
            float want = _p.sprinting || _p.locked ? 1f : _near ? 0.7f : 0f;
            _glow = Mathf.MoveTowards(_glow, want, dt * 6f);
            bool on = _glow > 0.01f;
            _lock.Show(on);
            if (!on) return;
            float top = _radius * ControlsLayout.Lock + ControlsLayout.LockSize + 6f;
            Ui.Place(_lock, _start.x - 60f, _start.y - top, 120f, top);
            _lock.style.opacity = _glow;
            _lock.MarkDirtyRepaint();
        }

        void DrawLock(MeshGenerationContext m)
        {
            var g = m.painter2D;
            Vector2 c = new(60f, ControlsLayout.LockSize + 6f);
            bool hot = _onLock || _p.locked;
            g.fillColor = hot ? Ui.Accent : Ui.Dark(0.36f);
            g.strokeColor = hot ? Ui.Accent : Ui.Light(0.62f);
            g.lineWidth = 2.5f;
            g.BeginPath(); g.Arc(c, ControlsLayout.LockSize, 0f, 360f); g.ClosePath(); g.Fill(); g.Stroke();
            Color ink = hot ? Ui.Ink : new Color(1, 1, 1, 0.9f);
            g.fillColor = g.strokeColor = ink;
            g.BeginPath(); g.MoveTo(c + new Vector2(-11, -2)); g.LineTo(c + new Vector2(11, -2)); g.LineTo(c + new Vector2(11, 15)); g.LineTo(c + new Vector2(-11, 15)); g.ClosePath(); g.Fill();
            g.lineWidth = 3f;
            g.BeginPath(); g.Arc(c + new Vector2(0, -3), 8f, 180f, 360f); g.Stroke();
            if (hot) return;
            float foot = _radius * ControlsLayout.Lock + ControlsLayout.LockSize + 6f;                    // the middle of the ring
            g.lineWidth = 3.5f;
            for (int k = 0; k < 3; k++)                               // arrows from the ring to the lock
            {
                Vector2 p = new(60f, foot - _radius * (1.32f + k * 0.2f));
                g.strokeColor = new Color(1, 1, 1, 0.25f + 0.6f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 5f - k * 0.7f)));
                g.BeginPath(); g.MoveTo(p + new Vector2(-13, 7)); g.LineTo(p); g.LineTo(p + new Vector2(13, 7)); g.Stroke();
            }
        }
    }
}
