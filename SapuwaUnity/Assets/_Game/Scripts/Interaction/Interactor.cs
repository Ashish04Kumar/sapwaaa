using System;
using UnityEngine;

namespace Sapuwa
{
    /// <summary>Finds the nearest thing the player can use and tells the button on the screen.</summary>
    public class Interactor : MonoBehaviour
    {
        public event Action<Interactable> Changed;
        public Interactable Current { get; private set; }
        [NonSerialized] public Interactable held;     // in use and still offering an action, such as standing up
        public Player player;
        float _wait;

        void Update()
        {
            _wait -= Time.deltaTime;                  // ten times a second is plenty
            if (_wait > 0f) return;
            _wait = 0.1f;
            Look();
        }

        public void Look()
        {
            var best = held;
            if (!held && !player.busy)
            {
                float near = float.MaxValue;
                Vector3 me = player.transform.position;
                float yaw = player.transform.eulerAngles.y;
                var all = Interactable.All;
                for (int k = 0; k < all.Count; k++)
                {
                    var i = all[k];
                    if (Interactable.none || !i.usable || (player.carrying != null && !i.withLoad)) continue;
                    float d = i.DistanceTo(me);
                    if (d > i.reach) continue;
                    float ahead = Mathf.Abs(Mathf.DeltaAngle(yaw, M.Yaw(i.Focus - me))) * Mathf.Deg2Rad;
                    if (ahead > 1.9f && d > 0.95f) continue;      // right beside it he may even turn his back
                    d += ahead * 0.15f - i.lead;
                    if (d < near) { near = d; best = i; }
                }
            }
            if (best != Current) Show(best);
        }

        void Show(Interactable i) { Current = i; Changed?.Invoke(i); }

        /// the word on the button changed
        public void Refresh() => Changed?.Invoke(Current);

        public void Use()
        {
            if (!Current) return;
            var i = Current;
            Show(null);
            (i.instead ?? i.normal)?.Invoke(player).Forget();
        }
    }
}
