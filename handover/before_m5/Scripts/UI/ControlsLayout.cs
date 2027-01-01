using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Sapuwa
{
    public enum Ctl { Move, Action, Horn, Roll, Leave }

    /// <summary>
    /// Where the player wants the joystick and the buttons, how large they are, and how large the writing is.
    /// Kept in a file of its own, so a new game does not forget it. A place is a part of the free screen (0 to 1),
    /// so it also fits another phone. Lengths are pixels of a screen 1080 high.
    /// </summary>
    public static class ControlsLayout
    {
        public readonly struct Item
        {
            public readonly string Name; public readonly Vector2 Corner, From; public readonly float Wide;
            public Item(string n, float cx, float cy, float x, float y, float w) { Name = n; Corner = new(cx, cy); From = new(x, y); Wide = w; }
        }

        public static readonly Item[] Items =
        {
            new("JOYSTICK", 0, 1, 175, -168, 270), new("ACTION", 1, 1, -92, -92, 180), new("HORN", 1, 1, -282, -62, 140),
            new("ROLL", 1, 1, -110, -110, 220), new("LEAVE", 0, 1, 66, -66, 132),
        };
        public const float Small = 0.65f, Large = 1.5f, TextSmall = 0.8f, TextLarge = 1.35f;
        public const float Lock = 2.25f, LockSize = 38f;       // the sprint lock above the joystick needs room too

        [Serializable] class Own { public int id; public float x, y, size; }
        [Serializable] class File_ { public int version = 1; public float text = 1f; public List<Own> own = new(); }

        public static event Action Changed;
        public static string FileName = "controls.json";
        public static float Text { get; private set; } = 1f;
        public static Rect Area = new(70, 0, 1740, 1020);      // where controls may be; the screen tells it
        public static Rect Edge = new(44, 40, 1832, 1000);     // where writing may be
        static readonly Own[] _own = new Own[Items.Length];
        static string PathNow => Path.Combine(Application.persistentDataPath, FileName);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Forget() { Changed = null; Array.Clear(_own, 0, _own.Length); Text = 1f; FileName = "controls.json"; }

        public static float SizeOf(Ctl c) => _own[(int)c]?.size ?? 1f;
        public static float Wide(Ctl c) => Items[(int)c].Wide * SizeOf(c);

        public static Vector2 Centre(Ctl c)
        {
            var i = Items[(int)c];
            var o = _own[(int)c];
            Vector2 at = o != null ? Area.position + Vector2.Scale(Area.size, new Vector2(o.x, o.y)) : Area.position + Vector2.Scale(Area.size, i.Corner) + i.From;
            return Inside(c, at);
        }

        public static void Put(Ctl c, Vector2 at, float size)
        {
            var o = _own[(int)c] ??= new Own { id = (int)c };
            o.size = Mathf.Clamp(size, Small, Large);
            Vector2 p = Inside(c, at) - Area.position;
            o.x = p.x / Area.width; o.y = p.y / Area.height;
            Changed?.Invoke();
        }

        public static void SetText(float k) { Text = Mathf.Clamp(k, TextSmall, TextLarge); Changed?.Invoke(); }

        public static void Reset() { Array.Clear(_own, 0, _own.Length); Text = 1f; Changed?.Invoke(); }

        public static void Fit(Rect area, Rect edge) { Area = area; Edge = edge; Changed?.Invoke(); }

        /// the whole of it stays on the screen
        static Vector2 Inside(Ctl c, Vector2 at)
        {
            float r = Wide(c) / 2f;
            float above = c == Ctl.Move ? r * Lock + LockSize + 8f : r;
            return new Vector2(Mathf.Clamp(at.x, Area.xMin + r, Area.xMax - r), Mathf.Clamp(at.y, Area.yMin + above, Area.yMax - r));
        }

        public static void Store()
        {
            var f = new File_ { text = Text };
            foreach (var o in _own) if (o != null) f.own.Add(o);
            try { File.WriteAllText(PathNow, JsonUtility.ToJson(f)); }
            catch (Exception e) { Debug.LogWarning("cannot save the controls: " + e.Message); }
        }

        public static void Load()
        {
            Array.Clear(_own, 0, _own.Length);
            Text = 1f;
            try
            {
                if (File.Exists(PathNow))
                {
                    var f = JsonUtility.FromJson<File_>(File.ReadAllText(PathNow));
                    Text = Mathf.Clamp(f.text, TextSmall, TextLarge);
                    foreach (var o in f.own)               // anything broken in it falls back to the usual place
                        if (o.id >= 0 && o.id < _own.Length && float.IsFinite(o.x) && float.IsFinite(o.y))
                            _own[o.id] = new Own { id = o.id, x = Mathf.Clamp01(o.x), y = Mathf.Clamp01(o.y), size = Mathf.Clamp(o.size, Small, Large) };
                }
            }
            catch (Exception e) { Debug.LogWarning("controls file not readable: " + e.Message); }
            Changed?.Invoke();
        }
    }
}
