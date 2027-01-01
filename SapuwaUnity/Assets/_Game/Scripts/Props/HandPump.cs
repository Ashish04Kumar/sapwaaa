using System;
using UnityEngine;

namespace Sapuwa
{
    /// <summary>The village hand pump: the lever moves, his hand follows it, water runs into the bucket.</summary>
    public class HandPump : MonoBehaviour
    {
        const int Strokes = 5;
        const float Lift = 48.7f;                                     // degrees the lever goes up
        static readonly Vector3 Grip = new(0, -0.47f, -0.40f);        // the end of the lever from its hinge, in the space of the model

        public Interactable spot, bucketSpot;
        public Transform model, lever, rod;
        public MeshRenderer stream;
        public WaterBucket bucket;
        public AudioSource squeak, water;
        public AudioClip up, down;

        public event Action Pumped;
        [NonSerialized] public string talk = "pump";                  // what he says afterwards
        public Vector3 HomeAt { get; private set; }                   // where the bucket belongs
        public Quaternion HomeTurn { get; private set; }
        internal float _flow;
        Vector3 _rodAt;
        Quaternion _leverRest;

        void Awake()
        {
            HomeAt = bucket.transform.position;
            HomeTurn = bucket.transform.rotation;
            _rodAt = rod.position;
            _leverRest = Quaternion.Inverse(model.rotation) * lever.rotation;
            stream.GetComponent<MeshFilter>().sharedMesh = StreamMesh();
            spot.normal = Use;
            ShowWater();
        }

        public async Awaitable Use(Player p)
        {
            if (await p.GoTo(spot.transform))
            {
                p.view.Frame(p.Yaw + 180f + 60f, 5.7f, 2.9f, transform.TransformPoint(new Vector3(0.1f, 1.05f, 0.35f)));
                await Pump(p.hero);
                await Game.I.dialogue.Play(talk);
                Pumped?.Invoke();
                p.view.Release();
            }
            p.busy = false;
        }

        public async Awaitable Pump(Hero h)
        {
            float t = 0f, gone = 0f, last = Strokes * 0.95f;
            int way = 0;
            h.ShowLook("smug");
            while (t < last + 0.7f)
            {
                await Async.Frame();
                float d = Time.deltaTime;
                t += d;
                float high = 0f;
                if (t > 0.35f && t < last + 0.35f)
                {
                    float k = Mathf.Repeat((t - 0.35f) / 0.95f, 1f);
                    high = 0.5f - 0.5f * Mathf.Cos(k * Mathf.PI * 2f);
                    int now = k < 0.5f ? 1 : -1;
                    if (now != way) { way = now; squeak.PlayAt(way > 0 ? up : down, 0f, 0.08f); }
                    if (way < 0 && t > 1.3f) gone = 0.55f;            // water comes on the way down, from the second stroke
                    if (t > 2.2f) h.ShowLook("grin");
                }
                Quaternion turn = model.rotation * Quaternion.AngleAxis(high * Lift, Vector3.right);
                lever.rotation = turn * _leverRest;
                rod.position = _rodAt + Vector3.down * (high * 0.055f);
                float hold = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.35f) * Mathf.Clamp01((last + 0.7f - t) / 0.35f));
                h.limbs.hand = hold;
                h.limbs.handAt = lever.position + turn * Grip - h.transform.forward * 0.05f + Vector3.up * 0.03f;
                h.limbs.bend = (10f + (1f - high) * 26f) * hold;      // down with the lever: back and knees bend
                h.Seat = -(0.015f + (1f - high) * 0.075f) * hold;
                gone = Mathf.Max(gone - d, 0f);
                _flow = Mathf.MoveTowards(_flow, gone > 0f ? 1f : 0f, d * 5f);
                if (HasBucket) bucket.Fill += _flow * d / 2.9f;
                ShowWater();
            }
            h.limbs.hand = 0f; h.limbs.bend = 0f; h.Seat = 0f;
            _flow = 0f;
            ShowWater();
        }

        public bool HasBucket => bucket.transform.parent == transform && Vector3.Distance(bucket.transform.position, HomeAt) < 0.05f;

        void ShowWater()
        {
            bool on = _flow > 0.02f;
            stream.enabled = on;
            if (on)
            {
                float w = 0.4f + 0.6f * _flow;
                stream.transform.localScale = new Vector3(w, 1f, w);
                if (!water.isPlaying) water.Play();
                water.volume = Mathf.Clamp01(Mathf.Clamp(_flow, 0.05f, 1f) * 2f * Levels.Of(Bus.Sfx));
            }
            else if (water.isPlaying) water.Stop();
        }

        /// water falling in a curve from the spout, as a thin tube
        static Mesh StreamMesh()
        {
            var v = new Vector3[13 * 9]; var n = new Vector3[v.Length]; var uv = new Vector2[v.Length];
            var ix = new int[12 * 8 * 6];
            for (int i = 0; i < 13; i++)
            {
                float t = i / 12f * 0.36f, y = -4.9f * t * t, r = Mathf.Lerp(0.022f, 0.014f, i / 12f);
                for (int k = 0; k < 9; k++)
                {
                    float a = Mathf.PI * 2f * k / 8f;
                    n[i * 9 + k] = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                    v[i * 9 + k] = new Vector3(Mathf.Cos(a) * r, y, -t * 0.35f + Mathf.Sin(a) * r);
                    uv[i * 9 + k] = new Vector2(k / 8f, i / 12f);
                }
            }
            int q = 0;
            for (int i = 0; i < 12; i++)
                for (int k = 0; k < 8; k++)
                {
                    int a = i * 9 + k;
                    ix[q++] = a; ix[q++] = a + 1; ix[q++] = a + 9; ix[q++] = a + 1; ix[q++] = a + 10; ix[q++] = a + 9;
                }
            var m = new Mesh { name = "stream", vertices = v, normals = n, uv = uv, triangles = ix };
            m.UploadMeshData(true);
            return m;
        }
    }
}
