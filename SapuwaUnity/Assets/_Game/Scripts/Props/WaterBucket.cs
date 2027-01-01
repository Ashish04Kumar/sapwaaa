using System;
using UnityEngine;

namespace Sapuwa
{
    /// <summary>The steel bucket. Stands somewhere or hangs from Sapuwa's hand. Running with it spills the water.</summary>
    public class WaterBucket : MonoBehaviour
    {
        public const float Enough = 0.5f;
        public const float Handle = 0.285f;       // from its bottom to the grip
        const float SpillRun = 0.45f, SpillSprint = 0.80f;      // share of the bucket lost in a second

        public Transform level;
        public ParticleSystem drops;
        public event Action Spilt;                // too little is left

        float _fill, _swing;
        Player _by;
        bool _warned;

        public float Fill
        {
            get => _fill;
            set
            {
                _fill = Mathf.Clamp01(value);
                bool on = _fill > 0.01f;
                if (level.gameObject.activeSelf != on) level.gameObject.SetActive(on);
                float w = Mathf.Lerp(0.72f, 0.98f, _fill);
                level.localPosition = new Vector3(0, Mathf.Lerp(0.03f, 0.245f, _fill), 0);
                level.localScale = new Vector3(w, 1f, w);
            }
        }

        void Awake() => Fill = 0f;

        public void HangOn(Player p)
        {
            _by = p;
            _warned = false;
            transform.SetParent(p.hero.transform, true);
            p.hero.Posed += Follow;
        }

        public void StandAt(Transform parent, Vector3 at, Quaternion turn)
        {
            if (_by) _by.hero.Posed -= Follow;
            _by = null;
            Emit(false);
            transform.SetParent(parent, true);
            transform.SetPositionAndRotation(at, turn);
        }

        /// under the hand, always upright, swinging a little with the steps
        void Follow()
        {
            var h = _by.hero;
            Vector3 hand = h.transform.InverseTransformPoint(h.HandR.position);
            _swing = Mathf.Lerp(_swing, Mathf.Clamp(_by.speed * 2.6f, 0f, 17f), M.Soft(6f));
            Quaternion tilt = Quaternion.AngleAxis(_swing * Mathf.Sin(Time.time * 9f), Vector3.right);
            transform.SetLocalPositionAndRotation(hand + new Vector3(0, -0.075f, 0) + tilt * new Vector3(0, -Handle, 0), tilt);
        }

        void Update()
        {
            if (!_by) return;
            float rate = _by.speed > 6f ? SpillSprint : _by.speed > 2.4f ? SpillRun : 0f;
            Emit(rate > 0f && _fill > 0.05f);
            if (rate > 0f) Fill -= rate * Time.deltaTime;
            if (_fill < Enough && !_warned) { _warned = true; Spilt?.Invoke(); }
        }

        void Emit(bool on) { var e = drops.emission; if (e.enabled != on) e.enabled = on; }
        void OnDestroy() { if (_by) _by.hero.Posed -= Follow; }
    }
}
