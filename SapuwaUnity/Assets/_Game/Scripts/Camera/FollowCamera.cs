using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace Sapuwa
{
    /// <summary>
    /// Third-person camera. A drag on the free part of the screen (or the right stick) turns it; left alone while Sapuwa
    /// moves, it drifts behind him. An arm keeps it out of walls. Angles in degrees; pitch above 0 looks down.
    /// </summary>
    [DefaultExecutionOrder(200)]
    public class FollowCamera : MonoBehaviour
    {
        const float Height = 1.42f, Distance = 3.7f;
        const float Side = 0.28f;                 // he stands a little left of the middle
        const float Drag = 0.24f;                 // degrees per pixel of the 1080-high canvas
        const float Low = 54.4f, High = -17.2f;   // looking down from above, up from the ground
        const float Rest = 7.45f;
        const float Tight = 1.7f;                 // with less room than this behind him, the camera rises and swings round
        const float TooNear = 0.75f;              // closer than this he would fill the picture, so only his shadow is drawn
        const float Ball = 0.2f;

        public Player target;
        public Camera lens;
        [NonSerialized] public float yaw, pitch = Rest;
        [NonSerialized] public bool finger;       // the screen is being dragged (set by the touch router)
        public bool Framing => _shot;
        public float Room { get; private set; } = Distance;       // metres between him and the camera

        bool _shot;                               // a fixed view for a talk
        float _shotYaw, _shotPitch, _shotFar;
        Vector3 _shotOff, _off;
        float _alone = 9f;                        // seconds since the player last turned the camera
        float _y, _lift, _car, _shake, _length = Distance;
        bool _hidden;

        void Start() => Snap();

        /// at once behind Sapuwa, for a start or a jump to another place
        public void Snap()
        {
            yaw = target.Yaw;
            pitch = Rest;
            _y = target.transform.position.y;
            _off = Vector3.zero;
            Place();
        }

        /// Hold a view while something happens: yaw, pitch, distance, and the middle of the picture in the world.
        /// If a wall or a pole stands there, the view turns to the nearest side that is free.
        public void Frame(float toYaw, float toPitch, float far, Vector3 middle)
        {
            Physics.SyncTransforms();
            float best = 0f, most = SeenFrom(toYaw, toPitch, far, middle);
            for (int k = 0; k < Tries.Length && most <= 0.92f; k++)
            {
                float free = SeenFrom(toYaw + Tries[k], toPitch, far, middle);
                if (free > most + 0.05f) { most = free; best = Tries[k]; }
            }
            _shot = true;
            _shotYaw = toYaw + best; _shotPitch = toPitch; _shotFar = far;
            _shotOff = middle - (target.transform.position + Vector3.up * Height);
        }
        static readonly float[] Tries = { -17, 17, -34, 34, -52, 52, -69, 69, -92, 92, -115, 115 };

        /// 0 to 1: how far back the camera could go there
        static float SeenFrom(float yaw, float pitch, float far, Vector3 middle)
        {
            Vector3 back = Quaternion.Euler(pitch, yaw, 0) * Vector3.back;
            return Physics.SphereCast(middle, 0.16f, back, out var hit, far, Layers.CameraMask, QueryTriggerInteraction.Ignore) ? hit.distance / far : 1f;
        }

        Transform _taken;
        Func<float> _takenFov;

        /// a scene of its own holds the camera, such as the Ludo board
        public void Take(Transform where, Func<float> fov) { _taken = where; _takenFov = fov; lens.nearClipPlane = 0.04f; }

        public void GiveBack()
        {
            _taken = null;
            lens.nearClipPlane = 0.1f;
            lens.fieldOfView = 56f;
            _shot = false;
            Snap();
        }

        public bool Taken => _taken;

        public void Release() { _shot = false; _alone = 0f; }
        public void Ride() => _alone = 9f;
        public void Leave() => _alone = 0f;
        public void Shake(float much) => _shake = Mathf.Max(_shake, much);

        /// a drag in canvas pixels, x to the right and y down
        public void DragBy(Vector2 d) => TurnBy(d * Drag);

        void TurnBy(Vector2 d)
        {
            if (_shot) return;
            yaw = Mathf.Repeat(yaw + d.x + 180f, 360f) - 180f;
            pitch = Mathf.Clamp(pitch + d.y, High, Low);
            _alone = 0f;
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            if (_taken)
            {
                _taken.GetPositionAndRotation(out var at, out var turn);
                lens.transform.SetPositionAndRotation(at, turn);
                lens.fieldOfView = _takenFov();
                return;
            }
            Vector2 look = Steering.Look;
            if (look.magnitude > 0.15f) TurnBy(new Vector2(look.x, -look.y) * (149f * dt));
            if (!finger) _alone += dt; else _alone = 0f;
            float soft = 1f - Mathf.Exp(-dt * 4f);
            _car = Mathf.MoveTowards(_car, target.riding ? 1f : 0f, dt * 1.6f);
            _shake = Mathf.MoveTowards(_shake, 0f, dt * 1.8f);
            _length = Mathf.Lerp(_length, _shot ? _shotFar : Mathf.Lerp(Distance, 5.6f, _car), soft);
            _off = Vector3.Lerp(_off, _shot ? _shotOff : Vector3.zero, soft);
            if (_shot)
            {
                yaw = Mathf.LerpAngle(yaw, _shotYaw, soft);
                pitch = Mathf.Lerp(pitch, _shotPitch, soft);
            }
            else if (_alone > Mathf.Lerp(1f, 0.35f, _car) && target.speed > 0.6f)
            {
                float off = Mathf.DeltaAngle(yaw, target.Yaw);
                // not when he runs at the camera: it would swing round by itself
                if (Mathf.Abs(off) < 137f && Room >= Tight)
                    yaw += off * (1f - Mathf.Exp(-dt * Mathf.Lerp(1.1f, 2.6f, _car) * Mathf.Min(target.speed / 3f, 1f) * Mathf.Clamp01(_alone - 0.35f)));
                pitch = Mathf.Lerp(pitch, Rest + 2.9f * _car, 1f - Mathf.Exp(-dt * 0.8f));
            }
            float squeeze = _shot ? 0f : Mathf.Clamp01(1f - Room / Tight);
            if (squeeze > 0f && !finger) yaw += OpenSide() * Mathf.Rad2Deg * dt * (1.2f + 3f * squeeze);
            _lift = Mathf.Lerp(_lift, squeeze, 1f - Mathf.Exp(-dt * 7f));
            _y = Mathf.Lerp(_y, target.transform.position.y, 1f - Mathf.Exp(-dt * 12f));
            lens.fieldOfView = Mathf.Lerp(lens.fieldOfView, target.speed > 6.2f ? 70f : target.speed > 3f ? 62f : 56f, 1f - Mathf.Exp(-dt * 3f));
            Place();
        }

        /// which way to swing for more room: 1 or -1, or 0 when neither side is better
        float OpenSide()
        {
            float best = 0f, most = Room + 0.25f;
            foreach (float turn in Sides)
            {
                Vector3 back = Quaternion.Euler(pitch, yaw + turn, 0) * Vector3.back;
                float free = Physics.Raycast(transform.position, back, out var hit, Distance, Layers.CameraMask, QueryTriggerInteraction.Ignore) ? hit.distance : Distance;
                if (free > most + 0.1f) { most = free; best = Mathf.Sign(turn); }
            }
            return best;
        }
        static readonly float[] Sides = { -29f, 29f, -63f, 63f };

        void Place()
        {
            Vector3 p = target.transform.position;
            Vector3 at = new Vector3(p.x, _y + Height + 0.45f * _car + 0.12f * _lift, p.z) + _off;
            Quaternion turn = Quaternion.Euler(Mathf.Clamp(pitch + 25.8f * _lift, High, Low), yaw, 0);
            // the arm starts in the middle of his body and slants to the side, so it can never start inside a wall he leans on
            Vector3 arm = turn * new Vector3(Side, 0, -Distance).normalized;
            Room = Physics.SphereCast(at, Ball, arm, out var hit, _length, Layers.CameraMask, QueryTriggerInteraction.Ignore) ? Mathf.Max(hit.distance - 0.05f, 0f) : _length;
            transform.SetPositionAndRotation(at, turn);
            Vector3 shake = new Vector3(Mathf.Sin(_shake * 47f), Mathf.Cos(_shake * 61f), 0) * (_shake * 0.07f);
            lens.transform.SetPositionAndRotation(at + arm * Room + turn * shake, turn);
            bool hide = Room < TooNear;
            if (hide == _hidden) return;
            _hidden = hide;
            foreach (var r in target.hero.body.skins) r.forceRenderingOff = hide;      // his shadow is a thing of its own and stays
        }
    }
}
