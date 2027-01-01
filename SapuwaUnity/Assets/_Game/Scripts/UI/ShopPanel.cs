using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Sapuwa
{
    /// <summary>The price list of a shop: what it is, what it does, what it costs. A tap on a row buys.</summary>
    public class ShopPanel
    {
        const float High = 104f, Wide = 580f;

        class Row { public VisualElement box, line; public Label name, hint, price; }

        public event Action<ShopItem> Buy;
        public event Action Leave;
        /// what stands on the right instead of the price (null = the price), and whether the row is pale
        public Func<ShopItem, (string word, bool pale)> Word;
        public readonly HashSet<string> soldOut = new();
        public readonly RoundButton leave;

        readonly VisualElement _all, _back;
        readonly Label _title;
        readonly List<Row> _rows = new();
        ShopItem[] _items = Array.Empty<ShopItem>();
        bool _busy;
        int _pressed = -1, _refused = -1;
        float _shake;

        public ShopPanel(VisualElement root)
        {
            _all = Ui.Layer(root, new VisualElement());
            _back = Ui.Panel(_all, Ui.Dark(0.66f), 14f);
            _title = Ui.Write(_back, Ui.Accent, true);
            leave = new RoundButton(_all, Ctl.Leave, "LEAVE");
            leave.Pressed += () => Leave?.Invoke();
            _all.Show(false);
        }

        public bool Shown => _all.Shown();
        public int Count => _items.Length;
        public bool Busy { get => _busy; set { _busy = value; Refresh(); } }      // he is drinking or paying: no taps now

        public void Open(ShopDef shop)
        {
            _title.Set(shop.title);
            _items = shop.items;
            while (_rows.Count < _items.Length)
            {
                var r = new Row { box = Ui.Add(_all, new VisualElement()) };
                r.line = Ui.Panel(r.box, Ui.Line, 0f);
                r.name = Ui.Write(r.box, Ui.White);
                r.hint = Ui.Write(r.box, Ui.Dim);
                r.price = Ui.Write(r.box, Ui.Accent, false, TextAnchor.MiddleRight);
                _rows.Add(r);
            }
            for (int i = 0; i < _rows.Count; i++)
            {
                _rows[i].box.Show(i < _items.Length);
                if (i >= _items.Length) continue;
                _rows[i].name.Set(_items[i].name);
            }
            Show(true);
        }

        public void Show(bool on) { _all.Show(on); if (on) Fit(); }

        public Rect RowAt(int i)
        {
            float k = ControlsLayout.Text;
            var e = ControlsLayout.Edge;
            return new Rect(e.xMax - Wide * k, e.y + 104f + (74f + i * High) * k, Wide * k, High * k);
        }

        public void Fit()
        {
            float k = ControlsLayout.Text;
            Rect first = RowAt(0);
            Ui.Place(_back, first.x, first.y - 74f * k, first.width, (74f + High * _items.Length + 8f) * k);
            _title.style.fontSize = Ui.Px(28);
            Ui.Place(_title, 28f * k, 16f * k, first.width, 40f * k);
            for (int i = 0; i < _items.Length; i++)
            {
                var r = _rows[i];
                Ui.Place(r.box, RowAt(i));
                Ui.Place(r.line, 28f * k, 0, (Wide - 56f) * k, 1.5f);
                r.name.style.fontSize = r.price.style.fontSize = Ui.Px(38);
                r.hint.style.fontSize = Ui.Px(26);
                Ui.Place(r.name, 28f * k, 14f * k, 380f * k, 42f * k);
                Ui.Place(r.hint, 28f * k, 58f * k, 400f * k, 30f * k);
                Ui.Place(r.price, (Wide - 178f) * k, 28f * k, 150f * k, 46f * k);
            }
            leave.Fit();
            Refresh();
        }

        /// colours follow the purse
        public void Refresh()
        {
            for (int i = 0; i < _items.Length; i++)
            {
                var r = _rows[i];
                var (word, pale) = Word?.Invoke(_items[i]) ?? (null, false);
                bool gone = pale || soldOut.Contains(_items[i].id), poor = word == null && Save.Money < _items[i].price;
                r.price.Set(word ?? "₹ " + _items[i].price);
                r.hint.Set(gone && !pale ? "Sold out" : _items[i].hint);
                r.name.style.opacity = r.hint.style.opacity = gone || _busy ? 0.45f : 1f;
                r.price.style.opacity = gone || _busy ? 0.4f : 1f;
                r.price.style.color = poor ? Ui.Bad : Ui.Accent;
                r.box.style.backgroundColor = i == _pressed ? Ui.Light(0.10f) : Color.clear;
            }
        }

        public void Refuse() { _shake = 1f; Refresh(); }

        public bool Press(Vector2 at)
        {
            if (leave.Hit(at)) { leave.Press(); return true; }
            if (_busy) return true;
            for (int i = 0; i < _items.Length; i++)
            {
                if (!RowAt(i).Contains(at)) continue;
                if (_refused >= 0 && _refused < _rows.Count) _rows[_refused].price.style.translate = new Translate(0, 0);      // it may still be shaking
                _shake = 0f;
                _pressed = _refused = i;
                Refresh();
                if (!soldOut.Contains(_items[i].id)) Buy?.Invoke(_items[i]);
                return true;
            }
            return false;
        }

        public void Lift() { leave.Held = false; if (_pressed < 0) return; _pressed = -1; Refresh(); }

        public void Tick(float dt)
        {
            if (!Shown || _shake <= 0f) return;
            _shake = Mathf.MoveTowards(_shake, 0f, dt * 2.2f);
            if (_refused >= 0) _rows[_refused].price.style.translate = new Translate(Mathf.Sin(_shake * 40f) * _shake * 12f, 0);
        }
    }
}
