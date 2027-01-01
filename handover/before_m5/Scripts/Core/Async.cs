using System;
using System.Threading;
using UnityEngine;

namespace Sapuwa
{
    public enum Ease { Linear, InOut, Out, BackOut }

    /// <summary>Short scripted movements and waits. Everything stops by itself when the scene goes.</summary>
    public static class Async
    {
        /// set by Game; cancelled when the scene is left
        public static CancellationToken Token;

        /// start something and go on; a fault still lands in the log
        public static async void Forget(this Awaitable a)
        {
            try { await a; }
            catch (OperationCanceledException) { }
            catch (Exception e) { Debug.LogException(e); }
        }

        public static async void Forget<T>(this Awaitable<T> a)
        {
            try { await a; }
            catch (OperationCanceledException) { }
            catch (Exception e) { Debug.LogException(e); }
        }

        public static Awaitable Frame() => Awaitable.NextFrameAsync(Token);

        public static async Awaitable Wait(float seconds)
        {
            for (float t = 0; t < seconds; t += Time.deltaTime) await Frame();
        }

        /// calls step with 0 to 1 over the given time
        public static async Awaitable Over(float time, Action<float> step, Ease ease = Ease.InOut, float delay = 0f)
        {
            if (delay > 0f) await Wait(delay);
            float t = 0f;
            while (t < time)
            {
                t += Time.deltaTime;
                step(Curve(ease, Mathf.Clamp01(t / time)));
                if (t < time) await Frame();
            }
            if (time <= 0f) step(1f);
        }

        /// one number from here to there
        public static Awaitable To(float from, float to, float time, Action<float> set, Ease ease = Ease.InOut, float delay = 0f) =>
            Over(time, k => set(Mathf.LerpUnclamped(from, to, k)), ease, delay);

        public static float Curve(Ease e, float x)
        {
            switch (e)
            {
                case Ease.InOut: return 0.5f - 0.5f * Mathf.Cos(x * Mathf.PI);
                case Ease.Out: return Mathf.Sin(x * Mathf.PI * 0.5f);
                case Ease.BackOut: { float y = x - 1f; return 1f + 2.70158f * y * y * y + 1.70158f * y * y; }
                default: return x;
            }
        }
    }

    public static class M
    {
        /// share of the way to go this frame, the same at 30 and at 120 frames per second
        public static float Soft(float speed) => 1f - Mathf.Exp(-Time.deltaTime * speed);
        public static Vector3 Flat(this Vector3 v) => new(v.x, 0f, v.z);
        public static float FlatDistance(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;
        public static Quaternion Yaw(float degrees) => Quaternion.AngleAxis(degrees, Vector3.up);
        public static float Yaw(Vector3 way) => Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg;
    }
}
