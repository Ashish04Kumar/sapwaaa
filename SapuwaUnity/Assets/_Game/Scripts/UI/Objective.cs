using UnityEngine;
using UnityEngine.UIElements;

namespace Sapuwa
{
    /// <summary>
    /// What to do next (top left), money and what still works from the shop (top right), a marker over the goal with its
    /// distance, and the finish banner. Nothing is laid out again unless a word or a number changes.
    /// </summary>
    public class Objective
    {
        const float Gear = 184f;                  // room for the gear and the journal in the corner

        public bool hidden;                       // the Ludo board has its own panel
        public string TaskText => _text.text;
        public string BannerText => _t < 4.2f ? _head.text : "";
        public bool MarkerShown => _marker.Shown();

        readonly Player _p;
        readonly VisualElement _all, _task, _bar, _full, _least, _marker, _banner;
        readonly Label _clock, _title, _text, _metres, _head, _line;
        readonly VisualElement _purse;
        readonly Label _sum;
        readonly Power _chai, _paan;
        float _money, _seen, _t = 9f, _taskWide;
        int _tenths = -1, _shownMoney = -1, _shownFar = -1;
        bool _meter;
        Goal _goal;
        string _target;

        /// the water in the bucket, or a bar that the mission itself fills
        bool Metered => Missions.Meter >= 0f || Missions.Step != null && Missions.Step.meter && _p.carrying is WaterBucket;

        class Power { public VisualElement box, line, left; public Label word; }

        public Objective(VisualElement root, Player p)
        {
            _p = p;
            _all = Ui.Layer(root, new VisualElement());
            _task = Ui.Panel(_all, Ui.Glass);
            _task.usageHints = UsageHints.DynamicTransform;
            _title = Ui.Write(_task, Ui.Accent, true);
            _text = Ui.Write(_task, Ui.White);
            _clock = Ui.Write(_task, Ui.White, true, TextAnchor.UpperRight);
            _bar = Ui.Panel(_task, Ui.Line, 0f);
            _full = Ui.Panel(_bar, Ui.White, 0f);
            _least = Ui.Panel(_bar, Ui.White, 0f);                    // less than this is not enough
            _purse = Ui.Panel(_all, Ui.Glass);
            _sum = Ui.Write(_purse, Ui.White, false, TextAnchor.MiddleCenter);
            _chai = NewPower("CHAI POWER");
            _paan = NewPower("PAAN SMILE");
            _marker = Ui.Add(_all, new VisualElement { usageHints = UsageHints.DynamicTransform });
            Ui.Place(_marker, 0, 0, 0, 0);
            _marker.generateVisualContent += DrawMarker;
            _metres = Ui.Write(_marker, Ui.White, false, TextAnchor.LowerCenter).Shaded();
            _banner = Ui.Add(_all, new VisualElement());
            _banner.generateVisualContent += DrawBand;
            _head = Ui.Write(_banner, Ui.White, true, TextAnchor.MiddleCenter);
            _line = Ui.Write(_banner, Ui.Accent, false, TextAnchor.MiddleCenter);
            _banner.Show(false);
            _money = Save.Money;
            Missions.StepChanged += Step;
            Missions.Completed += (m, n) => Finish("MISSION COMPLETE", $"{m.title}    +₹{n}", Ui.White);
            Missions.Ended += (head, line, good) => Finish(head, line, good ? Ui.Accent : Ui.Bad);
            Missions.Failed += m => Finish("MISSION FAILED", m.title + "    Try again!", Ui.Bad);
        }

        Power NewPower(string word)
        {
            var w = new Power { box = Ui.Panel(_all, Ui.Glass, 10f) };
            w.word = Ui.Write(w.box, Ui.White, true, TextAnchor.UpperCenter);
            w.word.text = word;
            w.line = Ui.Panel(w.box, Ui.Line, 0f);
            w.left = Ui.Panel(w.line, Ui.Accent, 0f);
            w.box.Show(false);
            return w;
        }

