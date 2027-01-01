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

        public static MissionDef Running { get; private set; }
        public static MissionStep Step { get; private set; }
        public static string Note { get; private set; } = "";    // added to the text on the screen, such as "(3 left)"
        public static float Meter { get; set; } = -1f;           // a bar under the text, 0 to 1; less than 0 = none
        public static float Least { get; set; }                  // the mark on it
        static MissionDef[] _all = Array.Empty<MissionDef>();

        public static void Begin(MissionDef[] all)
        {
            _all = all;
            StepChanged = null; Completed = null; Failed = null;
            Forget();
        }

        // asked in every frame, so without anything that makes garbage
        static MissionDef Find(string id)
        {
            foreach (var m in _all) if (m.id == id) return m;
            return null;
        }

        /// nothing else runs, it is not done yet, and the one before it is
        public static bool IsNew(string id)
        {
            var m = Find(id);
            return Running == null && !Save.Done(id) && (string.IsNullOrEmpty(m.after) || Save.Done(m.after));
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
            Forget();
            Save.Finish(m.id);
            StepChanged?.Invoke();
            Completed?.Invoke(m, m.money + extra);
            Save.AddMoney(m.money + extra);
        }

        /// lost: it can be started again from the beginning
        public static void Fail()
        {
            var m = Running;
            Forget();
            StepChanged?.Invoke();
            Failed?.Invoke(m);
        }

        static void Forget() { Running = null; Step = null; Note = ""; Meter = -1f; }
    }
}
