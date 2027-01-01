using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Sapuwa
{
    /// <summary>What the screen shows during Ludo: whose turn it is and what to do, how many pieces are home, ROLL and LEAVE.</summary>
    public class LudoPanel
    {
        static readonly Color[] Inks = { new(0.20f, 0.70f, 0.32f), new(0.24f, 0.48f, 0.95f) };
        static readonly string[] Names = { "YOU", "BHOLU" };

        public event Action Roll, Leave;
        public event Action<Vector2> Tapped;      // somewhere on the free part of the screen

        public readonly RoundButton roll, leave;
        readonly VisualElement _all, _top, _stripe, _score;
        readonly Label _head, _hint;
        readonly Label[] _names = new Label[2];
        readonly VisualElement[,] _dots = new VisualElement[2, 2];
        readonly int[] _home = new int[2];
        int _turn;
        float _t;

        public LudoPanel(VisualElement root)
        {
            _all = Ui.Layer(root, new VisualElement());
            _top = Ui.Panel(_all, Ui.Glass);
            _stripe = Ui.Panel(_top, Inks[0], 0f);
            _head = Ui.Write(_top, Ui.White, true);
            _hint = Ui.Write(_top, Ui.Dim);
            _score = Ui.Panel(_all, Ui.Glass);
            for (int p = 0; p < 2; p++)
            {
                _names[p] = Ui.Write(_score, Ui.White, true);
                _names[p].text = Names[p];
                for (int k = 0; k < 2; k++) _dots[p, k] = Ui.Add(_score, new VisualElement());
            }
            roll = new RoundButton(_all, Ctl.Roll, "ROLL");
            leave = new RoundButton(_all, Ctl.Leave, "LEAVE");
            roll.Pressed += () => Roll?.Invoke();
            leave.Pressed += () => Leave?.Invoke();
            roll.Show(false);
            _all.Show(false);
        }

        public bool Shown => _all.Shown();
        public bool RollShown => Shown && roll.Shown();
        public string Head => _head.text;

        public void Show(bool on) { _all.Show(on); if (on) Fit(); }
        public void CanRoll(bool on) => roll.Appear(on);
        public void Tap(Vector2 at) => Tapped?.Invoke(at);

        public void Say(int turn, string head, string hint = "")
        {
            _turn = turn;
            _head.Set(head);
            _hint.Set(hint);
            Fit();
        }

        public void Home(int player, int n) { _home[player] = n; Fit(); }

        public void Fit()
        {
            var at = ControlsLayout.Edge.position;
            float k = ControlsLayout.Text, n = Ui.Px(38), small = Ui.Px(27), h = n + small + 40f;
            float w = Mathf.Max(Ui.Width(_head.text, n, true), Ui.Width(_hint.text, small)) + 54f;
            Ui.Place(_top, at.x, at.y, Mathf.Max(w, 330f * k), h);
            Ui.Place(_stripe, 14, 18, 4, h - 36f);
            _stripe.style.backgroundColor = Color.Lerp(Inks[_turn], Color.white, 0.25f);
            _head.style.fontSize = n; _hint.style.fontSize = small;
            Ui.Place(_head, 32, 14, w, n);
            Ui.Place(_hint, 32, 20 + n, w, small);
            float line = small * 1.55f;
            Ui.Place(_score, at.x, at.y + h + 14f, 250f * k, line * 2f + 20f);
            for (int p = 0; p < 2; p++)
            {
                float y = 10f + line * (p + 0.5f);
                _names[p].style.fontSize = small;
                _names[p].style.color = p == _turn ? Ui.White : Ui.Dim;
                Ui.Place(_names[p], 32, y - small / 2f, 120f * k, small);
                for (int i = 0; i < 2; i++)
                {
                    var d = _dots[p, i];
                    Ui.Circle(d, new Vector2((160f + i * 40f) * k, y), 12f * k);
                    d.style.backgroundColor = i < _home[p] ? Color.Lerp(Inks[p], Color.white, 0.15f) : new Color(1, 1, 1, 0.02f);
                    Ui.Border(d, 2f, Color.Lerp(Inks[p], Color.white, 0.35f));
                }
            }
            roll.Fit(); leave.Fit();
        }

        public void Tick(float dt)
        {
            if (!Shown) return;
            _t += dt;
            roll.Tick(dt, 0.02f * Mathf.Sin(_t * 4f));
            if (RollShown && Steering.UsePressed) Roll?.Invoke();
        }
    }
}
