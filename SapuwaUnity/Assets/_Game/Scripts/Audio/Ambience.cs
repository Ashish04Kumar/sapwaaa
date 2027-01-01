using UnityEngine;

namespace Sapuwa
{
    /// <summary>Birds and other sounds that simply go on.</summary>
    [RequireComponent(typeof(AudioSource))]
    public class Ambience : MonoBehaviour
    {
        void Start()
        {
            var s = GetComponent<AudioSource>();
            s.volume = Levels.Of(Bus.Ambience);
            s.loop = true;
            s.Play();
        }
    }
}
