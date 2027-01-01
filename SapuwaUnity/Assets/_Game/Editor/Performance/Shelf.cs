using System;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Sapuwa.EditorTools
{
    /// <summary>A thing before a plain wall, photographed for the screen.</summary>
    public sealed class Shelf : IDisposable
    {
        readonly PreviewRenderUtility _view = new();
        readonly GameObject _thing;

        public Shelf(string model)
        {
            _thing = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Art/" + model));
            _view.AddSingleGO(_thing);
            _view.lights[0].intensity = 1.6f; _view.lights[0].transform.rotation = Quaternion.Euler(35f, 25f, 0f);
            _view.lights[1].intensity = 0.7f; _view.lights[1].transform.rotation = Quaternion.Euler(10f, -50f, 0f);
            _view.ambientColor = new Color(0.45f, 0.45f, 0.48f);
        }

        public Texture2D Picture(Vector3 middle, Vector3 from, float fov, int size, Color wall)
        {
            var c = _view.camera;
            c.fieldOfView = fov; c.nearClipPlane = 0.05f; c.farClipPlane = 30f;
            c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = wall;
            c.transform.SetPositionAndRotation(middle + from, Quaternion.LookRotation(-from));
            bool later = ShaderUtil.allowAsyncCompilation;
            ShaderUtil.allowAsyncCompilation = false;
            Object.DestroyImmediate(Take(64));                        // the first picture comes without the right materials
            var big = Take(size * 2);
            ShaderUtil.allowAsyncCompilation = later;
            var t = RenderTexture.GetTemporary(size, size, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(big, t);
            Object.DestroyImmediate(big);
            var p = new Texture2D(size, size, TextureFormat.RGB24, false);
            RenderTexture.active = t;
            p.ReadPixels(new Rect(0, 0, size, size), 0, 0);
            p.Apply();
            RenderTexture.active = null;
            RenderTexture.ReleaseTemporary(t);
            return p;
        }

        Texture2D Take(int size)
        {
            _view.BeginStaticPreview(new Rect(0, 0, size, size));
            _view.camera.aspect = 1f;
            _view.Render(true);
            return _view.EndStaticPreview();
        }

        public void Dispose() { Object.DestroyImmediate(_thing); _view.Cleanup(); }
    }
}
