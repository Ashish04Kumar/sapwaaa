using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Sapuwa.EditorTools
{
    /// <summary>A character before a plain wall, without starting the game: body, gesture, look and mouth as at one moment of a line.</summary>
    public sealed class PerformanceStage : IDisposable
    {
        const float Blend = 0.3f;                 // seconds a gesture comes and goes
        public const string Bull = "Bholu";
        public readonly string who;
        readonly PreviewRenderUtility _view = new();
        readonly GameObject _actor;
        readonly Body _body;
        readonly Face _face;                      // Sapuwa and Sheru
        readonly Keeper _keeper;                  // Dada has simpler rules
        readonly Transform[] _bones;
        readonly (Vector3 at, Quaternion turn, Vector3 size)[] _rest, _idle;
        Vector3 _eye, _at;
        float _last = -1f;

        /// name of the object in the scene
        static string Named(string who) => who == Keeper.Name ? "Dadaji" : who;

        public PerformanceStage(string who)
        {
            this.who = who;
            var scene = SceneManager.GetSceneByPath(WorldBuilder.Scene);
            bool mine = !scene.isLoaded;
            if (mine) scene = EditorSceneManager.OpenPreviewScene(WorldBuilder.Scene);
            try
            {
                var from = scene.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<Body>(true)).First(b => b.name == Named(who));
                _actor = Object.Instantiate(from.gameObject);
            }
            finally { if (mine) EditorSceneManager.ClosePreviewScene(scene); }
            foreach (var t in _actor.GetComponentsInChildren<Transform>(true)) t.gameObject.hideFlags = HideFlags.HideAndDontSave;
            foreach (var s in _actor.GetComponentsInChildren<SkinnedMeshRenderer>(true)) s.forceMatrixRecalculationPerRender = true;      // else the skin moves only once in a picture of the editor
            _view.AddSingleGO(_actor);
            _actor.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            _body = _actor.GetComponent<Body>();
            _body.Learn();
            _bones = _body.animator.GetComponentsInChildren<Transform>(true);
            _rest = Array.ConvertAll(_bones, Now);
            _idle = new (Vector3, Quaternion, Vector3)[_bones.Length];
            if (who == Hero.Name) _face = new Face(_body, Face.Sapuwa) { always = true };
            else if (who == Sheru.Name) _face = new Face(_body, Face.Sheru) { always = true };
            else if (_actor.TryGetComponent(out _keeper)) _keeper.Learn();

            Clip("idle")?.SampleAnimation(_body.animator.gameObject, 0.1f);
            if (_face != null || _keeper)
            {
                Vector3 head = _body.Bone("Head").position;
                _at = head + Vector3.up * 0.02f;
                _eye = head + new Vector3(0.42f, 0.10f, 1.75f);
            }
            else { _at = new Vector3(0f, 1.10f, 0.8f); _eye = new Vector3(1.1f, 1.45f, 4.3f); }
            var cam = _view.camera;
            cam.fieldOfView = 30f; cam.nearClipPlane = 0.05f; cam.farClipPlane = 20f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.23f, 0.24f, 0.27f);
            _view.lights[0].intensity = 1.5f; _view.lights[0].transform.rotation = Quaternion.Euler(35f, 205f, 0f);
            _view.lights[1].intensity = 0.7f; _view.lights[1].transform.rotation = Quaternion.Euler(10f, 130f, 0f);
            _view.ambientColor = new Color(0.45f, 0.45f, 0.48f);
            cam.gameObject.AddComponent<UniversalAdditionalCameraData>().antialiasing = AntialiasingMode.FastApproximateAntialiasing;
            bool later = ShaderUtil.allowAsyncCompilation;
            ShaderUtil.allowAsyncCompilation = false;             // else the first pictures come without the right materials
            Object.DestroyImmediate(Still(64, 64));
            ShaderUtil.allowAsyncCompilation = later;
        }

        static (Vector3, Quaternion, Vector3) Now(Transform t) => (t.localPosition, t.localRotation, t.localScale);
        AnimationClip Clip(string n) => string.IsNullOrEmpty(n) ? null : _body.animator.runtimeAnimatorController.animationClips.FirstOrDefault(c => c.name == n);

        /// the gestures this character has
        public string[] Clips => _body.animator.runtimeAnimatorController.animationClips.Select(c => c.name).Distinct().OrderBy(n => n).ToArray();
        /// how far the mouth stands open right now, in degrees of the jaw
        public float Jaw => _face == null && !_keeper ? 0f : Quaternion.Angle(_body.bones[_body.Index("jaw")].local, _body.Bone("jaw").localRotation);

        /// everything as it is at this second of the line
        public void Pose(PerformanceEdit e, float t)
        {
            float dt = t - _last;
            bool jump = dt < 0f || dt > 0.25f;
            _last = t;
            var o = _body.animator.gameObject;
            void Sample(AnimationClip c, float at)
            {
                for (int i = 0; i < _bones.Length; i++) { _bones[i].SetLocalPositionAndRotation(_rest[i].at, _rest[i].turn); _bones[i].localScale = _rest[i].size; }
                c.SampleAnimation(o, c.isLooping ? Mathf.Repeat(at, c.length) : Mathf.Min(at, c.length));
            }
            Sample(Clip("idle"), t);
            var g = Clip(e?.gesture);
            float k = !g ? 0f : Mathf.Min(Mathf.Clamp01(t / Blend), Mathf.Clamp01(((g.isLooping ? e.Track.seconds : g.length) - t) / Blend));
            if (k > 0f)
            {
                for (int i = 0; i < _bones.Length; i++) _idle[i] = Now(_bones[i]);
                Sample(g, t);
                for (int i = 0; i < _bones.Length; i++)
                {
                    _bones[i].SetLocalPositionAndRotation(Vector3.Lerp(_idle[i].at, _bones[i].localPosition, k), Quaternion.Slerp(_idle[i].turn, _bones[i].localRotation, k));
                    _bones[i].localScale = Vector3.Lerp(_idle[i].size, _bones[i].localScale, k);
                }
            }
            string look = "neutral";
            float jaw = 0f, wide = 0f, narrow = 0f, speaks = 0f;
            if (e is { Speaks: true })
            {
                foreach (var c in e.looks) if (t >= From(e, c)) look = c.look;
                e.Track.MouthAt(t, out jaw, out wide, out narrow);
                speaks = t < e.Track.seconds ? 1f : 0f;
            }
            Wear(look, jump, jaw, wide, narrow, speaks, jump ? 0f : dt);
        }

        /// as DialogueLine.LookFrom, but for looks that are not saved yet
        public static float From(PerformanceEdit e, LookCue c)
        {
            int w = Mathf.Min(c.word, e.Track.words.Length - 1);
            return w < 0 ? 0f : e.Track.words[w] - 0.1f;
        }

        void Wear(string look, bool atOnce, float jaw, float wide, float narrow, float speaks, float dt)
        {
            if (_face != null)
            {
                _face.Show(look, atOnce);
                _face.jaw = jaw; _face.wide = wide; _face.narrow = narrow; _face.speaking = speaks;
                _face.Pose(dt);
            }
            else if (_keeper)
            {
                _keeper.ShowLook(look);
                _keeper.SayMouth(jaw, wide, narrow);
                _keeper.Pose(atOnce ? 2f : dt, _last, true, new Vector3(0.4f, 0f, 1.75f), 1.75f);
            }
        }

        public Texture Picture(Rect at)
        {
            _view.BeginPreview(at, GUIStyle.none);
            Draw(at.width / Mathf.Max(at.height, 1f));
            return _view.EndPreview();
        }

        /// only the face, for the small round picture beside the words
        public Texture2D Portrait(string look, int size, Color wall)
        {
            Clip("idle").SampleAnimation(_body.animator.gameObject, 0.1f);
            Wear(look, true, 0f, 0f, 0f, 0f, 0f);
            var (eye, at, fov) = (_eye, _at, _view.camera.fieldOfView);
            if (who == Bull) { _at = new Vector3(0f, 1.24f, 1.0f); _eye = new Vector3(0.9f, 1.35f, 4.2f); _view.camera.fieldOfView = 20f; }
            else { _at = _body.Bone("Head").position + Vector3.up * 0.075f; _eye = _at + new Vector3(0.30f, 0.02f, 1.75f); _view.camera.fieldOfView = 17f; }
            _view.camera.backgroundColor = wall;
            var big = Still(size * 4, size * 4);                   // four times as large and then made small: smooth edges
            var small = RenderTexture.GetTemporary(size * 2, size * 2, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var least = RenderTexture.GetTemporary(size, size, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(big, small); Graphics.Blit(small, least);
            Object.DestroyImmediate(big);
            var p = new Texture2D(size, size, TextureFormat.RGB24, false);
            RenderTexture.active = least;
            p.ReadPixels(new Rect(0, 0, size, size), 0, 0);
            p.Apply();
            RenderTexture.active = null;
            RenderTexture.ReleaseTemporary(small); RenderTexture.ReleaseTemporary(least);
            (_eye, _at, _view.camera.fieldOfView) = (eye, at, fov);
            return p;
        }

        public Texture2D Still(int wide, int high)
        {
            _view.BeginStaticPreview(new Rect(0, 0, wide, high));
            Draw(wide / (float)high);
            return _view.EndStaticPreview();
        }

        void Draw(float aspect)
        {
            var cam = _view.camera;
            cam.aspect = aspect;
            cam.transform.SetPositionAndRotation(_eye, Quaternion.LookRotation(_at - _eye));
            _view.Render(true);
        }

        public void Dispose()
        {
            if (_actor) Object.DestroyImmediate(_actor);
            _view.Cleanup();
        }
    }
}