        public void Step()
        {
            var m = Missions.Running; var s = Missions.Step;
            _title.Set(m != null ? m.title.ToUpperInvariant() : "");
            string text = s != null ? s.text + Missions.Note : "";
            if (text != _text.text) { _text.Set(text); _seen = 0f; }
            _target = s != null ? s.target : Missions.NextGiver();
            _goal = Goal.Find(_target);
            _meter = Metered;
            Fit();
        }

        public void Fit()
        {
            var edge = ControlsLayout.Edge;
            float small = Ui.Px(24), n = Ui.Px(34), h = small + n + 40f;
            _taskWide = Mathf.Max(Ui.Width(_text.text, n), 260f) + 48f;
            Ui.Place(_task, edge.x, edge.y, _taskWide, h + (_meter ? 24f : 0f));
            _title.style.fontSize = small; _text.style.fontSize = n;
            Ui.Place(_title, 24, 14, _taskWide, small);
            Ui.Place(_text, 24, 20 + small, _taskWide, n);
            _clock.style.fontSize = small; _tenths = -1;
            Ui.Place(_clock, 24, 14, _taskWide - 48f, small);
            _bar.Show(_meter);
            Ui.Place(_bar, 24, h - 2, _taskWide - 48f, 8);
            Ui.Place(_least, (_taskWide - 48f) * (Missions.Meter >= 0f ? Missions.Least : WaterBucket.Enough) - 1f, -4, 2, 16);
            _shownMoney = -1;
            float y = edge.y + 33f + Ui.Px(36) * 0.82f + 14f;
            n = Ui.Px(25);
            foreach (var w in new[] { _chai, _paan })
            {
                float wide = Ui.Width(w.word.text, n, true) + 32f;
                w.word.style.fontSize = n;
                Ui.Place(w.box, edge.xMax - Gear - wide, y, wide, n * 1.75f);
                Ui.Place(w.word, 0, n * 0.18f, wide, n * 1.2f);
                Ui.Place(w.line, 16, n * 1.42f, wide - 32f, 3);
                if (w == _chai) y += n * 1.75f + 10f;
            }
            _metres.style.fontSize = Ui.Px(26);
            Ui.Place(_metres, -80, -60, 160, 40);
            float big = Ui.Px(76), top = 1080f * 0.30f - big * 1.15f;
            _banner.style.left = _banner.style.right = 0;
            _banner.style.top = top; _banner.style.height = big * 2.3f;
            foreach (var l in new[] { _head, _line }) l.style.left = l.style.right = 0;
            _head.style.fontSize = big; _head.style.top = big * 0.28f; _head.style.height = big;
            _line.style.fontSize = Ui.Px(40); _line.style.top = big * 1.38f; _line.style.height = big * 0.7f;
        }

        void Finish(string head, string line, Color ink)
        {
            _head.Set(head); _line.Set(line);
            _head.style.color = ink;
            _t = 0f;
            _banner.Show(true);
        }

        public void Tick(float dt, bool visible, Vector2 canvas)
        {
            _all.Show(visible);
            _seen += dt;
            if (Metered != _meter) { _meter = Metered; Fit(); }
            _money = Mathf.MoveTowards(_money, Save.Money, Mathf.Max(45f, Mathf.Abs(Save.Money - _money)) * dt);
            if (!visible) return;
            Money();
            bool framing = _p.view.Framing;
            Left(_chai, _p.chai, framing);
            Left(_paan, _p.paan, framing);
            bool task = _text.text.Length > 0 && !framing;
            _task.Show(task);
            if (task)
            {
                float slide = 1f - Mathf.Pow(1f - Mathf.Clamp01(_seen / 0.35f), 3f);
                _task.style.translate = new Translate((1f - slide) * -(_taskWide + 100f), 0);
                int t = Missions.Clock < 0f ? -2 : (int)(Missions.Clock * 10f);
                if (t != _tenths) { _tenths = t; _clock.Set(t < 0 ? "" : Time_(t)); }
                if (_meter)
                {
                    bool own = Missions.Meter >= 0f;
                    float f = own ? Missions.Meter : ((WaterBucket)_p.carrying).Fill;
                    _full.style.width = Length.Percent(f * 100f);
                    _full.style.height = 8;
                    _full.style.backgroundColor = f <= (own ? Missions.Least : 0.65f) ? Ui.Bad : own ? Ui.Accent : new Color(0.52f, 0.82f, 0.98f);
                }
            }
            Mark(canvas);
            if (_t < 4.2f)
            {
                _t += dt;
                _banner.style.opacity = Mathf.Clamp01(_t / 0.3f) * Mathf.Clamp01((4.2f - _t) / 0.5f);
                if (_t >= 4.2f) _banner.Show(false);
            }
        }

