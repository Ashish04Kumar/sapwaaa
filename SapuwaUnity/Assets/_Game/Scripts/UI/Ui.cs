using UnityEngine;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;

namespace Sapuwa
{
    /// <summary>
    /// The one look of everything on the screen: quiet dark glass, white writing, one warm colour used sparingly.
    /// Lengths are pixels of a canvas 1080 high, whatever the phone has.
    /// </summary>
    public static class Ui
    {
        public static readonly Color Accent = new(1f, 0.80f, 0.36f), White = new(1, 1, 1, 0.96f), Dim = new(1, 1, 1, 0.66f);
        public static readonly Color Line = Light(0.13f), Glass = Dark(0.46f), Ink = new(0.06f, 0.07f, 0.06f), Bad = new(1f, 0.45f, 0.36f);
        public static FontAsset Font;             // set by the Hud
        public const float Spaced = 2f;           // between capitals

        // The project blends in linear light. These give a thin layer the strength it has in the design.
        public static Color Dark(float a) => new(0.03f, 0.045f, 0.04f, 1f - Mathf.Pow(1f - a, 2.2f));
        public static Color Light(float a) => new(1, 1, 1, Mathf.Pow(a, 1.35f));
        public static Color With(this Color c, float a) => new(c.r, c.g, c.b, a);

        /// a size of writing, as large as the player wants it
        public static float Px(float n) => Mathf.Round(n * ControlsLayout.Text);

        public static float[] Advances;           // of the characters from space to ~, then the rupee sign; parts of the size
        public static float Width(string s, float size, bool caps = false)
        {
            float w = 0f;
            foreach (char c in s)
            {
                int i = c == '₹' ? Advances.Length - 1 : c - ' ';
                w += (i >= 0 && i < Advances.Length ? Advances[i] : 0.6f) * size + (caps ? Spaced : 0f);
            }
            return w;
        }

        public static T Add<T>(VisualElement parent, T e) where T : VisualElement
        {
            e.pickingMode = PickingMode.Ignore;                       // fingers are handled in one place, the Hud
            e.style.position = Position.Absolute;
            parent.Add(e);
            return e;
        }

        /// covers all of its parent
        public static T Layer<T>(VisualElement parent, T e) where T : VisualElement
        {
            Add(parent, e);
            e.style.left = e.style.top = e.style.right = e.style.bottom = 0;
            return e;
        }

        public static VisualElement Panel(VisualElement parent, Color c, float round = 12f)
        {
            var e = Add(parent, new VisualElement());
            e.style.backgroundColor = c;
            Round(e, round);
            return e;
        }

        public static void Round(VisualElement e, float r) =>
            e.style.borderTopLeftRadius = e.style.borderTopRightRadius = e.style.borderBottomLeftRadius = e.style.borderBottomRightRadius = r;

        public static void Border(VisualElement e, float w, Color c)
        {
            e.style.borderLeftWidth = e.style.borderRightWidth = e.style.borderTopWidth = e.style.borderBottomWidth = w;
            e.style.borderLeftColor = e.style.borderRightColor = e.style.borderTopColor = e.style.borderBottomColor = c;
        }

        public static void Place(VisualElement e, float x, float y, float w, float h)
        {
            e.style.left = x; e.style.top = y; e.style.width = w; e.style.height = h;
        }

        public static void Place(VisualElement e, Rect r) => Place(e, r.x, r.y, r.width, r.height);

        public static void Circle(VisualElement e, Vector2 c, float r) { Place(e, c.x - r, c.y - r, r * 2f, r * 2f); Round(e, r); }

        /// one line of writing in a box of its own; the middle of the line is at half the height
        public static Label Write(VisualElement parent, Color c, bool caps = false, TextAnchor align = TextAnchor.MiddleLeft)
        {
            var l = Add(parent, new Label());
            var s = l.style;
            s.unityFontDefinition = FontDefinition.FromSDFFont(Font);
            s.color = c;
            s.unityTextAlign = align;
            s.letterSpacing = caps ? Spaced : 0f;
            s.whiteSpace = WhiteSpace.NoWrap;
            s.marginLeft = s.marginRight = s.marginTop = s.marginBottom = 0;
            s.paddingLeft = s.paddingRight = s.paddingTop = s.paddingBottom = 0;
            return l;
        }

        /// for writing without a panel behind it, readable on a bright sky too
        public static Label Shaded(this Label l)
        {
            l.style.textShadow = new TextShadow { offset = new Vector2(0, 1), blurRadius = 5, color = new Color(0, 0, 0, 0.55f) };
            return l;
        }

        public static void Show(this VisualElement e, bool on)
        {
            var d = on ? DisplayStyle.Flex : DisplayStyle.None;
            if (e.style.display != d) e.style.display = d;
        }

        public static bool Shown(this VisualElement e) => e.style.display != DisplayStyle.None;
        public static void Set(this Label l, string s) { if (l.text != s) l.text = s; }
    }

    /// <summary>A round button with a word.</summary>
    public class RoundButton : VisualElement
    {
        public readonly Ctl id;
        readonly Label _word;
        string _text = "";
        bool _held;
        float _in = 1f;
        public event System.Action Pressed;

        public RoundButton(VisualElement parent, Ctl id, string text = "")
        {
            this.id = id;
            Ui.Add(parent, this);
            usageHints = UsageHints.DynamicTransform;
            _word = Ui.Write(this, Ui.White, true, TextAnchor.MiddleCenter).Shaded();
            _word.style.left = _word.style.right = _word.style.top = _word.style.bottom = 0;
            Text = text;
            Paint();
        }

        public string Text { get => _text; set { _text = value; Fit(); } }
        public float Wide { get; private set; }
        public Vector2 Centre { get; private set; }
        /// used by the controls screen, which shows it as an example
        public Color Edge { set => Ui.Border(this, 3f, value); }

        public void Fit()
        {
            Wide = ControlsLayout.Wide(id);
            Centre = ControlsLayout.Centre(id);
            Ui.Circle(this, Centre, Wide / 2f - 2f);
            float n = Ui.Px(Mathf.Min(40f, 40f * Wide / 170f)), room = Wide * 0.76f, w = Ui.Width(_text, n, true);
            if (w > room) n = Mathf.Floor(n * room / w);
            _word.style.fontSize = n;
            _word.Set(_text);
        }

        public void Appear(bool on)
        {
            if (on == this.Shown()) return;
            this.Show(on);
            Held = false;
            _in = on ? 0f : 1f;
            if (on) Tick(0f);
        }

        /// grows in softly
        public void Tick(float dt, float pulse = 0f)
        {
            if (_in >= 1f && pulse == 0f) return;
            _in = Mathf.Min(_in + dt / 0.16f, 1f);
            float k = Mathf.Sin(_in * Mathf.PI / 2f), s = Mathf.Lerp(0.8f, 1f, k) + pulse;
            style.scale = new Scale(new Vector3(s, s, 1f));
            style.opacity = k;
        }

        public bool Held { get => _held; set { if (_held == value) return; _held = value; Paint(); } }

        void Paint()
        {
            style.backgroundColor = _held ? new Color(1, 1, 1, 0.86f) : Ui.Dark(0.36f);
            Ui.Border(this, 3f, Ui.Light(0.62f));
            _word.style.color = _held ? Ui.Ink : Ui.White;
        }

        public bool Hit(Vector2 at) => this.Shown() && Vector2.Distance(at, Centre) < Wide / 2f + 6f;
        public void Press() { Held = true; Pressed?.Invoke(); }
    }
}
