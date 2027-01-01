using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

namespace Sapuwa.EditorTools
{
    /// <summary>
    /// One line while somebody works on it in the performance preview: its looks, gesture, words and mouth, and how to write
    /// them back. No window in here, so the tests can use it too.
    /// </summary>
    public class PerformanceEdit
    {
        public const string Data = "Assets/_Game/Data/";
        const int PerSecond = 50;                                // steps of VoiceFitter.Loudness

        public readonly DialogueLine line;
        public string gesture;
        public List<LookCue> looks;
        public float[] loud = Array.Empty<float>();              // how loud the voice is, see VoiceFitter
        public bool Changed { get; private set; }

        /// the mouth against the voice: seconds later, times as long, times as wide open
        public float Later { get => _later; set => Set(ref _later, value); }
        public float Stretch { get => _stretch; set => Set(ref _stretch, value); }
        public float Wider { get => _wider; set => Set(ref _wider, value); }
        public PerformanceTrack Track { get; private set; }

        readonly string _data;
        PerformanceTrack _from;                                  // what the file says; the three numbers above are laid over it
        float _later, _stretch = 1f, _wider = 1f;

        public PerformanceEdit(DialogueLine l, string data = Data)
        {
            line = l;
            _data = data;
            Back();
        }

        public bool Speaks => line.track.Valid;
        public string[] Words => line.text.Split(' ');

        /// forgets what was not saved
        public void Back()
        {
            gesture = line.gesture;
            looks = line.looks.ToList();
            _from = Copy(line.track);
            _later = 0f; _stretch = _wider = 1f;
            Changed = false;
            Lay();
        }

        public void Touch() { looks = looks.OrderBy(c => c.word).ToList(); Changed = true; }

        void Set(ref float what, float to) { if (Mathf.Approximately(what, to)) return; what = to; Changed = true; Lay(); }

        static PerformanceTrack Copy(PerformanceTrack t) => new()
        {
            seconds = t.seconds, fps = t.fps, words = t.words?.ToArray(), jaw = t.jaw?.ToArray(), wide = t.wide?.ToArray(), narrow = t.narrow?.ToArray(),
        };

        void Lay()
        {
            Track = Copy(_from);
            if (!_from.Valid) return;
            for (int i = 0; i < Track.jaw.Length; i++)
            {
                float t = (i / _from.fps - _later) / _stretch;
                bool inside = t >= 0f && t <= _from.seconds;
                if (inside) _from.MouthAt(t, out Track.jaw[i], out Track.wide[i], out Track.narrow[i]);
                else Track.jaw[i] = Track.wide[i] = Track.narrow[i] = 0f;
                Track.jaw[i] = Mathf.Clamp01(Track.jaw[i] * _wider);
            }
            for (int i = 0; i < Track.words.Length; i++) Track.words[i] = Mathf.Clamp(_from.words[i] * _stretch + _later, 0f, _from.seconds);
        }

        /// a word begins somewhere else; it stays between its neighbours
        public void MoveWord(int i, float to)
        {
            float a = i > 0 ? Track.words[i - 1] : 0f, b = i < Track.words.Length - 1 ? Track.words[i + 1] : Track.seconds;
            _from.words[i] = (Mathf.Clamp(to, a, b) - _later) / _stretch;
            Changed = true;
            Lay();
        }

        // --- does the mouth fit the voice? -----------------------------------------------------------

        /// -1 to 1: how well "mouth open" and "voice loud" go together. Above about 0.4 it looks right.
        public float Fits => Fit(_later, _stretch);

        float Fit(float later, float stretch)
        {
            if (loud.Length < 2 || !_from.Valid) return 0f;
            double a = 0, b = 0, aa = 0, bb = 0, ab = 0;
            for (int i = 0; i < loud.Length; i++)
            {
                float t = ((float)i / PerSecond - later) / stretch, j = 0f;
                if (t >= 0f && t <= _from.seconds) _from.MouthAt(t, out j, out _, out _);
                a += j; b += loud[i]; aa += j * j; bb += loud[i] * loud[i]; ab += j * loud[i];
            }
            int n = loud.Length;
            double q = Math.Sqrt((aa - a * a / n) * (bb - b * b / n));
            return q > 1e-9 ? (float)((ab - a * b / n) / q) : 0f;
        }

        /// finds where the mouth lies best on the voice
        public void Align()
        {
            float best = Fit(0f, 1f) + 0.02f, later = 0f, stretch = 1f;      // the file is left alone unless something else is clearly better
            for (float s = 0.90f; s < 1.105f; s += 0.02f)
                for (float l = -0.40f; l < 0.405f; l += 0.02f)
                {
                    float f = Fit(l, s) - Mathf.Abs(s - 1f) * 0.2f;
                    if (f > best) { best = f; later = l; stretch = s; }
                }
            Later = Mathf.Abs(later) < 0.005f ? 0f : later;
            Stretch = Mathf.Abs(stretch - 1f) < 0.005f ? 1f : stretch;
        }

        // --- writing --------------------------------------------------------------------------------

        /// the readable files, and the asset the game loads
        public void Save(GameData into)
        {
            if (Speaks)
            {
                string f = $"{_data}performance/{line.id}.json";
                var j = File.Exists(f) ? JObject.Parse(File.ReadAllText(f)) : new JObject();
                JArray A(float[] v) => new(v.Select(x => (object)Math.Round(x, 3)));
                j["seconds"] = Track.seconds; j["fps"] = Track.fps;
                j["words"] = A(Track.words); j["jaw"] = A(Track.jaw); j["wide"] = A(Track.wide); j["narrow"] = A(Track.narrow);
                if (line.custom) j["voice"] = "custom";           // fitted to the own recording, see DataBuilder.KeepFitted
                File.WriteAllText(f, j.ToString(Formatting.None));
            }
            foreach (string f in Directory.GetFiles(_data + "dialogue", "*.json"))
            {
                string was = File.ReadAllText(f);
                var j = JObject.Parse(was);
                if (j["lines"][line.id] is not JObject l) continue;
                l["look"] = new JArray(looks.Select(c => $"{c.look}@{c.word}"));
                if (gesture != "") l["gesture"] = gesture; else l.Remove("gesture");
                if (looks.Count == 0) l.Remove("look");
                string now = Tabs(j) + (was.EndsWith("\n") ? "\n" : "");
                if (now != was) File.WriteAllText(f, now);
                break;
            }
            line.gesture = gesture;
            line.looks = looks.ToArray();
            line.track = Copy(Track);
            if (into) { EditorUtility.SetDirty(into); AssetDatabase.SaveAssetIfDirty(into); }
            Back();
        }

        /// written the way the files already are, so that only what changed is different
        static string Tabs(JObject j)
        {
            var s = new StringWriter { NewLine = "\n" };
            using var w = new JsonTextWriter(s) { Formatting = Formatting.Indented, Indentation = 1, IndentChar = '\t' };
            j.WriteTo(w);
            w.Flush();
            return s.ToString();
        }
    }
}
