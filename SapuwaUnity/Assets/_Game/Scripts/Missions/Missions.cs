using System;
using UnityEngine;

namespace Sapuwa
{
    /// <summary>
    /// Which mission runs and which step it is on. The missions themselves are data; the scenes that play them
    /// (MissionBholu and so on) ask IsOn("M01", "give") and call Go("give") or Complete().
    /// </summary>
    public static class Missions
    {
        public static event Action StepChanged;
        public static event Action<MissionDef, int> Completed;
        public static event Action<MissionDef> Failed;
        public static event Action<MissionDef> Started;
        public static event Action<string, string, bool> Ended;  // a game: headline, line, was it good

        public static MissionDef Running { get; private set; }
        public static MissionStep Step { get; private set; }
        public static string Note { get; private set; } = "";    // added to the text on the screen, such as "(3 left)"
        public static float Meter { get; set; } = -1f;           // a bar under the text, 0 to 1; less than 0 = none
        public static float Clock { get; set; } = -1f;           // seconds on the screen; less than 0 = none
        public static float Least { get; set; }                  // the mark on it
        public static string Again { get; private set; } = "";   // a finished mission that is played once more
        static MissionDef[] _all = Array.Empty<MissionDef>();

        public static void Begin(MissionDef[] all)
        {
            _all = all;
            StepChanged = null; Completed = null; Failed = null; Started = null; Ended = null;
            Again = "";
            Forget();
        }

        // asked in every frame, so without anything that makes garbage
        public static MissionDef Find(string id)
        {
            foreach (var m in _all) if (m.id == id) return m;
            return null;
        }

        /// nothing else runs, it is not done yet, and the one before it is
        public static bool IsNew(string id)
        {
            var m = Find(id);
            if (Running != null || m.game) return false;
            if (Again != "") return id == Again;
            return !Save.Done(id) && (string.IsNullOrEmpty(m.after) || Save.Done(m.after));
        }

        /// a finished mission from the beginning, for half the money. "" = no more of it
        public static void Repeat(string id)
        {
            if (Running != null) return;
            Again = id != "" && Save.Done(id) ? id : "";
            StepChanged?.Invoke();
        }

        public static bool IsRunning(string id) => Running != null && Running.id == id;
        public static bool IsOn(string id, string step) => IsRunning(id) && Step.id == step;

        /// who has the next new mission, null if nobody
        public static string NextGiver()
        {
            if (Running != null) return null;
            foreach (var m in _all) if (IsNew(m.id)) return m.from;
            return null;
        }

        public static void Start(string id)
        {
            Running = Find(id);
            Step = Running.steps[0];
            Started?.Invoke(Running);
            StepChanged?.Invoke();
        }

        public static void Go(string step)
        {
            Step = Array.Find(Running.steps, s => s.id == step) ?? throw new ArgumentException("no such step: " + step);
            StepChanged?.Invoke();
        }

        public static void SetNote(string n) { Note = n; StepChanged?.Invoke(); }

        public static void Complete(int extra = 0)
        {
            var m = Running;
            bool again = Again != "";
            Again = "";
            Forget();
            Save.Finish(m.id);
            if (again) Save.AddCount("again");
            if (extra > 0) Save.AddCount("bonus");
            StepChanged?.Invoke();
            int money = again ? (m.money + extra) / 2 : m.money + extra;
            Completed?.Invoke(m, money);
            Save.AddMoney(money);
        }

        /// lost: it can be started again from the beginning
        public static void Fail()
        {
            var m = Running;
            Forget();
            StepChanged?.Invoke();
            Failed?.Invoke(m);
        }

        /// a game is over, however it went
        public static void End(string head, string line, bool good, int money)
        {
            Forget();
            StepChanged?.Invoke();
            Ended?.Invoke(head, line, good);
            if (money > 0) Save.AddMoney(money);
        }

        static void Forget() { Running = null; Step = null; Note = ""; Meter = Clock = -1f; }
    }
}
