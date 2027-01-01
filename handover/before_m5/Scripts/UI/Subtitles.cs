using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Sapuwa
{
    /// a small picture of somebody's face, made by the editor (Portraits)
    [Serializable] public struct Portrait { public string who; public Texture2D face; }

    /// <summary>Who speaks and what, low in the middle of the screen. Whoever is not in the picture shows his face beside it.</summary>
    public class Subtitles
    {
        const float Face = 118f;
        readonly VisualElement _box, _face;
        readonly Label _who, _words;
        readonly Portrait[] _portraits;
        bool _narrow;
        public bool Shown => _box.Shown();
        public string Words => Shown ? _words.text : "";
        public bool FaceShown => Shown && _face.Shown();

        public Subtitles(VisualElement root, Portrait[] portraits)
        {
            _portraits = portraits;
            _box = Ui.Panel(root, Ui.Glass, 14f);
            var s = _box.style;                   // grows with the words, from its lower edge
            s.left = Length.Percent(50);
            s.translate = new Translate(Length.Percent(-50), 0);
            s.paddingTop = 14; s.paddingBottom = 16;
            s.alignItems = Align.Center;
            _who = Ui.Write(_box, Ui.Accent, true, TextAnchor.MiddleCenter);
            _words = Ui.Write(_box, Ui.White, false, TextAnchor.UpperCenter);
            _who.style.position = _words.style.position = Position.Relative;
            _words.style.whiteSpace = WhiteSpace.Normal;
            _face = Ui.Add(_box, new VisualElement());
            Ui.Round(_face, Face / 2f);
            Ui.Border(_face, 3f, Ui.Accent);
            _box.Show(false);
        }

        /// between the joystick and the buttons while he drives; the face only if the picture does not show it anyway
        public void Say(string who, string text, bool besideControls, bool withFace)
        {
            _narrow = besideControls;
            _box.Show(text.Length > 0);
            if (text.Length == 0) return;
            var face = withFace ? Array.Find(_portraits, p => p.who == who).face : null;
            _face.Show(face);
            if (face) _face.style.backgroundImage = face;
            _who.Set(who.ToUpperInvariant());
            _words.Set(text);
            Fit();
        }

        public void Fit()
        {
            float k = Mathf.Lerp(1f, ControlsLayout.Text, 0.5f), face = Face * k;
            bool with = _face.Shown();
            _who.style.fontSize = Ui.Px(24);
            _words.style.fontSize = Ui.Px(38);
            _box.style.paddingLeft = with ? face * 0.62f + 26f : 42f;
            _box.style.paddingRight = 42;
            _box.style.minHeight = with ? face * 0.86f : 0f;
            _box.style.marginLeft = _narrow ? -45 : 0;
            _words.style.maxWidth = (_narrow ? 940 : 1180) - (with ? face * 0.6f : 0f);
            _box.style.bottom = 1080f - ControlsLayout.Edge.yMax + 10f;
            _face.style.width = _face.style.height = face;
            Ui.Round(_face, face / 2f);
            _face.style.left = -face * 0.42f;
            _face.style.top = Length.Percent(50);
            _face.style.marginTop = -face / 2f;
        }
    }
}
