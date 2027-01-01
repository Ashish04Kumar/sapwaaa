using System;
using UnityEngine;

namespace Sapuwa
{
    /// <summary>Thirty marbles all over the village. One script looks after all of them; whoever walks over one has it.</summary>
    public class Marbles : MonoBehaviour
    {
        const float Near = 0.95f, Seen = 24f;     // metres

        public Player player;
        public Transform[] all;                   // their names are what the save game keeps
        public AudioSource clink;
        static Marbles _i;
        int _left;
        float _wait;

        public static int Count => _i ? _i.all.Length : 30;

        /// metres to the nearest one that is still there
        public static float Nearest(Vector3 from)
        {
            float near = float.MaxValue;
            if (_i) foreach (var m in _i.all) if (m.gameObject.activeSelf) near = Mathf.Min(near, M.FlatDistance(m.position, from));
            return near;
        }

        void Awake()
        {
            _i = this;
            foreach (var m in all) { bool there = !Save.Has(m.name); m.gameObject.SetActive(there); if (there) _left++; }
        }

        void Update()
        {
            if (_left == 0) return;
            Vector3 me = player.transform.position;
            float turn = Time.deltaTime * 70f;
            bool free = !player.riding && !player.busy;
            for (int i = 0; i < all.Length; i++)
            {
                var m = all[i];
                if (!m.gameObject.activeSelf) continue;
                Vector3 off = m.position - me;
                float far = off.x * off.x + off.z * off.z;
                if (far > Seen * Seen) continue;
                m.Rotate(0f, turn, 0f, Space.World);
                if (free && far < Near * Near) Take(m);
            }
        }

        void Take(Transform m)
        {
            m.gameObject.SetActive(false);
            _left--;
            Save.Found(m.name);
            int n = Save.Tally("kancha");
            clink.transform.position = m.position;
            clink.PlayAt(clink.clip, 2f, 0.05f);
            Game.I.hud.notices.Say("KANCHA", $"{n} / {all.Length}");
            if (n == 1 || n % 5 == 0) Game.I.dialogue.Play("kancha_" + n, true).Forget();
        }
    }
}
