using UnityEngine;

namespace Sapuwa
{
    /// <summary>
    /// Something done against the clock for bronze, silver or gold. The best medal is kept under the id, the best time in tenths
    /// of a second under id_best. Each new medal brings money once, any medal after that a little.
    /// </summary>
    public class Contest
    {
        const int New = 40, Any = 10;             // rupees
        public static readonly string[] Medals = { "-", "BRONZE", "SILVER", "GOLD" };

        public readonly string id;
        public readonly int gold, silver, bronze; // tenths of a second
        public Contest(string id, int gold, int silver, int bronze) { this.id = id; this.gold = gold; this.silver = silver; this.bronze = bronze; }

        public int Best => Save.Tally(id + "_best");
        public int Had => Save.Tally(id);
        public int Medal(int time) => time <= gold ? 3 : time <= silver ? 2 : time <= bronze ? 1 : 0;
        /// after so many seconds it is over, medal or not
        public float TooLate => bronze * 0.15f;

        /// what to reach now, for the screen
        public string Aim => Best > 0 && Best <= gold ? "best " + Objective.Time_(Best) : Had switch { 0 => "bronze " + Objective.Time_(bronze), 1 => "silver " + Objective.Time_(silver), _ => "gold " + Objective.Time_(gold) };

        /// keeps time and medal and shows them. Returns the talk about it
        public string Finish(bool there, float seconds)
        {
            int time = Mathf.Max((int)(seconds * 10f), 1), medal = there ? Medal(time) : 0, had = Had, best = Best;
            int money = medal > had ? (medal - had) * New : medal > 0 ? Any : 0;
            bool record = there && (best == 0 || time < best);
            if (record) Save.Keep(id + "_best", time);
            if (medal > had) { Save.Keep(id, medal); Save.AddCount("medal"); if (medal == 3) Save.AddCount("gold"); }
            if (there) Save.AddCount("contest");
            string line = there ? Objective.Time_(time) + (record ? "    New best time!" : "    Best " + Objective.Time_(best)) : Missions.Running.title;
            Missions.End(medal > 0 ? Medals[medal] + "!" : there ? "NO MEDAL" : "TIME IS UP", line + (money > 0 ? $"    +₹{money}" : ""), medal > 0, money);
            return medal switch { 3 => "cup_gold", 2 => "cup_silver", 1 => "cup_bronze", _ => "cup_none" };
        }
    }
}
