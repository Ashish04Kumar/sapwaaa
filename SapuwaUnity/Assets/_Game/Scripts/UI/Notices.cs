using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Sapuwa
{
    /// <summary>Short news at the top of the screen: an achievement, a marble. And the card at the beginning of a chapter.</summary>
    public class Notices
    {
        const string Proud = "ACHIEVEMENT";
        const float Lasts = 3.6f, Card = 5f;

        readonly VisualElement _root, _box, _card;
        readonly Label _head, _text, _number, _title, _line;
        readonly List<(string head, string text)> _wait = new();
        float _t = 99f, _c = 99f;

        public string Text => _box.Shown() ? _text.text : "";
        public string Chapter => _card.Shown() ? _title.text : "";

        public Notices(VisualElement root)
        {
            _root = Ui.Layer(root, new VisualElement());
            _box = Ui.Panel(_root, Ui.Dark(0.72f), 14f);
            _box.usageHints = UsageHints.DynamicTransform;
            _head = Ui.Write(_box, Ui.Accent, true, TextAnchor.MiddleCenter);
            _text = Ui.Write(_box, Ui.White, false, TextAnchor.MiddleCenter);
            _card = Ui.Add(_root, new VisualElement());
            _card.style.backgroundColor = Ui.Dark(0.62f);
            _number = Ui.Write(_card, Ui.Accent, true, TextAnchor.MiddleCenter);
            _title = Ui.Write(_card, Ui.White, false, TextAnchor.MiddleCenter);
            _line = Ui.Write(_card, Ui.Dim, false, TextAnchor.MiddleCenter);
            foreach (var l in new[] { _head, _text, _number, _title, _line }) l.style.left = l.style.right = 0;
            _box.Show(false); _card.Show(false);
            Feats.Reached += f => Say(Proud, $"{f.title}  ·  +₹{f.money}");
            Missions.Started += Begin;
        }

        /// the first mission of a chapter, and only the first time
        void Begin(MissionDef m)
        {
            var all = Game.I.data.chapters;
            for (int i = 0; i < all.Length; i++)
                if (all[i].missions[0] == m.id && !Save.Done(m.id)) { _number.Set("CHAPTER " + (i + 1)); _title.Set(all[i].title); _line.Set(all[i].text); _c = 0f; _card.Show(true); Fit(); return; }
        }

        /// newer news of the same kind takes the place of what still waits, except for achievements
        public void Say(string head, string text)
        {
            if (head != Proud) _wait.RemoveAll(w => w.head == head);
            _wait.Add((head, text));
        }

        public void Fit()
        {
            var e = ControlsLayout.Edge;
            float n = Ui.Px(34), small = Ui.Px(22), w = Mathf.Max(Ui.Width(_text.text, n), 240f) + 60f, h = n + small + 38f;
            Ui.Place(_box, e.center.x - w / 2f, e.y + 118f, w, h);
            _head.style.fontSize = small; _head.style.top = 12; _head.style.height = small;
            _text.style.fontSize = n; _text.style.top = 20 + small; _text.style.height = n;
            float big = Ui.Px(78);
            _card.style.left = _card.style.right = 0; _card.style.top = 1080f * 0.34f; _card.style.height = big * 2.9f;
            _number.style.fontSize = Ui.Px(30); _number.style.top = big * 0.3f; _number.style.height = big * 0.5f;
            _title.style.fontSize = big; _title.style.top = big * 0.8f; _title.style.height = big;
            _line.style.fontSize = Ui.Px(36); _line.style.top = big * 1.95f; _line.style.height = big * 0.6f;
        }

        public void Tick(float dt, bool visible)
        {
            _root.Show(visible);
            if (!visible) return;
            if (_t >= Lasts)
            {
                if (_wait.Count == 0) { if (_t < 50f) { _t = 99f; _box.Show(false); } }
                else { var (h, t) = _wait[0]; _wait.RemoveAt(0); _head.Set(h); _text.Set(t); _t = 0f; _box.Show(true); Fit(); }
            }
            if (_t < Lasts)
            {
                _t += dt;
                float k = Mathf.Clamp01(_t / 0.25f) * Mathf.Clamp01((Lasts - _t) / 0.3f);
                _box.style.opacity = k;
                _box.style.translate = new Translate(0, (1f - k) * -30f);
            }
            if (_c >= Card) return;
            _c += dt;
            _card.style.opacity = Mathf.Clamp01(_c / 0.5f) * Mathf.Clamp01((Card - _c) / 0.7f);
            if (_c >= Card) _card.Show(false);
        }
    }
}
