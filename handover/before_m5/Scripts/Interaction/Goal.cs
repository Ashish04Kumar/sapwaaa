using System.Collections.Generic;
using UnityEngine;

namespace Sapuwa
{
    /// <summary>A place a mission can point at. The arrow on the screen finds it by name.</summary>
    public class Goal : MonoBehaviour
    {
        static readonly Dictionary<string, Goal> All = new();
        public string id;
        public float height = 2f;

        void OnEnable() { if (!string.IsNullOrEmpty(id)) All[id] = this; }
        void OnDisable() { if (id != null && All.TryGetValue(id, out var g) && g == this) All.Remove(id); }

        public static Goal Find(string id) => id != null && All.TryGetValue(id, out var g) ? g : null;

        public static void Mark(GameObject o, string id, float height)
        {
            o.SetActive(false);
            var g = o.AddComponent<Goal>();
            g.id = id; g.height = height;
            o.SetActive(true);
        }
    }
}
