using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace Sapuwa.EditorTools
{
    /// <summary>
    /// Hears and sees one line without starting the game, and changes its looks, gesture, words and mouth. Everything is
    /// written back into Data/dialogue and Data/performance, by the id of the line.
    /// </summary>
    public class PerformanceWindow : EditorWindow
    {
        static readonly string[] Looks = { "neutral", "grin", "smug", "shocked", "angry", "sad", "scared", "laugh", "peer" };
        static readonly string[] Everybody = { "Everybody", Hero.Name, Sheru.Name, Keeper.Name, PerformanceStage.Bull };
        static readonly Color Dark = new(0.13f, 0.13f, 0.15f), Voice = new(0.36f, 0.42f, 0.52f), Jaw = new(1f, 0.72f, 0.22f), Wide = new(0.35f, 0.8f, 0.55f), Narrow = new(0.85f, 0.45f, 0.75f), Now = new(1f, 0.35f, 0.3f);

        GameData _data;
        PerformanceStage _stage;
        PerformanceEdit _edit;
        readonly Dictionary<string, float[]> _loud = new();      // reading a sound takes a moment, so once each
        string _search = "", _shows = "";
        string[] _gestures = Array.Empty<string>();
        int _who, _word = -1;
        float _t, _pace = 1f;
        bool _plays, _again;
        double _then;
        Vector2 _list;

        [MenuItem("Sapuwa/9 Performance preview")]
        public static PerformanceWindow Open()
        {
            var w = GetWindow<PerformanceWindow>("Performance");
            w.minSize = new Vector2(980, 620);
            return w;
        }

        void OnEnable()
        {
            _data = AssetDatabase.LoadAssetAtPath<GameData>(DataBuilder.Out);
            EditorApplication.update += Tick;
        }

        void OnDisable()
        {
            EditorApplication.update -= Tick;
            EditorSound.Stop();
            _stage?.Dispose();
            _stage = null;
        }

        // --- playing --------------------------------------------------------------------------------

        void Tick()
        {
            if (!_plays || _edit == null) return;
            double now = EditorApplication.timeSinceStartup;
            _t += (float)(now - _then) * _pace;
            _then = now;
            if (_t > _edit.Track.seconds + 0.4f) { if (_again) Play(); else { _plays = false; _t = 0f; } }
            Repaint();
        }

        public void Play(float from = 0f)
        {
            _t = from;
            _then = EditorApplication.timeSinceStartup;
            _plays = true;
            var c = _edit.line.voice ? _edit.line.voice : _edit.line.sound;
            EditorSound.Stop();
            if (Mathf.Approximately(_pace, 1f)) EditorSound.Play(c, from);      // slowed down only the picture can be seen
        }

        void Stop() { _plays = false; EditorSound.Stop(); }

        public void Choose(string id)
        {
            if (_edit is { Changed: true } && !EditorUtility.DisplayDialog("Performance", $"{_edit.line.id} was changed and not saved. Forget the changes?", "Forget", "Stay")) return;
            Stop();
            _t = 0f; _word = -1;
            var line = _data.lines.First(l => l.id == id);
            if (_stage == null || _stage.who != line.who)
            {
                _stage?.Dispose();
                _stage = new PerformanceStage(line.who);
                _gestures = _stage.Clips.Prepend("(none)").ToArray();
            }
            if (line.voice && !_loud.ContainsKey(id)) _loud[id] = VoiceFitter.Loudness(line.voice);
            _edit = new PerformanceEdit(line) { loud = line.voice ? _loud[id] : Array.Empty<float>() };
            Repaint();
        }

        // --- the window -----------------------------------------------------------------------------

        void OnGUI()
        {
            if (!_data) { EditorGUILayout.HelpBox("No GameData yet: run Sapuwa/7 Words, voices, missions.", MessageType.Info); return; }
            const float Side = 290f, Low = 230f;
            List(new Rect(0, 0, Side, position.height));
            var right = new Rect(Side + 8, 6, position.width - Side - 16, position.height - 12);
            if (_edit == null) { GUI.Label(right, "Choose a line on the left."); return; }
            var top = new Rect(right.x, right.y, right.width, right.height - Low - 8);
            float w = Mathf.Min(top.height, top.width * 0.5f);
            Picture(new Rect(top.x, top.y, w, top.height));
            GUILayout.BeginArea(new Rect(top.x + w + 12, top.y, top.width - w - 12, top.height));
            Settings();
            GUILayout.EndArea();
            Timeline(new Rect(right.x, right.yMax - Low, right.width, Low));
            Keys();
        }

        void Keys()
        {
            var e = Event.current;
            if (e.type != EventType.KeyDown || EditorGUIUtility.editingTextField) return;
            if (e.keyCode == KeyCode.Space) { if (_plays) Stop(); else Play(); e.Use(); }
            else if (e.keyCode is KeyCode.DownArrow or KeyCode.UpArrow)
            {
                var all = Shown();
                int i = all.FindIndex(l => l.id == _edit.line.id) + (e.keyCode == KeyCode.DownArrow ? 1 : -1);
                if (i >= 0 && i < all.Count) Choose(all[i].id);
                e.Use();
            }
        }

        List<DialogueLine> Shown() => _data.lines.Where(l => (_who == 0 || l.who == Everybody[_who])
            && (_search == "" || l.id.IndexOf(_search, StringComparison.OrdinalIgnoreCase) >= 0 || l.text.IndexOf(_search, StringComparison.OrdinalIgnoreCase) >= 0)).ToList();

        void List(Rect at)
        {
            GUILayout.BeginArea(at, EditorStyles.helpBox);
            _search = EditorGUILayout.TextField(_search, EditorStyles.toolbarSearchField);
            _who = EditorGUILayout.Popup(_who, Everybody);
            var all = Shown();
            const float High = 34f;
            _list = GUILayout.BeginScrollView(_list);
            var area = GUILayoutUtility.GetRect(at.width - 30, all.Count * High);
            int first = Mathf.Max(0, (int)(_list.y / High)), last = Mathf.Min(all.Count, first + (int)(at.height / High) + 2);
            for (int i = first; i < last; i++)
            {
                var l = all[i];
                var r = new Rect(area.x, area.y + i * High, area.width, High - 2);
                if (_edit?.line.id == l.id) EditorGUI.DrawRect(r, new Color(0.25f, 0.45f, 0.75f, 0.6f));
                string voice = l.custom ? "final" : l.voice ? "temporary" : l.sound ? "sound" : "MISSING";
                GUI.Label(new Rect(r.x + 4, r.y, r.width - 8, 17), $"{l.id}   {voice}{(_edit?.line.id == l.id && _edit.Changed ? "   *" : "")}", EditorStyles.miniBoldLabel);
                GUI.Label(new Rect(r.x + 4, r.y + 14, r.width - 8, 17), l.text, EditorStyles.miniLabel);
                if (GUI.Button(r, GUIContent.none, GUIStyle.none)) Choose(l.id);
            }
            GUILayout.EndScrollView();
            GUILayout.Label($"{all.Count} lines, {all.Count(l => l.custom)} with their final voice", EditorStyles.centeredGreyMiniLabel);
            GUILayout.EndArea();
        }

        void Picture(Rect at)
        {
            if (Event.current.type != EventType.Repaint) return;
            _stage.Pose(_edit, _t);
            GUI.DrawTexture(at, _stage.Picture(at), ScaleMode.ScaleToFit, false);
        }

        void Settings()
        {
            var e = _edit;
            GUILayout.Label($"{e.line.id}  ·  {e.line.who}", EditorStyles.boldLabel);
            GUILayout.Label(e.line.text, EditorStyles.wordWrappedLabel);
            GUILayout.Label(e.line.say, EditorStyles.wordWrappedMiniLabel);
            GUILayout.Space(4);
            using (new GUILayout.HorizontalScope())
            {
                if (GUILayout.Button(_plays ? "Stop" : "Play  (space)", GUILayout.Height(26))) { if (_plays) Stop(); else Play(); }
                _again = GUILayout.Toggle(_again, "again and again", GUILayout.Width(110));
                _pace = GUILayout.Toolbar(_pace > 0.9f ? 0 : _pace > 0.4f ? 1 : 2, new[] { "1×", "½×", "¼×" }, GUILayout.Width(110)) switch { 0 => 1f, 1 => 0.5f, _ => 0.25f };
            }
            GUILayout.Space(6);
            int g = Mathf.Max(0, Array.IndexOf(_gestures, e.gesture)), to = EditorGUILayout.Popup("Gesture", g, _gestures);
            if (to != g) { e.gesture = to == 0 ? "" : _gestures[to]; e.Touch(); }
            if (!e.Speaks) { EditorGUILayout.HelpBox("A sound, not words: there is no mouth to set.", MessageType.None); Buttons(); return; }

            GUILayout.Label("Looks, each from a word on", EditorStyles.boldLabel);
            string[] words = e.Words.Select((w, i) => $"{i + 1}  {w}").ToArray();
            for (int i = 0; i < e.looks.Count; i++)
                using (new GUILayout.HorizontalScope())
                {
                    var c = e.looks[i];
                    EditorGUI.BeginChangeCheck();
                    c.look = Looks[EditorGUILayout.Popup(Mathf.Max(0, Array.IndexOf(Looks, c.look)), Looks, GUILayout.Width(90))];
                    c.word = EditorGUILayout.Popup(Mathf.Min(c.word, words.Length - 1), words);
                    if (EditorGUI.EndChangeCheck()) { e.looks[i] = c; e.Touch(); GUIUtility.ExitGUI(); }
                    if (GUILayout.Button("−", GUILayout.Width(24))) { e.looks.RemoveAt(i); e.Touch(); GUIUtility.ExitGUI(); }
                }
            if (GUILayout.Button("+ look at the red line", GUILayout.Width(170))) { e.looks.Add(new LookCue { look = "grin", word = Mathf.Max(0, Array.FindLastIndex(e.Track.words, w => w <= _t)) }); e.Touch(); }

            GUILayout.Space(6);
            GUILayout.Label("Mouth against the voice", EditorStyles.boldLabel);
            e.Later = EditorGUILayout.Slider("Seconds later", e.Later, -0.4f, 0.4f);
            e.Stretch = EditorGUILayout.Slider("Times as long", e.Stretch, 0.85f, 1.15f);
            e.Wider = EditorGUILayout.Slider("Times as wide", e.Wider, 0.3f, 2f);
            using (new GUILayout.HorizontalScope())
            {
                float f = e.Fits;
                GUILayout.Label($"Fits the voice: {f * 100f:0} %  {(f > 0.4f ? "good" : f > 0.25f ? "so-so" : "look at it")}");
                if (GUILayout.Button("Align", GUILayout.Width(80))) e.Align();
            }
            Buttons();
        }

        void Buttons()
        {
            GUILayout.FlexibleSpace();
            using (new EditorGUI.DisabledScope(!_edit.Changed))
            using (new GUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Save", GUILayout.Height(26))) { _edit.Save(_data); Debug.Log($"DATA {_edit.line.id} saved from the performance preview"); }
                if (GUILayout.Button("Back to the file", GUILayout.Height(26))) _edit.Back();
            }
        }

        // --- the timeline ---------------------------------------------------------------------------

        void Timeline(Rect at)
        {
            EditorGUI.DrawRect(at, Dark);
            var e = _edit;
            float long_ = Mathf.Max(e.Track.seconds, 0.1f);
            var r = new Rect(at.x + 10, at.y + 44, at.width - 20, at.height - 66);
            float X(float s) => r.x + Mathf.Clamp01(s / long_) * r.width;
            float Y(float v) => r.yMax - Mathf.Clamp01(v) * r.height;
            var ev = Event.current;

            if (ev.type == EventType.Repaint)
            {
                for (int i = 0; i < e.loud.Length; i++)
                {
                    float x = X(i / 50f), h = e.loud[i] * r.height;
                    EditorGUI.DrawRect(new Rect(x, r.yMax - h, Mathf.Max(1f, r.width / long_ / 50f), h), Voice);
                }
                if (e.Speaks)
                {
                    Curve(e.Track.narrow, Narrow, 1.5f); Curve(e.Track.wide, Wide, 1.5f); Curve(e.Track.jaw, Jaw, 3f);
                    for (int i = 0; i < e.Track.words.Length; i++)
                    {
                        float x = X(e.Track.words[i]);
                        EditorGUI.DrawRect(new Rect(x, at.y + 22, 1, at.height - 40), new Color(1, 1, 1, i == _word ? 0.9f : 0.3f));
                        GUI.Label(new Rect(x + 2, at.y + 22 + (i % 2) * 11, 120, 16), e.Words[i], EditorStyles.miniLabel);
                    }
                    foreach (var c in e.looks) GUI.Label(new Rect(X(Mathf.Max(0f, PerformanceStage.From(e, c))), at.y + 3, 90, 18), "▼ " + c.look, EditorStyles.miniBoldLabel);
                }
                EditorGUI.DrawRect(new Rect(X(_t), at.y, 2, at.height), Now);
                var s = new GUIStyle(EditorStyles.miniLabel);
                float at_ = r.x;
                foreach (var (n, c) in new[] { ("voice", Voice), ("jaw", Jaw), ("wide", Wide), ("narrow", Narrow) }) { s.normal.textColor = c; GUI.Label(new Rect(at_, at.yMax - 19, 60, 16), n, s); at_ += 56; }
                GUI.Label(new Rect(at_ + 10, at.yMax - 19, 420, 16), "drag a word to its sound; click elsewhere to look at that moment", EditorStyles.miniLabel);
                GUI.Label(new Rect(at.xMax - 110, at.yMax - 19, 100, 16), $"{_t:0.00} / {long_:0.00} s", EditorStyles.miniLabel);
            }

            float s0 = (ev.mousePosition.x - r.x) / r.width * long_;
            if (ev.type == EventType.MouseDown && at.Contains(ev.mousePosition))
            {
                _word = e.Speaks ? Array.FindIndex(e.Track.words, w => Mathf.Abs(X(w) - ev.mousePosition.x) < 5f) : -1;
                GUIUtility.hotControl = GUIUtility.GetControlID(FocusType.Passive);
                if (_word < 0) { Stop(); _t = Mathf.Clamp(s0, 0f, long_); }
                ev.Use();
            }
            else if (ev.type == EventType.MouseDrag && GUIUtility.hotControl != 0 && at.Contains(ev.mousePosition))
            {
                if (_word >= 0) e.MoveWord(_word, s0); else _t = Mathf.Clamp(s0, 0f, long_);
                ev.Use();
            }
            else if (ev.type == EventType.MouseUp && GUIUtility.hotControl != 0) { GUIUtility.hotControl = 0; _word = -1; ev.Use(); }

            void Curve(float[] v, Color c, float thick)
            {
                var p = new Vector3[v.Length];
                for (int i = 0; i < v.Length; i++) p[i] = new Vector3(X(i / e.Track.fps), Y(v[i]));
                Handles.color = c;
                Handles.DrawAAPolyLine(thick, p);
            }
        }
    }

    /// <summary>Plays a sound in the editor without a scene. Unity has this only for itself, so it is asked by name.</summary>
    public static class EditorSound
    {
        const BindingFlags Any = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        static readonly Type Util = typeof(AudioImporter).Assembly.GetType("UnityEditor.AudioUtil");
        static readonly MethodInfo Start = Util?.GetMethod("PlayPreviewClip", Any, null, new[] { typeof(AudioClip), typeof(int), typeof(bool) }, null), End = Util?.GetMethod("StopAllPreviewClips", Any, null, Type.EmptyTypes, null);
        public static bool Works => Start != null && End != null;

        public static void Play(AudioClip c, float from) { if (Works && c) Start.Invoke(null, new object[] { c, (int)(from * c.frequency), false }); }
        public static void Stop() { if (Works) End.Invoke(null, null); }
    }
}
