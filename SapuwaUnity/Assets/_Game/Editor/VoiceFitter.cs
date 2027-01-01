using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Sapuwa.EditorTools
{
    /// <summary>
    /// Another recording of a line has other pauses and another speed. This lays the loudness of the old and the new voice
    /// side by side, finds which moment belongs to which, and moves the mouth and the words along. Looks and gestures hang
    /// on words, so they follow. The shapes of the mouth stay those of the spoken sounds; how wide it opens follows the new voice.
    /// </summary>
    public static class VoiceFitter
    {
        const int PerSecond = 50;                 // steps the two voices are compared in

        public static PerformanceTrack Fit(PerformanceTrack old, AudioClip was, AudioClip now)
        {
            float[] a = Loudness(was), b = Loudness(now);
            float[] time = Match(a, b);           // for each step of the new voice: the second in the old one
            int frames = Mathf.Max(2, Mathf.CeilToInt(now.length * old.fps) + 1);
            var t = new PerformanceTrack { fps = old.fps, seconds = now.length, jaw = new float[frames], wide = new float[frames], narrow = new float[frames] };
            for (int i = 0; i < frames; i++)
            {
                float s = At(time, i / old.fps * PerSecond) * old.fps;
                float loud = At(b, i / old.fps * PerSecond);
                t.jaw[i] = At(old.jaw, s) * Mathf.Clamp01(loud * 4f);          // silence closes the mouth
                t.wide[i] = At(old.wide, s);
                t.narrow[i] = At(old.narrow, s);
            }
            t.words = old.words.Select(w =>
            {
                int k = Array.FindIndex(time, x => x >= w);
                return k < 0 ? now.length : k / (float)PerSecond;
            }).ToArray();
            return t;
        }

        static float At(float[] v, float i)
        {
            i = Mathf.Clamp(i, 0, v.Length - 1);
            int k = Mathf.Min((int)i, v.Length - 2);
            return v.Length < 2 ? v[0] : Mathf.Lerp(v[k], v[k + 1], i - k);
        }

        /// 0 to 1, smoothed, the same for a loud and a quiet recording
        public static float[] Loudness(AudioClip c)
        {
            float[] d = Samples(c);
            int step = Mathf.Max(1, c.frequency * c.channels / PerSecond), n = Mathf.Max(2, d.Length / step);
            var v = new float[n];
            for (int i = 0; i < n; i++)
            {
                double sum = 0;
                for (int k = i * step; k < (i + 1) * step && k < d.Length; k++) sum += d[k] * d[k];
                v[i] = Mathf.Sqrt((float)(sum / step));
            }
            float top = v.OrderBy(x => x).ElementAt((int)(n * 0.95f));
            var o = new float[n];
            for (int i = 0; i < n; i++) o[i] = Mathf.Clamp01((v[Mathf.Max(i - 1, 0)] + 2f * v[i] + v[Mathf.Min(i + 1, n - 1)]) / 4f / Mathf.Max(top, 1e-5f));
            return o;
        }

        /// the sound itself; it is imported anew for a moment, because packed sounds cannot be read
        static float[] Samples(AudioClip c)
        {
            string path = AssetDatabase.GetAssetPath(c);
            if (path != "") Import(true);
            var d = new float[c.samples * c.channels];
            bool ok = c.GetData(d, 0);
            if (path != "") Import(false);
            if (!ok) throw new InvalidOperationException("cannot read the sound of " + path);
            return d;

            void Import(bool readable)
            {
                ImportRules.Readable = readable;
                try { AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate); }
                finally { ImportRules.Readable = false; }
                c = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            }
        }

        /// dynamic time warping on loudness and its change
        static float[] Match(float[] a, float[] b)
        {
            int n = a.Length, m = b.Length;
            var cost = new float[n + 1, m + 1];
            for (int i = 0; i <= n; i++) for (int j = 0; j <= m; j++) cost[i, j] = float.PositiveInfinity;
            cost[0, 0] = 0;
            float Slope(float[] v, int i) => v[Mathf.Min(i + 1, v.Length - 1)] - v[Mathf.Max(i - 1, 0)];
            for (int i = 1; i <= n; i++)
                for (int j = 1; j <= m; j++)
                {
                    float off = Mathf.Abs((i - 0.5f) / n - (j - 0.5f) / m);                    // not too far from an even stretch
                    float d = Mathf.Abs(a[i - 1] - b[j - 1]) + 0.7f * Mathf.Abs(Slope(a, i - 1) - Slope(b, j - 1)) + (off > 0.15f ? (off - 0.15f) * 6f : 0f);
                    cost[i, j] = d + Mathf.Min(cost[i - 1, j - 1], Mathf.Min(cost[i - 1, j], cost[i, j - 1]) + 0.03f);
                }
            var sum = new float[m]; var count = new int[m];
            for (int i = n, j = m; i > 0 && j > 0;)
            {
                sum[j - 1] += i - 0.5f; count[j - 1]++;
                float d = cost[i - 1, j - 1], u = cost[i - 1, j], l = cost[i, j - 1];
                if (d <= u && d <= l) { i--; j--; } else if (u <= l) i--; else j--;
            }
            var t = new float[m];
            for (int j = 0; j < m; j++) t[j] = Mathf.Max(count[j] > 0 ? sum[j] / count[j] / PerSecond : 0f, j > 0 ? t[j - 1] : 0f);
            return t;
        }
    }
}
