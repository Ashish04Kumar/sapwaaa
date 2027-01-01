using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Sapuwa
{
    /// <summary>
    /// Here the player arranges the screen for their own hands: tap a control, drag it, make it larger or smaller, and
    /// choose the size of all writing. The game stands still meanwhile. RESET brings everything back, DONE keeps it.
    /// </summary>
    public class ControlsScreen
    {
        static readonly string[] TabNames = { "WALK & DRIVE", "LUDO & SHOP" };
        static readonly Ctl[][] Tabs = { new[] { Ctl.Move, Ctl.Action, Ctl.Horn }, new[] { Ctl.Roll, Ctl.Leave } };
        const string Sample = "Is baar matka nahi tootega. Shayad.";
        const float Wide = 900f, High = 366f;
        enum Do { Nothing, Control, Size, Text, Reset, Done }

        public event Action Closed;
        public bool Shown => _all.Shown();

        readonly VisualElement _all, _panel, _ring, _tip, _chosen, _underline, _rule;
        readonly RoundButton[] _buttons = new RoundButton[5];
        readonly Label[] _tabs = new Label[2];
        readonly Label _head, _who, _sample, _tip2;
        readonly Slider[] _sliders = new Slider[2];
        readonly Label _reset, _done;
        Vector2 _canvas, _off;
        int _tab;
        Ctl _which;
        Do _doing;

        class Slider { public Label name, value; public VisualElement line, part, knob; }

        public ControlsScreen(VisualElement root)
        {
            _all = Ui.Layer(root, new VisualElement());
            _all.style.backgroundColor = Ui.Dark(0.60f);
            _ring = Ui.Add(_all, new VisualElement());
            _ring.style.backgroundColor = Ui.Light(0.07f);
            _tip = Ui.Add(_ring, new VisualElement());
            _tip.style.backgroundColor = Ui.Light(0.34f);
            for (int i = 1; i < 5; i++) _buttons[i] = new RoundButton(_all, (Ctl)i, i == 1 ? "TALK" : ControlsLayout.Items[i].Name);
            _chosen = Ui.Add(_all, new VisualElement());
            _who = Ui.Write(_all, Ui.Accent, true, TextAnchor.MiddleCenter).Shaded();
            _who.text = "SAPUWA";
            _sample = Ui.Write(_all, Ui.White, false, TextAnchor.MiddleCenter).Shaded();
            _sample.text = Sample;
            // the panel keeps its own size of writing, so that nothing jumps under the finger
            _panel = Ui.Panel(_all, Panel_(false), 18f);
            _head = Ui.Write(_panel, Ui.White, true);
            _head.text = "CONTROLS"; _head.style.fontSize = 40;
            Ui.Place(_head, 36, 26, 340, 44);
            _underline = Ui.Panel(_panel, Ui.Accent, 0f);
            for (int i = 0; i < 2; i++)
            {
                _tabs[i] = Ui.Write(_panel, Ui.Dim, true, TextAnchor.MiddleCenter);
                _tabs[i].text = TabNames[i]; _tabs[i].style.fontSize = 27;
                Ui.Place(_tabs[i], 408 + i * 238, 18, 226, 56);
            }
            _rule = Ui.Panel(_panel, Ui.Line, 0f);
            Ui.Place(_rule, 36, 92, Wide - 72, 1.5f);
            for (int i = 0; i < 2; i++)
            {
                float y = 146 + i * 76;
                var s = _sliders[i] = new Slider { name = Ui.Write(_panel, Ui.White, true), value = Ui.Write(_panel, Ui.White) };
                s.name.style.fontSize = 28; s.value.style.fontSize = 30;
                Ui.Place(s.name, 36, y - 20, 290, 40);
                Ui.Place(s.value, 330 + 420 + 32, y - 20, 100, 40);
                s.line = Ui.Panel(_panel, Ui.Light(0.22f), 2f);
                Ui.Place(s.line, 330, y - 2, 420, 4);
                s.part = Ui.Panel(_panel, Ui.Accent, 2f);
                s.knob = Ui.Add(_panel, new VisualElement());
                s.knob.style.backgroundColor = Ui.White;
            }
            _reset = Button("RESET", 36);
            _done = Button("DONE", Wide - 256);
            _tip2 = Ui.Write(_panel, Ui.Dim, false, TextAnchor.MiddleCenter);
            _tip2.style.fontSize = 28;
            Ui.Place(_tip2, 262, 294, Wide - 524, 40);
            _all.Show(false);
        }

        static Color Panel_(bool thin) { var c = Ui.Dark(thin ? 0.35f : 0.86f); return new Color(0.05f, 0.06f, 0.055f, c.a); }

        Label Button(string word, float x)
        {
            var l = Ui.Write(_panel, Ui.White, true, TextAnchor.MiddleCenter);
            l.text = word; l.style.fontSize = 32;
            Ui.Round(l, 12f);
            Ui.Place(l, x, 282, 220, 64);
            return l;
        }

        // --- where things are, in canvas pixels -----------------------------------------------------
        Rect Panel => new((_canvas.x - Wide) / 2f, 44f, Wide, High);
        Rect InPanel(float x, float y, float w, float h) => new(Panel.x + x, Panel.y + y, w, h);
        public Rect TabAt(int i) => InPanel(408 + i * 238, 18, 226, 60);
        public Rect SliderAt(int i) => InPanel(330, 116 + i * 76, 420, 60);
        public Rect ResetAt => InPanel(36, 282, 220, 64);
        public Rect DoneAt => InPanel(Wide - 256, 282, 220, 64);
        static bool In(Rect r, Vector2 p, float more) => new Rect(r.x - more, r.y - more, r.width + more * 2, r.height + more * 2).Contains(p);

        float Value(int i) => i == 0 ? Mathf.InverseLerp(ControlsLayout.Small, ControlsLayout.Large, ControlsLayout.SizeOf(_which)) : Mathf.InverseLerp(ControlsLayout.TextSmall, ControlsLayout.TextLarge, ControlsLayout.Text);

        public void Open(Vector2 canvas)
        {
            _canvas = canvas;
            _tab = 0;
            _which = Ctl.Move;
            _doing = Do.Nothing;
            _all.Show(true);
            Fit(canvas);
        }

        public void Press(Vector2 at)
        {
            _doing = Do.Nothing;
            if (Panel.Contains(at))
            {
                for (int i = 0; i < 2; i++) if (TabAt(i).Contains(at) && i != _tab) { _tab = i; _which = Tabs[i][0]; }
                for (int i = 0; i < 2; i++) if (In(SliderAt(i), at, 14f)) { _doing = i == 0 ? Do.Size : Do.Text; Drag(at); }
                if (In(ResetAt, at, 8f)) _doing = Do.Reset;
                if (In(DoneAt, at, 8f)) _doing = Do.Done;
            }
            else
            {
                float near = 24f;                                     // a finger may miss it by so much
                foreach (Ctl c in Tabs[_tab])
                {
                    float d = Vector2.Distance(at, ControlsLayout.Centre(c)) - ControlsLayout.Wide(c) / 2f;
                    if (d >= near) continue;
                    near = d; _which = c; _doing = Do.Control;
                }
                if (_doing == Do.Control) _off = ControlsLayout.Centre(_which) - at;
            }
            Paint();
        }

        public void Drag(Vector2 at)
        {
            if (_doing is Do.Size or Do.Text)
            {
                Rect r = SliderAt(_doing == Do.Size ? 0 : 1);
                float k = Mathf.Clamp01((at.x - r.x) / r.width);
                static float Snap(float v) => Mathf.Round(v / 0.05f) * 0.05f;
                if (_doing == Do.Size) ControlsLayout.Put(_which, ControlsLayout.Centre(_which), Snap(Mathf.Lerp(ControlsLayout.Small, ControlsLayout.Large, k)));
                else ControlsLayout.SetText(Snap(Mathf.Lerp(ControlsLayout.TextSmall, ControlsLayout.TextLarge, k)));
            }
            else if (_doing == Do.Control) ControlsLayout.Put(_which, at + _off, ControlsLayout.SizeOf(_which));
            Paint();
        }

        public void Lift(Vector2 at)
        {
            var was = _doing;
            _doing = Do.Nothing;
            if (was == Do.Reset && In(ResetAt, at, 8f)) ControlsLayout.Reset();
            else if (was == Do.Done && In(DoneAt, at, 8f)) { Close(); return; }
            else if (was == Do.Control)                               // nothing may stay hidden behind this panel
            {
                Rect p = Panel;
                Vector2 c = ControlsLayout.Centre(_which);
                if (In(p, c, 10f)) ControlsLayout.Put(_which, new Vector2(c.x, p.yMax + 10f + ControlsLayout.Wide(_which) / 2f), ControlsLayout.SizeOf(_which));
            }
            Paint();
        }

        public void Close()
        {
            ControlsLayout.Store();
            _all.Show(false);
            Closed?.Invoke();
        }

        public bool Overlapping(Ctl c)
        {
            foreach (Ctl o in Tabs[_tab])
                if (o != c && Vector2.Distance(ControlsLayout.Centre(c), ControlsLayout.Centre(o)) < (ControlsLayout.Wide(c) + ControlsLayout.Wide(o)) / 2f - 4f) return true;
            return false;
        }

        public void Fit(Vector2 canvas)
        {
            if (!Shown) return;
            _canvas = canvas;
            Paint();
        }

        void Paint()
        {
            Ui.Place(_panel, Panel);
            _panel.style.backgroundColor = Panel_(_doing == Do.Control);
            bool clash = false;
            _ring.Show(_tab == 0);
            for (int i = 1; i < 5; i++) _buttons[i].Show(Array.IndexOf(Tabs[_tab], (Ctl)i) >= 0);
            foreach (Ctl c in Tabs[_tab])
            {
                bool bad = Overlapping(c);
                clash |= bad;
                Color line = bad ? Ui.Bad : c == _which ? Ui.Accent : Ui.Light(0.62f);
                Vector2 at = ControlsLayout.Centre(c);
                float w = ControlsLayout.Wide(c);
                if (c == Ctl.Move)
                {
                    Ui.Circle(_ring, at, w / 2f);
                    Ui.Border(_ring, 3f, line);
                    Ui.Circle(_tip, new Vector2(w / 2f - 3f, w / 2f - 3f), w * 0.2f);
                }
                else { _buttons[(int)c].Fit(); _buttons[(int)c].Edge = line; }
                if (c != _which) continue;
                Ui.Circle(_chosen, at, w / 2f + 10f);
                Ui.Border(_chosen, 2f, line.With(0.35f));
            }
            float n = Ui.Px(36), small = Ui.Px(24);
            _who.style.fontSize = small; _sample.style.fontSize = n;
            Ui.Place(_who, _canvas.x / 2f - 500f, _canvas.y - 170f, 1000, small);
            Ui.Place(_sample, _canvas.x / 2f - 500f, _canvas.y - 160f + small, 1000, n);
            for (int i = 0; i < 2; i++) _tabs[i].style.color = i == _tab ? Ui.Accent : Ui.Dim;
            Ui.Place(_underline, 408 + _tab * 238 + 30, 74, 166, 3);
            for (int i = 0; i < 2; i++)
            {
                var s = _sliders[i];
                float y = 146 + i * 76, x = 420f * Value(i);
                s.name.Set((i == 0 ? ControlsLayout.Items[(int)_which].Name : "TEXT") + " SIZE");
                s.value.Set(Mathf.RoundToInt((i == 0 ? ControlsLayout.SizeOf(_which) : ControlsLayout.Text) * 100f) + "%");
                Ui.Place(s.part, 330, y - 2, x, 4);
                Ui.Circle(s.knob, new Vector2(330 + x, y), _doing == (i == 0 ? Do.Size : Do.Text) ? 19f : 15f);
            }
            _reset.style.backgroundColor = Ui.Light(_doing == Do.Reset ? 0.24f : 0.09f);
            _done.style.backgroundColor = Ui.Accent.With(_doing == Do.Done ? 0.75f : 1f);
            _done.style.color = Ui.Ink;
            _tip2.Set(clash ? "Controls overlap" : "Drag a control to move it");
            _tip2.style.color = clash ? Ui.Bad : Ui.Dim;
        }
    }
}
