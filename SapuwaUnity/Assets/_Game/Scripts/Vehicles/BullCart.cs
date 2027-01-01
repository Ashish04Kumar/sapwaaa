using UnityEngine;

namespace Sapuwa
{
    /// <summary>
    /// Bholu before the cart, and Sheru standing on it like a king. It follows a race track: the cart is drawn behind him as a
    /// trailer, and he keeps clear of the rickshaw where there is room.
    /// </summary>
    public class BullCart : MonoBehaviour
    {
        const float Hitch = 1.05f, Long = 2.3f;   // metres: from his middle to the yoke behind him, from there to the middle of the cart
        const float Gain = 3.2f, Slow = 7f;       // metres per second, in one second
        const float Grip = 5.2f;                  // how fast round a bend
        const float Wheel = 0.3f;

        public Bull bull;
        public Sheru sheru;
        public Transform cart, deck;              // the cart looks where it goes; where Sheru stands
        public Transform[] wheels;
        public Mover[] solid;                     // the cart, and Bholu while he runs
        public Transform under;                   // goes where Bholu goes and carries his solid part

        internal float _s, _v, _side;
        internal bool Out => gameObject.activeSelf;
        RaceTrack _track;
        Collider[] _own;                          // his, when he stands at home
        Vector3 _homeAt; float _homeYaw, _spin;
        Quaternion[] _rest;

        /// out of the dark: to the line, s metres after it, "side" metres to the right of the middle
        public void Line(RaceTrack track, float s, float side)
        {
            if (!Out)
            {
                _homeAt = bull.transform.position; _homeYaw = bull.Yaw;
                _own ??= bull.GetComponentsInChildren<Collider>();
                if (_rest == null) { _rest = new Quaternion[wheels.Length]; for (int i = 0; i < wheels.Length; i++) _rest[i] = wheels[i].localRotation; }
                gameObject.SetActive(true);
                foreach (var c in _own) c.enabled = false;
                bull.spot.usable = false;
                sheru.taken = true;
                sheru.solid.enabled = sheru.spot.usable = false;
            }
            _track = track;
            _s = s; _v = 0f; _side = side;
            float yaw = track.YawAt(s);
            Vector3 at = track.At(s) + M.Yaw(yaw) * Vector3.right * side;
            bull.PutAt(at, yaw);
            cart.SetPositionAndRotation(at - M.Yaw(yaw) * Vector3.forward * (Hitch + Long), M.Yaw(yaw));
            Lay();
            sheru.transform.SetParent(deck, false);
            sheru.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            sheru.Show("fold_arms", 0f);
        }

        /// in the dark again: everybody home
        public void Home()
        {
            if (!Out) return;
            sheru.Leave();
            sheru.BeHome();
            bull.nod = 0f;
            bull.PutAt(_homeAt, _homeYaw);
            bull.spot.usable = true;
            foreach (var c in _own) c.enabled = true;
            gameObject.SetActive(false);
        }

        /// one step; top: as fast as he may run now
        public void Run(float dt, float top, AutoRickshaw auto)
        {
            Transform him = bull.transform;
            Vector3 car = him.InverseTransformPoint(auto.transform.position);
            bool beside = car.z > -6.5f && car.z < 6.5f;
            float free = Mathf.Max(Mathf.Min(_track.RoomAt(_s), _track.RoomAt(_s + 3f)) - 0.95f, 0f);
            float want = beside && Mathf.Abs(car.x) < 2.6f ? (car.x > 0f ? -1.3f : 1.3f) : 0f;
            _side = Mathf.MoveTowards(_side, Mathf.Clamp(want + (want == 0f ? 0f : _side * 0.3f), -free, free), 1.5f * dt);
            float goal = Mathf.Min(top, _track.Bend(_s, Grip));
            if (car.z > 0f && car.z < 4.4f && Mathf.Abs(car.x) < 1.35f) goal = Mathf.Min(goal, Mathf.Max(auto.speed * 0.85f, 0f));       // right behind it
            _v = Mathf.MoveTowards(_v, goal, (goal > _v ? Gain : Slow) * dt);
            _s += _v * dt;
            float yaw = _track.YawAt(_s);
            Vector3 was = him.position;
            bull.Trot(_track.At(_s) + M.Yaw(yaw) * Vector3.right * _side, Mathf.LerpAngle(bull.Yaw, yaw, 1f - Mathf.Exp(-dt * 9f)), _v);
            Lay();
            _spin = Mathf.Repeat(_spin + _v * dt / Wheel * Mathf.Rad2Deg, 360f);
            for (int i = 0; i < wheels.Length; i++) wheels[i].localRotation = Quaternion.AngleAxis(_spin, Vector3.right) * _rest[i];
            Vector3 go = dt > 0f ? (him.position - was) / dt : Vector3.zero;
            foreach (var m in solid) m.velocity = go;
        }

        /// the cart behind him
        void Lay()
        {
            Transform him = bull.transform;
            Vector3 yoke = him.position - him.forward * Hitch, back = (cart.position - yoke).Flat();
            if (back.sqrMagnitude < 0.01f) back = -him.forward;
            Vector3 at = yoke + back.normalized * Long;
            at.y = _track.At(_s - Hitch - Long).y;
            cart.SetPositionAndRotation(at, M.Yaw(M.Yaw(-back)));
            under.SetPositionAndRotation(him.position, him.rotation);
        }
    }
}
