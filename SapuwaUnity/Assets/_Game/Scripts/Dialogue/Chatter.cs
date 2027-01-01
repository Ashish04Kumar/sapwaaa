using UnityEngine;

namespace Sapuwa
{
    /// <summary>
    /// What Sapuwa says to himself: when he stands about, drives off, hits a wall or finds a place for the first time.
    /// The least important words of all (rank ambient), and none while a mission runs.
    /// </summary>
    public class Chatter : MonoBehaviour
    {
        const float Bored = 25f, Near = 9f;       // seconds; metres

        public Player player;
        public AutoRickshaw auto;
        public Transform[] places;                // named after their talk, such as "found_tank"
        float _still, _wait;

        void Start()
        {
            auto.GotIn += () => Later("drive").Forget();
            auto.Crashed += hard => { if (hard > 3f) Say("crash"); };
        }

        void Say(string talk) { if (Missions.Running == null) Game.I.dialogue.Play(talk, true).Forget(); }

        async Awaitable Later(string talk) { await Async.Wait(1.6f); if (player.riding) Say(talk); }

        void Update()
        {
            bool idle = !player.busy && player.speed < 0.1f && Steering.Move == Vector2.zero && !Game.I.dialogue.Running;
            _still = idle ? _still + Time.deltaTime : 0f;
            if (_still > Bored) { _still = 0f; Say("idle"); }
            _wait -= Time.deltaTime;
            if (_wait > 0f) return;
            _wait = 0.5f;
            if (Missions.Running != null || player.busy && !player.riding || Game.I.dialogue.Running) return;
            foreach (var p in places)
                if (M.FlatDistance(p.position, player.transform.position) < Near && Save.Tally(p.name) == 0) { Save.AddCount(p.name); Say(p.name); return; }
        }
    }
}