        /// 754 tenths of a second = 1:15.4
        public static string Time_(int tenths) => $"{tenths / 600}:{tenths / 10 % 60:00}.{tenths % 10}";

        void Money()
        {
            int now = Mathf.RoundToInt(_money);
            _purse.Show(now > 0 || Save.Money > 0);
            if (now == _shownMoney) return;
            _shownMoney = now;
            _sum.Set("₹ " + now);
            var edge = ControlsLayout.Edge;
            float n = Ui.Px(36), w = Ui.Width(_sum.text, n) + 36f;
            _sum.style.fontSize = n;
            Ui.Place(_purse, edge.xMax - Gear - w, edge.y + 33f - n * 0.82f, w, n * 1.64f);
            Ui.Place(_sum, 0, 0, w, n * 1.64f);
        }

        static void Left(Power w, float seconds, bool framing)
        {
            bool on = seconds > 0f && !framing;
            w.box.Show(on);
            if (!on) return;
            w.left.style.height = 3;
            w.left.style.width = Length.Percent(Mathf.Clamp01(seconds / VillageShop.Lasts) * 100f);
        }

        void Mark(Vector2 canvas)
        {
            if (!_goal && _target != null) _goal = Goal.Find(_target);
            bool on = _goal && (!_p.busy || _p.riding);
            float away = on ? Vector3.Distance(_p.transform.position, _goal.transform.position) : 0f;
            on &= away >= 2.4f;
            _marker.Show(on);
            if (!on) return;
            Vector3 v = _p.view.lens.WorldToViewportPoint(_goal.transform.position + Vector3.up * _goal.height);
            Vector2 at = new(v.x * canvas.x, (1f - v.y) * canvas.y);
            bool behind = v.z <= 0f;
            var edge = new Rect(90, 275, canvas.x - 180f, canvas.y - 575f);
            if (behind) at = new Vector2(canvas.x - at.x, canvas.y);
            bool inside = !behind && edge.Contains(at);
            at = new Vector2(Mathf.Clamp(at.x, edge.xMin, edge.xMax), Mathf.Clamp(at.y, edge.yMin, edge.yMax));
            _marker.style.translate = new Translate(at.x, at.y - 26f + (inside ? Mathf.Sin(Time.time * 4f) * 6f : 0f));
            int m = Mathf.RoundToInt(away);
            if (m != _shownFar) { _shownFar = m; _metres.Set(m + " m"); }
        }

        static void DrawMarker(MeshGenerationContext m)
        {
            var g = m.painter2D;
            g.fillColor = Ui.Accent;
            g.strokeColor = new Color(0, 0, 0, 0.6f);
            g.lineWidth = 2f;
            g.BeginPath(); g.MoveTo(new Vector2(-13, -11)); g.LineTo(new Vector2(13, -11)); g.LineTo(new Vector2(0, 11)); g.ClosePath(); g.Fill(); g.Stroke();
        }

        /// a band that fades out to both sides
        static void DrawBand(MeshGenerationContext m)
        {
            Rect r = m.visualElement.contentRect;
            if (r.width < 1f) return;
            var mesh = m.Allocate(8, 18);
            Color shade = Ui.Dark(0.62f), clear = shade.With(0f);
            float[] x = { 0f, 0.3f, 0.7f, 1f };
            for (int i = 0; i < 4; i++)
                for (int k = 0; k < 2; k++)
                    mesh.SetNextVertex(new Vertex { position = new Vector3(x[i] * r.width, k * r.height, Vertex.nearZ), tint = i is 1 or 2 ? shade : clear });
            for (ushort i = 0; i < 6; i += 2)
                foreach (int k in new[] { 0, 2, 1, 2, 3, 1 }) mesh.SetNextIndex((ushort)(i + k));
        }
    }
}
