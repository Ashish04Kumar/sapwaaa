using System;
using System.Collections.Generic;
using UnityEngine;

namespace Sapuwa
{
    /// <summary>Something Sapuwa can use. It stands where he should stand and looks where he should look.</summary>
    public class Interactable : MonoBehaviour
    {
        public static readonly List<Interactable> All = new();
        public static bool none;                      // for a while nothing at all can be used, as in a race

        public string verb = "USE";                   // on the button, in English
        public float reach = 1.7f;                    // metres from the point he looks at
        public Vector3 lookAt = new(0, 1, 1);         // from this marker
        public bool usable = true;
        [NonSerialized] public bool withLoad;         // can be used while he carries something
        [NonSerialized] public float lead;            // metres it may be further away than another thing and still get the button
        [NonSerialized] public Func<Player, Awaitable> normal;   // what the prop does
        [NonSerialized] public Func<Player, Awaitable> instead;  // a mission puts its own scene here

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        public Vector3 Focus => transform.TransformPoint(lookAt);

        public float DistanceTo(Vector3 p) => Mathf.Min(M.FlatDistance(p, Focus), M.FlatDistance(p, transform.position));

        public static Interactable Make(string verb, Transform parent, float reach, Vector3 lookAt, Func<Player, Awaitable> what)
        {
            var i = new GameObject("Spot " + verb).AddComponent<Interactable>();
            i.transform.SetParent(parent, false);
            i.verb = verb; i.reach = reach; i.lookAt = lookAt; i.instead = what;
            return i;
        }
    }
}
