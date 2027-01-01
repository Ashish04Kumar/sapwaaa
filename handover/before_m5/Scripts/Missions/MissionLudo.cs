using UnityEngine;

namespace Sapuwa
{
    /// <summary>
    /// Mission 3, "Ludo Ka Raja": beat Bholu at Ludo. Nothing is staked; a lost game can be played again at once.
    /// Afterwards every game won brings a little money.
    /// </summary>
    public class MissionLudo : MonoBehaviour
    {
        const string Id = "M03";
        public const int Prize = 10;
        public LudoTable table;

        void Start()
        {
            table.Sat += () => { if (Missions.IsNew(Id)) Missions.Start(Id); };
            table.Over += Over;
            Missions.StepChanged += SetUp;
            SetUp();
        }

        void OnDestroy() => Missions.StepChanged -= SetUp;
        void SetUp() => table.greeting = Missions.IsNew(Id) ? "m03_start" : "ludo_again";

        void Over(bool won)
        {
            Save.AddCount(won ? "ludo_won" : "ludo_lost");
            if (!won) return;
            if (Missions.IsOn(Id, "win")) Missions.Complete();
            else Save.AddMoney(Prize);
        }
    }
}
