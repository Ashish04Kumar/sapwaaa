using UnityEngine;

namespace Sapuwa
{
    /// <summary>Counts what happens in the village, for the journal: horns, knocks, metres, purchases.</summary>
    public class Deeds : MonoBehaviour
    {
        public Player player;
        public AutoRickshaw auto;
        public VillageShop shop;
        float _ran, _drove;

        void Start()
        {
            auto.Crashed += _ => Save.Bump("crash");
            shop.Sold += what => { if (what != "chai") Save.Bump(what); };        // chai is counted by the shop itself, for the riddles
            AutoRickshaw.Horned += Horn;
            Feats.LookAtAll();
        }

        void OnDestroy() => AutoRickshaw.Horned -= Horn;
        static void Horn(Vector3 at) => Save.Bump("horn");

        void Update()
        {
            float dt = Time.deltaTime;
            if (player.riding) Whole(ref _drove, Mathf.Abs(auto.speed) * dt, "drive");
            else if (!player.busy && player.speed > Player.Run + 0.3f) Whole(ref _ran, player.speed * dt, "sprint");
        }

        /// tens of metres are exact enough
        static void Whole(ref float sum, float by, string what)
        {
            sum += by;
            if (sum < 10f) return;
            sum -= 10f;
            Save.Bump(what, 10);
        }
    }
}
