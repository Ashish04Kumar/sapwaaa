using UnityEngine;
using UnityEngine.UIElements;

namespace Sapuwa
{
    /// <summary>What Sapuwa can answer: up to three rows at the right, under the thumb, above the subtitle.</summary>
    public class ChoicePanel
    {
        const float High = 96f, Gap = 14f, Wide = 560f;

        class Row { public VisualElement box; public Label word; }
        readonly VisualElement _all;
        readonly Row[] _rows = new Row[3];
        ChoiceDef _choice;
        int _held = -1, _at = -1;
        float _in;

        public ChoicePanel(VisualElement root)
        {
            _all = Ui.Layer(root, new VisualElement());
            _all.usageHints = UsageHints.DynamicTransform;
            for (int i = 0; i < _rows.Length; i++)
            {
                var r = _rows[i] = new Row { box = Ui.Panel(_all, Ui.Dark(0.62f), 14f) };
                r.word = Ui.Write(r.box, Ui.White, false, TextAnchor.MiddleLeft);
                r.word.style.top = r.word.style.bottom = 0;
                r.word.style.left = 34; r.word.style.right = 20;
            }
            _all.Show(false);
        }

        public bool Shown => _all.Shown();
        public int Count => _choice?.options.Length ?? 0;

        /// null = away
        public void Ask(ChoiceDef c)
        {
            _choice = c;
            _held = _at = -1;
            _in = 0f;
            _all.Show(c != null);
            if (c != null) Fit();
        }

        public Rect RowAt(int i)
        {
            float k = ControlsLayout.Text;
            var e = ControlsLayout.Edge;
            float bottom = e.yMax - 178f * k - (Count - 1 - i) * (High + Gap) * k;
            return new Rect(e.xMax - Wide * k, bottom - High * k, Wide * k, High * k);
        }

        public void Fit()
        {
            if (_choice == null) return;
            for (int i = 0; i < _rows.Length; i++)
            {
                var r = _rows[i];
                r.box.Show(i < Count);
                if (i >= Count) continue;
                string s = _choice.options[i].label;
                Rect at = RowAt(i);
                Ui.Place(r.box, at);
                float n = Ui.Px(38), w = Ui.Width(s, n);
                if (w > at.width - 60f) n = Mathf.Floor(n * (at.width - 60f) / w);
                r.word.style.fontSize = n;
                r.word.Set(s);
            }
            Paint();
        }

        void Paint()
        {
            for (int i = 0; i < Count; i++)
            {
                bool on = i == _held || i == _at;
                _rows[i].box.style.backgroundColor = i == _held ? new Color(1, 1, 1, 0.86f) : Ui.Dark(0.62f);
                Ui.Border(_rows[i].box, 2f, on ? Ui.Accent : Ui.Light(0.40f));
                _rows[i].word.style.color = i == _held ? Ui.Ink : Ui.White;
            }
        }

        public void Press(Vector2 at) { for (int i = 0; i < Count; i++) if (RowAt(i).Contains(at)) { _held = i; Paint(); } }

        /// decided when the finger leaves, so a slip can be taken back. -1 = nothing chosen
        public int Lift(Vector2 at)
        {
            int i = _held;
            _held = -1;
            Paint();
            return i >= 0 && RowAt(i).Contains(at) ? i : -1;
        }

        /// keyboard and gamepad: up, down and the action button, or the number of the row. -1 = nothing chosen
        public int Tick(float dt)
        {
            if (_choice == null) return -1;
            if (_in < 1f) { _in = Mathf.Min(_in + dt / 0.2f, 1f); _all.style.opacity = _in; _all.style.translate = new Translate((1f - Mathf.Sin(_in * Mathf.PI / 2f)) * 40f, 0); }
            int n = Steering.NumberPressed;
            if (n >= 0 && n < Count) return n;
            int by = Steering.StepPressed;
            if (by != 0) { _at = _at < 0 ? (by > 0 ? 0 : Count - 1) : (_at + by + Count) % Count; Paint(); }
            return _at >= 0 && Steering.UsePressed ? _at : -1;
        }
    }
}
