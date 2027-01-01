using UnityEngine;

namespace Sapuwa
{
    /// <summary>
    /// A closed way through the village, and how far the rickshaw is on it. It counts only what goes through the rings in
    /// their order, so nobody can take a short cut. Of the rings only the next one is to be seen.
    /// </summary>
    public class RaceTrack : MonoBehaviour
    {
        public const float Step = 0.5f;           // metres between two points
        const float Wide = 3.5f;                  // metres from the middle of a ring: a wheel in it is enough

        public Vector3[] at;                      // on the ground; the line is at the first one
        public float[] room;                      // metres to the nearest solid thing
        public Transform[] rings;                 // in equal parts of the way; the last one is the line

        public int Lap { get; private set; }
        public float Metres { get; private set; } // since the start
        internal int _ring;
        int _laps;
        bool _back;

        public float Length => at.Length * Step;
        internal Transform Next => rings[Index(_ring)];

        /// n: counted in the way one drives
        int Index(int n) => !_back ? n : (rings.Length * 2 - n - 2) % rings.Length;

        /// a place, metres after the line in the way one drives
        public Vector3 At(float s)
        {
            float k = Mathf.Repeat((_back ? -s : s) / Step, at.Length);
            int i = (int)k % at.Length;
            return Vector3.Lerp(at[i], at[(i + 1) % at.Length], k - (int)k);
        }

        public float YawAt(float s) => M.Yaw((At(s + 0.6f) - At(s - 0.6f)).Flat());
        public float RoomAt(float s) => room[(int)Mathf.Repeat((_back ? -s : s) / Step + 0.5f, at.Length) % at.Length];

        /// how fast one can go round the bends of the next metres
        public float Bend(float s, float grip)
        {
            float most = 99f;
            for (float a = 0f; a < 6f; a += 2f)
            {
                float turn = Mathf.Abs(Mathf.DeltaAngle(YawAt(s + a), YawAt(s + a + 3f))) * Mathf.Deg2Rad;
                if (turn > 0.01f) most = Mathf.Min(most, Mathf.Sqrt(grip * 3f / turn) + a * 0.35f);
            }
            return most;
        }

        public void Begin(int laps, bool back = false)
        {
            _laps = laps; _back = back;
            _ring = Lap = 0; Metres = 0f;
            Show(true);
        }

        public void Show(bool on) { for (int i = 0; i < rings.Length; i++) rings[i].gameObject.SetActive(on && i == Index(_ring)); }

        /// call it in every frame. True when a ring was reached
        public bool Follow(Vector3 me)
        {
            float part = Length / rings.Length, from = _ring * part, near = float.MaxValue, best = from;
            for (float s = from; s <= from + part; s += Step)
            {
                float d = (At(s) - me).Flat().sqrMagnitude;
                if (d < near) { near = d; best = s; }
            }
            Metres = Lap * Length + best;
            if (M.FlatDistance(Next.position, me) > Wide) return false;
            if (++_ring == rings.Length) { _ring = 0; Lap++; }
            Metres = Lap * Length + _ring * part;
            Show(!Over);
            return true;
        }

        public bool Over => Lap >= _laps;
    }
}
