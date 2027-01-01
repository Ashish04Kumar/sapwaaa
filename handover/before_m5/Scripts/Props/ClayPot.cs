using System;
using UnityEngine;

namespace Sapuwa
{
    /// <summary>A clay pot that can be carried with both hands, set down, and broken.</summary>
    public class ClayPot : MonoBehaviour
    {
        static readonly Vector3 Hold = new(0, 0.80f, 0.40f);          // its foot, in his own space, while he carries it
        const float Side = 0.175f;                                    // his wrists beside its belly
        const float RunBreaks = 0.9f;                                 // seconds of running before it slips

        public GameObject model;
        public ParticleSystem shards;
        public AudioSource sound;
        public event Action<ClayPot> Broke;
        public bool Whole => model.activeSelf;

        Player _hands;                                                // his hands follow it
        bool _held;
        float _ran;
        int _move;

        public void GuideHands(Player p) => _hands = p;

        public async Awaitable ComeTo(Player p)
        {
            transform.SetParent(p.hero.transform, true);
            _ran = 0f;
            int mine = ++_move;
            Vector3 from = transform.localPosition; Quaternion turn = transform.localRotation;
            await Async.Over(0.45f, k => { if (this && mine == _move) transform.SetLocalPositionAndRotation(Vector3.Lerp(from, Hold, k), Quaternion.Slerp(turn, Quaternion.identity, k)); });
            if (!this || mine != _move) return;
            _held = true;
            _hands = null;
        }

        public async Awaitable GoTo(Transform parent, Vector3 at, Quaternion to, float time)
        {
            _held = false;
            transform.SetParent(parent, true);
            int mine = ++_move;
            Vector3 from = transform.position; Quaternion turn = transform.rotation;
            await Async.Over(time, k => { if (this && mine == _move) transform.SetPositionAndRotation(Vector3.Lerp(from, at, k), Quaternion.Slerp(turn, to, k)); });
        }

        void Update()
        {
            if (_hands)
            {
                var h = _hands.hero.transform;
                Vector3 across = h.right * Side, at = transform.position + Vector3.up * 0.15f - h.forward * 0.10f;
                _hands.hero.limbs.handAt = at + across;
                _hands.hero.limbs.handLAt = at - across;
            }
            if (!_held) return;
            _ran = Game.I.player.speed > 2.4f ? _ran + Time.deltaTime : 0f;
            if (_ran > RunBreaks) Break();
        }

        public void Break()
        {
            if (!Whole) return;
            _move++;
            var p = Game.I.player;
            if (p.carrying == this)
            {
                p.carrying = null;
                Async.To(1f, 0f, 0.25f, v => p.hero.limbs.hold = v, Ease.Linear).Forget();
                p.hero.ShowLook("shocked");
            }
            transform.SetParent(null, true);
            _held = false;
            _hands = null;
            model.SetActive(false);
            shards.Play();
            sound.PlayAt(sound.clip, 0f, 0.08f);
            Broke?.Invoke(this);
            Destroy(gameObject, 2.4f);
        }
    }
}
