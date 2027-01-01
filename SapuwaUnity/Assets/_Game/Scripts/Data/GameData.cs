using System;
using System.Collections.Generic;
using UnityEngine;

namespace Sapuwa
{
    [Serializable] public class MissionStep { public string id, text, target; public bool meter; }

    [Serializable]
    public class MissionDef
    {
        public string id, title, after, from, tale;      // tale: what the journal tells about it afterwards
        public int money, bonus;
        public bool game;                 // no part of the story: a race or a hunt that can be played as often as one likes
        public MissionStep[] steps;
    }

    [Serializable] public class ShopItem { public string id, name, hint; public int price; }
    [Serializable] public class ShopDef { public string title; public ShopItem[] items; }

    // --- Data/story.json ---
    [Serializable] public class ChapterDef { public string id, title, text; public string[] missions; }
    /// something to be proud of: "count" is a number that Save keeps (or a mission), "need" how much of it
    [Serializable] public class FeatDef { public string id, title, text, count; public int need, money; }
    /// something to wear. need: a count of Save, a mission or a feat that gives it; empty = it is bought
    [Serializable] public class WearDef { public string id, name, hint, slot, need; public int price; }

    /// "grin at the seventh word"
    [Serializable] public struct LookCue { public string look; public int word; }

    /// <summary>
    /// One line: words, voice and performance are three separate things tied together only by the id.
    /// A new recording changes "voice" and the mouth; missions, looks and gestures stay as they are.
    /// </summary>
    [Serializable]
    public class DialogueLine
    {
        public string id, who, text, say, gesture;
        public LookCue[] looks;
        public AudioClip voice;           // custom recording if there is one, else the generated one
        public bool custom;
        public AudioClip sound;           // for those who do not speak, such as Bholu
        public bool hard;                 // a hard snort shakes the head more
        public PerformanceTrack track;

        /// the second at which a look begins: it belongs to a word, not to a time
        public float LookFrom(int i)
        {
            int w = Mathf.Min(looks[i].word, track.words.Length - 1);
            return w < 0 ? 0f : track.words[w] - 0.1f;
        }
    }

    [Serializable]
    public class PerformanceTrack
    {
        public float seconds, fps;
        public float[] words, jaw, wide, narrow;
        public bool Valid => jaw != null && jaw.Length > 1;

        public void MouthAt(float t, out float j, out float w, out float n)
        {
            float k = Mathf.Max(t, 0f) * fps, part = k - Mathf.Floor(k);
            int a = Mathf.Min((int)k, jaw.Length - 1), b = Mathf.Min(a + 1, jaw.Length - 1);
            j = Mathf.Lerp(jaw[a], jaw[b], part); w = Mathf.Lerp(wide[a], wide[b], part); n = Mathf.Lerp(narrow[a], narrow[b], part);
        }
    }

    /// who goes first when two want to speak
    public enum Rank { Ambient, Interaction, Mission, Story }

    /// one talk with several versions, used in turn. A line that begins with "?" names a choice; it is the last one of its version.
    [Serializable] public class TalkVersion { public string[] lines; }

    [Serializable]
    public class Talk
    {
        public string id;
        public TalkVersion[] versions;
        public Rank rank;
        public float cooldown;            // seconds before it may be said again on the way
        public float patience;            // seconds it waits for its turn when it is said on the way
    }

    /// what the player can answer; every answer leads to another talk
    [Serializable] public class ChoiceOption { public string label, then; }
    [Serializable] public class ChoiceDef { public string id; public ChoiceOption[] options; }

    /// <summary>All words, voices, missions and prices. Built from Assets/_Game/Data by the editor (DataBuilder).</summary>
    public class GameData : ScriptableObject
    {
        public MissionDef[] missions;
        public ShopDef paanShop;
        public ChapterDef[] chapters;
        public FeatDef[] feats;
        public WearDef[] wear;
        public DialogueLine[] lines;
        public Talk[] talks;
        public ChoiceDef[] choices;

        Dictionary<string, DialogueLine> _lines;
        Dictionary<string, Talk> _talks;

        public DialogueLine Line(string id)
        {
            if (_lines == null) { _lines = new(lines.Length); foreach (var l in lines) _lines[l.id] = l; }
            return _lines[id];
        }

        public Talk Talk(string id)
        {
            if (_talks == null) { _talks = new(talks.Length); foreach (var t in talks) _talks[t.id] = t; }
            return _talks[id];
        }

        public ChoiceDef Choice(string id) => Array.Find(choices, c => c.id == id) ?? throw new ArgumentException("no such choice: " + id);

        void OnEnable() { _lines = null; _talks = null; }
    }
}
