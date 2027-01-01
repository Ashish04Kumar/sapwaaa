using System;
using UnityEngine;

namespace Sapuwa
{
    /// <summary>
    /// Sarpanch Amma. Nobody ever sees her: she speaks from the loudspeaker in the middle of the village. Now and then she has
    /// something to tell everybody, and who blows his horn too often hears about it. Her words are in Data/dialogue/amma.json.
    /// </summary>
    public class Amma : MonoBehaviour, IActor
    {
        public const string Name = "Sarpanch Amma";     // as "who" in the dialogue files
        const float High = 3.3f;                  // the trumpets, metres above the ground
        const float Hears = 45f;                  // so far one hears her
        const int Patience = 7;                   // horns in a short time

        public Interactable spot;
        public Transform pole;

        float _next = 55f, _horns, _shake, _shakes;

        void Awake() => spot.normal = async p => { if (await p.GoTo(spot.transform)) await Scene(p, "amma"); p.busy = false; };

        void Start()
        {
            Game.I.dialogue.Join(Name, this);
            AutoRickshaw.Horned += Horn;
        }

        void OnDestroy() => AutoRickshaw.Horned -= Horn;

        void Horn(Vector3 at)
        {
            _horns += 1f;
            if (_horns < Patience || Missions.Running != null) return;
            _horns = 0f;
            Game.I.dialogue.Play("amma_horn", true).Forget();
        }

        void Update()
        {
            float dt = Time.deltaTime;
            _horns = Mathf.Max(_horns - dt * 0.35f, 0f);
            _shakes = Mathf.MoveTowards(_shakes, _shake, dt * 6f);
            // the pole trembles a little with her voice
            if (_shakes > 0f) pole.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 61f) * 0.35f * _shakes, 0, Mathf.Sin(Time.time * 47f) * 0.35f * _shakes);
            if ((_next -= dt) > 0f) return;
            var p = Game.I.player;
            _next = 5f;
            if (Missions.Running != null || p.busy && !p.riding || Game.I.dialogue.Running || Vector3.Distance(p.transform.position, transform.position) > Hears) return;
            _next = UnityEngine.Random.Range(110f, 190f);
            Game.I.dialogue.Play("amma_says", true).Forget();
        }

        /// he talks up to the loudspeaker; the picture shows whoever speaks
        public async Awaitable Scene(Player p, string which)
        {
            var d = Game.I.dialogue;
            await d.Room(which);
            float yaw = p.Yaw;
            void Cut(string who, string text)
            {
                if (text == "") return;
                if (who == Name) Show(p, yaw + 24f);
                else p.view.Frame(yaw + 180f - 38f, 4f, 2.1f, p.transform.position + Vector3.up * 1.45f);
            }
            d.LineStarted += Cut;
            try { await d.Play(which); }
            finally { d.LineStarted -= Cut; }
            p.view.Release();
        }

        /// the trumpets, seen from below
        public void Show(Player p, float yaw) => p.view.Frame(yaw, -14f, 3.6f, transform.position + Vector3.up * (High - 0.75f));

        // --- speaking (called by Dialogue) ---
        public void SayBegin(DialogueLine line) => _shake = 1f;
        public void SayMouth(float jaw, float wide, float narrow) => _shake = 0.25f + jaw;
        public void SayEnd() => _shake = 0f;
        public void ShowLook(string look) { }
    }
}
