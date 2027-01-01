using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Sapuwa.EditorTools
{
    /// <summary>The small faces beside the words, taken from the characters themselves. Run again after a new model.</summary>
    public static class Portraits
    {
        const string Dir = "Assets/_Game/UI/Faces/";
        const int Size = 256;

        // who, file, look, colour of the wall behind
        static readonly (string who, string file, string look, Color wall)[] People =
        {
            (Hero.Name, "sapuwa", "smug", new(0.95f, 0.62f, 0.20f)), (Sheru.Name, "sheru", "smug", new(0.25f, 0.55f, 0.62f)),
            (Keeper.Name, "dada", "smug", new(0.52f, 0.62f, 0.30f)), (PerformanceStage.Bull, "bholu", "neutral", new(0.72f, 0.42f, 0.30f)),
        };

        [MenuItem("Sapuwa/6 Faces for the subtitles")]
        public static void Run()
        {
            Directory.CreateDirectory(Dir);
            foreach (var (who, file, look, wall) in People)
            {
                using var stage = new PerformanceStage(who);
                var p = stage.Portrait(look, Size, wall);
                File.WriteAllBytes($"{Dir}{file}.png", p.EncodeToPNG());
                Object.DestroyImmediate(p);
                AssetDatabase.ImportAsset($"{Dir}{file}.png");
            }
            Debug.Log("DATA faces done");
        }

        /// what the screen needs; missing ones are only reported, the words work without
        public static Portrait[] All() => People.Select(a =>
        {
            var t = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Dir}{a.file}.png");
            if (!t) Debug.LogError("CAST no face of " + a.who + ": run Sapuwa/6 Faces for the subtitles");
            return new Portrait { who = a.who, face = t };
        }).ToArray();
    }
}
