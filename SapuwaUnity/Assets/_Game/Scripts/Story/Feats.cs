using System;
using UnityEngine;

namespace Sapuwa
{
    /// <summary>Things to be proud of (Data/story.json). Counts come from Save, so nothing here has to be told twice.</summary>
    public static class Feats
    {
        public static event Action<FeatDef> Reached;
        static FeatDef[] _all = Array.Empty<FeatDef>();

        public static void Begin(FeatDef[] all)
        {
            _all = all;
            Reached = null;
            Save.Counted -= Look;                     // the scene may be loaded again
            Save.Counted += Look;
        }

        public static bool Has(string id) => Save.Tally("feat:" + id) > 0;

        /// how much of it is there: a number that Save keeps, or 1 for a finished mission
        public static int Now(FeatDef f) => Mathf.Min(Amount(f.count), f.need);
        static int Amount(string what) => Save.Done(what) ? 1 : Save.Tally(what);

        static void Look(string what)
        {
            foreach (var f in _all) if (f.count == what && !Has(f.id) && Amount(what) >= f.need) Give(f);
        }

        /// what an older save game has earned long ago
        public static void LookAtAll() { foreach (var f in _all) if (!Has(f.id) && Amount(f.count) >= f.need) Give(f); }

        static void Give(FeatDef f)
        {
            Save.AddCount("feat:" + f.id);
            Save.AddMoney(f.money);
            Reached?.Invoke(f);
        }

        /// can he have it: bought things always, others only when they are earned
        public static bool Earned(WearDef w) => string.IsNullOrEmpty(w.need) || Save.Done(w.need) || Has(w.need) || Save.Tally(w.need) > 0;
    }
}
