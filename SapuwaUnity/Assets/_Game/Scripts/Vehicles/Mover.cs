using System;
using UnityEngine;

namespace Sapuwa
{
    /// <summary>Something solid that moves by itself: a knock against it counts only for the difference of the speeds.</summary>
    public class Mover : MonoBehaviour
    {
        [NonSerialized] public Vector3 velocity;
    }
}
