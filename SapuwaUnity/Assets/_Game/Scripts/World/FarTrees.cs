using UnityEngine;

namespace Sapuwa
{
    /// <summary>
    /// All far trees are cards in one mesh. The few beside the playable ground also have a real model, which takes
    /// over when the camera comes close. A handful is checked each frame, so this costs next to nothing.
    /// </summary>
    public class FarTrees : MonoBehaviour
    {
        public Material cards;
        public Renderer[] real;
        public Vector3[] feet;
        public float near = 24f;
        static readonly int Near = Shader.PropertyToID("_Near");
        Transform _view;
        int _next;

        void OnEnable()
        {
            for (int i = 0; i < real.Length; i++) real[i].enabled = false;
            cards.SetFloat(Near, near);
        }

        void LateUpdate()
        {
            if (!_view)
            {
                if (!Camera.main) return;
                _view = Camera.main.transform;
                for (int i = 0; i < real.Length; i++) Check(i);
            }
            for (int k = 0; k < 12 && real.Length > 0; k++) { _next = (_next + 1) % real.Length; Check(_next); }
        }

        void Check(int i)
        {
            bool on = M.FlatDistance(_view.position, feet[i]) < near + 0.5f;
            if (real[i].enabled != on) real[i].enabled = on;
        }
    }
}
