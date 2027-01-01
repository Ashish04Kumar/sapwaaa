using UnityEngine;

namespace Sapuwa
{
    /// <summary>A hen or the rooster: walks, pecks, flaps and flies in a bow. Moved by code, no bones.</summary>
    public class Bird : MonoBehaviour
    {
        const float Hip = 0.155f, Stride = 7.5f;
        static readonly Vector3 Neck = new(0, 0.25f, 0.11f);

        public Transform body, head, left, right; // the head turns round the neck
        public AudioSource voice;

        internal float speed, peck, flap;         // metres per second; 1 = pecks, 1 = frightened
        float _step, _t, _look, _lookAt, _next;

        void OnEnable() => _t = transform.position.x * 3.7f;

        /// "k-k-kaaa"
        public void Cry(float pitch = 1f) { if (voice && !voice.isPlaying) { voice.pitch = pitch * Random.Range(0.94f, 1.06f); voice.Play(); } }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            _t += dt;
            _step += speed * dt * Stride * 2f;
            float go = Mathf.Clamp01(speed / 0.6f), swing = Mathf.Sin(_step) * Mathf.Lerp(18f, 42f, speed / 5f) * go;
            left.localRotation = Quaternion.Euler(swing, 0, 0);
            right.localRotation = Quaternion.Euler(-swing, 0, 0);
            float bob = Mathf.Abs(Mathf.Sin(_step)) * 0.014f * go;
            body.localPosition = new Vector3(0, bob, 0);
            body.localRotation = Quaternion.Euler(peck * 20f - flap * 10f, 0, Mathf.Sin(_t * 38f) * 9f * flap + Mathf.Sin(_step) * 4f * go);
            if (_t > _next) { _next = _t + Random.Range(0.5f, 1.8f); _lookAt = Random.Range(-45f, 45f) * (1f - go); }      // a hen looks here, then there
            _look = Mathf.MoveTowards(_look, _lookAt, 400f * dt);
            float dip = peck * (70f + 24f * Mathf.Sin(_t * 15f));
            Quaternion turn = Quaternion.Euler(dip, _look * (1f - peck), 0);
            // while it walks the head stays behind and jumps ahead again
            Vector3 jerk = new(0, bob, Mathf.Repeat(_step / Mathf.PI, 1f) < 0.7f ? -0.012f * go : 0.014f * go);
            head.SetLocalPositionAndRotation(Neck + jerk - turn * Neck + body.localRotation * Vector3.zero, turn);
        }

        /// through the air to somewhere
        public async Awaitable Fly(Vector3 to, float high, float time)
        {
            Vector3 from = transform.position;
            float yaw = M.Yaw((to - from).Flat());
            speed = 0f; peck = 0f;
            await Async.Over(time, k =>
            {
                flap = 1f;
                transform.SetPositionAndRotation(Vector3.Lerp(from, to, k) + Vector3.up * (4f * high * k * (1f - k)), Quaternion.Euler(-25f + 50f * k, yaw + 360f * k, 0));
            }, Ease.Linear);
            flap = 0f;
            transform.rotation = M.Yaw(yaw);
        }
    }
}
