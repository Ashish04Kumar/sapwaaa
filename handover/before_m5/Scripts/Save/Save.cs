using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Sapuwa
{
    /// <summary>
    /// What the player keeps: money, finished missions, small counts and placed pots. Written after every change,
    /// first beside the old file and then swapped, so a crash in between cannot spoil it.
    /// </summary>
    public static class Save
    {
        [Serializable] public class Count { public string what; public int n; }
        [Serializable] public class PotPlace { public Vector3 at; public float yaw; }

        [Serializable]
        class File_
        {
            public int version = 1;
            public int money;
            public List<string> done = new();
            public List<Count> tally = new();
            public List<PotPlace> pots = new();
        }

        public static event Action<int, int> MoneyChanged;      // now, by how much
        public static string FileName = "save.json";             // tests use another one
        static File_ _d = new();
        static string PathNow => Path.Combine(Application.persistentDataPath, FileName);

        public static int Money => _d.money;
        public static IReadOnlyList<PotPlace> Pots => _d.pots;
        public static bool Done(string mission) => _d.done.Contains(mission);
        public static int Tally(string what) => _d.tally.Find(c => c.what == what)?.n ?? 0;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { _d = new(); MoneyChanged = null; FileName = "save.json"; }

        public static void Load()
        {
            // a broken file falls back to the copy before it, and then to a new game, never to a crash
            _d = Read(PathNow) ?? Read(PathNow + ".old") ?? new File_();
        }

        static File_ Read(string path)
        {
            try
            {
                if (!File.Exists(path)) return null;
                string s = File.ReadAllText(path);
                if (string.IsNullOrWhiteSpace(s)) return null;
                var d = JsonUtility.FromJson<File_>(s);
                if (d == null || d.version < 1) return null;
                d.money = Mathf.Max(d.money, 0);
                d.done ??= new(); d.tally ??= new(); d.pots ??= new();
                return d;
            }
            catch (Exception e)
            {
                Debug.LogWarning("save file not readable: " + e.Message);
                return null;
            }
        }

        public static void AddMoney(int n)
        {
            _d.money += n;
            Write();
            MoneyChanged?.Invoke(_d.money, n);
        }

        public static void AddCount(string what)
        {
            var c = _d.tally.Find(x => x.what == what);
            if (c == null) _d.tally.Add(c = new Count { what = what });
            c.n++;
            Write();
        }

        /// How often a talk was begun before this time. Kept with the next change or when the game goes to sleep: not worth a file of its own.
        public static int Heard(string talk)
        {
            string what = "talk:" + talk;
            var c = _d.tally.Find(x => x.what == what);
            if (c == null) _d.tally.Add(c = new Count { what = what });
            return c.n++;
        }

        public static void Finish(string mission)
        {
            if (!_d.done.Contains(mission)) _d.done.Add(mission);
            Write();
        }

        public static void KeepPots(List<PotPlace> pots) { _d.pots = pots; Write(); }

        public static void Clear() { _d = new(); Write(); }

        public static void Write()
        {
            try
            {
                string p = PathNow, fresh = p + ".new";
                File.WriteAllText(fresh, JsonUtility.ToJson(_d));
                if (File.Exists(p)) File.Replace(fresh, p, p + ".old");
                else File.Move(fresh, p);
            }
            catch (Exception e) { Debug.LogWarning("cannot save: " + e.Message); }
        }
    }
}
