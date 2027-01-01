using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Sapuwa
{
    /// <summary>
    /// The journal: the story so far, with every finished mission to be played again; what was collected and done; and the
    /// achievements. The game stands still meanwhile. The list is moved with the finger.
    /// </summary>
    public class Journal
    {
        public static readonly string[] TabNames = { "STORY", "COLLECTION", "ACHIEVEMENTS" };
        const float Head = 110f, TabWide = 300f, Gap = 10f;

        /// one line of the list; what is null is not shown
        public class Item { public string title, text, right, button; public float part = -1f; public bool chapter, dim; public Action press; internal float y, high; }
        class Row { public VisualElement box, bar, full; public Label title, text, right, button; }

        public event Action Closed;
        public bool Shown => _all.Shown();
        public IReadOnlyList<Item> Items => _items;
        public int Tab { get; private set; }

        readonly VisualElement _all, _panel, _window, _list, _underline;
        readonly Label _close;
        readonly Label[] _tabs = new Label[3];
        readonly List<Row> _rows = new();
        readonly List<Item> _items = new();
        readonly Player _p;
        Vector2 _canvas, _from;
        float _scroll, _long, _was;
        bool _drags, _inList, _onClose;
        int _held = -1;

        public Journal(VisualElement root, Player p)
        {
            _p = p;
            _all = Ui.Layer(root, new VisualElement());
            _all.style.backgroundColor = Ui.Dark(0.60f);
            _panel = Ui.Panel(_all, new Color(0.05f, 0.06f, 0.055f, Ui.Dark(0.86f).a), 18f);
            for (int i = 0; i < 3; i++) { _tabs[i] = Ui.Write(_panel, Ui.Dim, true, TextAnchor.MiddleCenter); _tabs[i].text = TabNames[i]; }
            _underline = Ui.Panel(_panel, Ui.Accent, 0f);
            _close = Ui.Write(_panel, Ui.Ink, true, TextAnchor.MiddleCenter);
            _close.text = "DONE";
            Ui.Round(_close, 12f);
            _window = Ui.Add(_panel, new VisualElement());
            _window.style.overflow = Overflow.Hidden;
            _list = Ui.Add(_window, new VisualElement { usageHints = UsageHints.DynamicTransform });
            _list.style.left = _list.style.right = _list.style.top = 0;
            _all.Show(false);
        }

        // --- where things are, in canvas pixels -----------------------------------------------------

        Rect Panel { get { float w = Mathf.Min(_canvas.x - 200f, 1560f); return new Rect((_canvas.x - w) / 2f, 50f, w, 980f); } }
        Rect Window { get { var p = Panel; return new Rect(p.x + 30f, p.y + Head, p.width - 60f, p.height - Head - 24f); } }
        public Rect TabAt(int i) => new(Panel.x + 30f + i * TabWide, Panel.y + 18f, TabWide, 72f);
        public Rect CloseAt => new(Panel.xMax - 226f, Panel.y + 22f, 196f, 64f);
        public Rect ButtonAt(int i) { var w = Window; var t = _items[i]; return new Rect(w.xMax - 236f, w.y + t.y - _scroll + t.high / 2f - 34f, 216f, 68f); }

        internal float ButtonY(int i) => ButtonAt(i).y;

        // --- what is in it --------------------------------------------------------------------------

        void Fill()
        {
            _items.Clear();
            var d = Game.I.data;
            if (Tab == 0) Story(d); else if (Tab == 1) Collection(d); else Proud(d);
        }

        void Story(GameData d)
        {
            int number = 0;
            foreach (var c in d.chapters)
            {
                number++;
                bool open = Array.Exists(c.missions, Known);
                _items.Add(new Item { chapter = true, title = open ? $"{number}.  {c.title}" : $"{number}.  ???", text = open ? c.text : "This part of the story is still ahead", dim = !open });
                if (!open) continue;
                foreach (string id in c.missions)
                {
                    var m = Missions.Find(id);
                    if (!Known(id)) continue;
                    var t = new Item { title = m.title };
                    bool runs = Missions.IsRunning(id), done = Save.Done(id);
                    if (runs) { t.text = Missions.Step.text; t.right = "NOW"; }
                    else if (Missions.Again == id) { t.text = "Ready to be played again. Follow the arrow!"; t.button = "CANCEL"; t.press = () => Missions.Repeat(""); }
                    else if (done)
                    {
                        t.text = m.tale;
                        if (Missions.Running == null) { t.button = "AGAIN"; t.press = () => { Missions.Repeat(id); Close(); }; }
                        else t.right = "DONE";
                    }
                    else { t.text = "New! Follow the arrow"; t.right = "NEXT"; }
                    _items.Add(t);
                }
            }
        }

        /// done, running, or the next one
        static bool Known(string id)
        {
            var m = Missions.Find(id);
            return m != null && (Save.Done(id) || Missions.IsRunning(id) || string.IsNullOrEmpty(m.after) || Save.Done(m.after));
        }

        void Collection(GameData d)
        {
            int found = Save.Tally("kancha");
            float near = Marbles.Nearest(_p.transform.position);
            _items.Add(new Item { chapter = true, title = "Kanche", text = "Marbles lie all over the village" });
            _items.Add(new Item { title = "Kanche found", text = found >= Marbles.Count ? "All of them! Kancha King!" : near < 9999f ? $"The nearest one is {Mathf.CeilToInt(near)} metres away" : "", right = $"{found} / {Marbles.Count}", part = found / (float)Marbles.Count });
            if (Save.Done(MissionGrandPrix.Id))
            {
                _items.Add(new Item { chapter = true, title = "Race cup", text = "Stop at the two flags and press RACE" });
                foreach (var c in RaceCup.All) Medal(c);
            }
            if (Save.Done(MissionMurgi.Id))
            {
                _items.Add(new Item { chapter = true, title = "Hens on the run", text = "Dada's basket stands before the tall house" });
                Medal(MissionMurgi.Hunt);
            }
            _items.Add(new Item { chapter = true, title = "Sapuwa's life in numbers", text = "Everything counts" });
            void Medal(Contest c) => _items.Add(new Item { title = Missions.Find(c.id).title, text = (c.Best > 0 ? "Best time " + Objective.Time_(c.Best) + "    " : "") + "Gold: " + Objective.Time_(c.gold), right = Contest.Medals[c.Had] });
            void Number(string title, string what, string unit = "") { int n = Save.Tally(what); if (n > 0) _items.Add(new Item { title = title, right = n + unit }); }
            int done = 0, all = 0;
            foreach (var m in d.missions) if (!m.game) { all++; if (Save.Done(m.id)) done++; }
            _items.Add(new Item { title = "Missions finished", right = $"{done} / {all}", part = done / (float)all });
            Number("Missions played again", "again");
            Number("Missions with the bonus", "bonus");
            Number("Ludo games won", "ludo_won");
            Number("Dada's riddles solved", "paheli");
            Number("Chai", "chai"); Number("Sweet paan", "paan");
            Number("Talks with Sheru", "talk_sheru");
            Number("Sprinted", "sprint", " m"); Number("Driven", "drive", " m");
            Number("Horn", "horn"); Number("Bumps", "crash");
        }

        void Proud(GameData d)
        {
            int got = 0;
            foreach (var f in d.feats) if (Feats.Has(f.id)) got++;
            _items.Add(new Item { chapter = true, title = $"{got} of {d.feats.Length}", text = "Every one brings money, only once" });
            for (int round = 0; round < 2; round++)                   // what is still open comes first
                foreach (var f in d.feats)
                {
                    bool has = Feats.Has(f.id);
                    if (has != (round == 1)) continue;
                    int now = Feats.Now(f);
                    _items.Add(new Item { title = f.title, text = f.text, right = has ? "DONE" : f.need > 1 ? $"{now} / {f.need}  ·  ₹{f.money}" : $"₹{f.money}", part = !has && f.need > 1 ? now / (float)f.need : -1f });
                }
        }

        // --- on the screen --------------------------------------------------------------------------

        public void Open(Vector2 canvas)
        {
            _canvas = canvas;
            _held = -1; _inList = _onClose = false;
            _all.Show(true);
            Go(0);
        }

        void Go(int tab) { Tab = tab; _scroll = 0f; Fill(); Fit(_canvas); }

        public void Close()
        {
            if (!Shown) return;
            _all.Show(false);
            Closed?.Invoke();
        }

        public void Fit(Vector2 canvas)
        {
            if (!Shown) return;
            _canvas = canvas;
            Ui.Place(_panel, Panel);
            Rect p = Panel, w = Window;
            Vector2 zero = p.position;
            for (int i = 0; i < 3; i++)
            {
                Rect t = TabAt(i);
                Ui.Place(_tabs[i], t.x - zero.x, t.y - zero.y, t.width, t.height);
                _tabs[i].style.fontSize = 32;
                _tabs[i].style.color = i == Tab ? Ui.Accent : Ui.Dim;
            }
            Ui.Place(_underline, TabAt(Tab).x - zero.x + 40f, Head - 24f, TabWide - 80f, 3f);
            Rect c = CloseAt;
            Ui.Place(_close, c.x - zero.x, c.y - zero.y, c.width, c.height);
            _close.style.fontSize = 32;
            Ui.Place(_window, w.x - zero.x, w.y - zero.y, w.width, w.height);
            float big = Ui.Px(36), small = Ui.Px(27), y = 0f;
            while (_rows.Count < _items.Count) _rows.Add(NewRow());
            for (int i = 0; i < _rows.Count; i++)
            {
                var r = _rows[i];
                r.box.Show(i < _items.Count);
                if (i >= _items.Count) continue;
                var t = _items[i];
                bool text = !string.IsNullOrEmpty(t.text);
                float room = w.width - (t.button != null || t.right != null ? 300f : 60f);
                // long tales take two lines
                int lines = !text ? 0 : Mathf.Clamp(Mathf.CeilToInt(Ui.Width(t.text, small) / room), 1, 2);
                t.high = (t.chapter ? 30f : 22f) + big * 1.2f + lines * small * 1.25f + 14f + (t.part >= 0f ? 16f : 0f);
                if (t.button != null) t.high = Mathf.Max(t.high, 92f);
                t.y = y;
                Ui.Place(r.box, 0, y, w.width, t.high);
                r.box.style.backgroundColor = t.chapter ? Color.clear : Ui.Light(0.07f);
                float top = t.chapter ? 24f : 14f;
                r.title.Set(t.title); r.title.style.fontSize = t.chapter ? Ui.Px(40) : big;
                r.title.style.color = t.dim ? Ui.Dim : t.chapter ? Ui.Accent : Ui.White;
                Ui.Place(r.title, 24, top, room, big * 1.2f);
                r.text.Show(text);
                if (text)
                {
                    r.text.Set(t.text); r.text.style.fontSize = small;
                    Ui.Place(r.text, 24, top + big * 1.2f, room, lines * small * 1.25f + 4f);
                }
                r.right.Show(t.right != null && t.button == null);
                if (t.right != null) { r.right.Set(t.right); r.right.style.fontSize = Ui.Px(31); r.right.style.color = t.right == "DONE" ? Ui.Dim : Ui.Accent; Ui.Place(r.right, w.width - 324f, 0, 300, t.high); }
                r.bar.Show(t.part >= 0f);
                if (t.part >= 0f) { Ui.Place(r.bar, 24, t.high - 16f, room, 5f); Ui.Place(r.full, 0, 0, room * Mathf.Clamp01(t.part), 5f); }
                r.button.Show(t.button != null);
                if (t.button != null) { r.button.Set(t.button); r.button.style.fontSize = 30; Ui.Place(r.button, w.width - 236f, t.high / 2f - 34f, 216f, 68f); }
                y += t.high + Gap;
            }
            _long = y;
            Scroll(_scroll);
            Paint();
        }

        Row NewRow()
        {
            var r = new Row { box = Ui.Panel(_list, Color.clear, 10f) };
            r.title = Ui.Write(r.box, Ui.White);
            r.text = Ui.Write(r.box, Ui.Dim, false, TextAnchor.UpperLeft);
            r.text.style.whiteSpace = WhiteSpace.Normal;
            r.right = Ui.Write(r.box, Ui.Accent, false, TextAnchor.MiddleRight);
            r.bar = Ui.Panel(r.box, Ui.Line, 2f);
            r.full = Ui.Panel(r.bar, Ui.Accent, 2f);
            r.button = Ui.Write(r.box, Ui.White, true, TextAnchor.MiddleCenter);
            Ui.Round(r.button, 12f);
            return r;
        }

        void Paint()
        {
            _close.style.backgroundColor = Ui.Accent.With(_onClose ? 0.75f : 1f);
            for (int i = 0; i < _items.Count; i++)
                if (_items[i].button != null) { _rows[i].button.style.backgroundColor = i == _held ? new Color(1, 1, 1, 0.86f) : Ui.Light(0.16f); _rows[i].button.style.color = i == _held ? Ui.Ink : Ui.White; }
        }

        void Scroll(float to)
        {
            _scroll = Mathf.Clamp(to, 0f, Mathf.Max(_long - Window.height, 0f));
            _list.style.translate = new Translate(0, -_scroll);
        }

        // --- fingers --------------------------------------------------------------------------------

        public void Press(Vector2 at)
        {
            _from = at; _was = _scroll; _drags = false; _held = -1;
            _onClose = CloseAt.Contains(at);
            _inList = Window.Contains(at);
            for (int i = 0; i < 3; i++) if (TabAt(i).Contains(at)) { Go(i); return; }
            if (_inList) for (int i = 0; i < _items.Count; i++) if (_items[i].button != null && ButtonAt(i).Contains(at)) _held = i;
            Paint();
        }

        public void Drag(Vector2 at)
        {
            if (!_inList) return;
            if (!_drags && Mathf.Abs(at.y - _from.y) > 18f) { _drags = true; _held = -1; Paint(); }
            if (_drags) Scroll(_was + _from.y - at.y);
        }

        public void Lift(Vector2 at)
        {
            int i = _held;
            bool close = _onClose && CloseAt.Contains(at);
            _held = -1; _onClose = _inList = false;
            Paint();
            if (close) { Close(); return; }
            if (i < 0 || !ButtonAt(i).Contains(at)) return;
            _items[i].press();
            if (Shown) { Fill(); Fit(_canvas); }
        }

        /// wheel or right stick
        public void Tick(float by) { if (Shown && by != 0f) Scroll(_scroll + by); }
    }
}
