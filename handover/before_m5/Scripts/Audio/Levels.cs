using UnityEngine;

namespace Sapuwa
{
    public enum Bus { Voice, Sfx, Ambience, Music }

    /// <summary>Volume of each kind of sound. A settings page can change them later in this one place.</summary>
    public static class Levels
    {
        static readonly float[] Base = { 1f, Db(-3f), Db(-12f), Db(-8f) };
        static readonly float[] Player = { 1f, 1f, 1f, 1f };

        public static float Of(Bus b) => Base[(int)b] * Player[(int)b];
        public static void Set(Bus b, float v) => Player[(int)b] = Mathf.Clamp01(v);
        public static float Db(float db) => Mathf.Pow(10f, db / 20f);

        public static void PlayAt(this AudioSource s, AudioClip clip, float db = 0f, float spread = 0f, Bus bus = Bus.Sfx)
        {
            s.clip = clip;
            s.volume = Mathf.Clamp01(Db(db) * Of(bus));
            s.pitch = spread > 0f ? Random.Range(1f - spread, 1f + spread) : 1f;
            s.Play();
        }
    }
}
