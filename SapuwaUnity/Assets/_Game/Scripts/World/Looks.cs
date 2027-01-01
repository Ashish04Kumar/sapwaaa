using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Sapuwa
{
    /// <summary>
    /// The costly beauty, in steps, so that speed always comes first. Quality takes one step away when the phone gets hot or cannot keep up:
    /// 2 = everything; 1 = without the relief of the ground; 0 = without glow and skin light either, as on old phones from the start.
    /// A step that went does not come back in the same game, so nothing ever flickers on and off.
    /// </summary>
    public class Looks : MonoBehaviour
    {
        static readonly int Relief = Shader.PropertyToID("_SapuwaRelief"), A2C = Shader.PropertyToID("_AlphaToMask");
        const string Rich = "SAPUWA_RICH";

        public Volume glow;
        public Texture2D grit;                    // the lane, which is loaded anyway: pattern of dust and mud
        public ParticleSystem motes, leaves, steps;
        public Material[] cutOut;                 // leaves and grass: soft edges where the picture is sampled several times anyway

        public static Looks I { get; private set; }
        public int Level { get; private set; }

        void Awake() { I = this; Shader.SetGlobalTexture("_SapuwaGrit", grit); }

        void Start()
        {
            int tier = QualitySettings.GetQualityLevel();
            Set(tier == 0 ? 0 : tier == 1 ? 1 : 2);
            var m = motes.main; m.maxParticles = tier == 0 ? 10 : tier == 1 ? 22 : 36;
            var l = leaves.main; l.maxParticles = tier == 0 ? 4 : 9;
            if (Application.isEditor) return;                          // there these are the files on disk
            var urp = QualitySettings.renderPipeline as UniversalRenderPipelineAsset;
            foreach (var c in cutOut) c.SetFloat(A2C, urp && urp.msaaSampleCount > 1 ? 1f : 0f);
        }

        void OnDestroy()
        {
            if (I == this) I = null;
            Shader.DisableKeyword(Rich);
        }

        public void Set(int level)
        {
            Level = Mathf.Clamp(level, 0, 2);
            glow.enabled = Level >= 1;
            if (Level >= 1) Shader.EnableKeyword(Rich); else Shader.DisableKeyword(Rich);
            Shader.SetGlobalFloat(Relief, Level >= 2 ? 0.035f : 0f);
        }

        /// one step less; false if there is nothing left to take away
        public bool Less()
        {
            if (Level == 0) return false;
            Set(Level - 1);
            return true;
        }

        void LateUpdate()
        {
            var g = Game.I;
            if (!g) return;
            var eye = g.view.lens.transform;
            motes.transform.position = eye.position + eye.forward * 4.5f;
            var p = g.player.transform.position;
            leaves.transform.position = new Vector3(p.x, p.y + 5.2f, p.z);
            steps.transform.position = p + Vector3.up * 0.04f;
            var e = steps.emission;
            bool dusty = !g.player.riding && g.player.speed > 3f;
            if (e.enabled != dusty) e.enabled = dusty;
        }
    }
}
