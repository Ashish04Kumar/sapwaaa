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

        [MenuItem("Sapuwa/10 Faces for the subtitles")]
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
            File.WriteAllBytes($"{Dir}{Horns}.png", Loudspeaker().EncodeToPNG());
            AssetDatabase.ImportAsset($"{Dir}{Horns}.png");
            Debug.Log("DATA faces done");
        }

        // nobody ever sees Sarpanch Amma, so her face is the loudspeaker
        const string Horns = "amma";

        static Texture2D Loudspeaker()
        {
            using var s = new Shelf("Props/Mela/Bhompu.fbx");
            return s.Picture(new Vector3(0f, 3.36f, 0f), new Vector3(0.7f, -0.15f, -2.9f), 24f, Size, new Color(0.56f, 0.24f, 0.36f));
        }

        /// what the screen needs; missing ones are only reported, the words work without
        public static Portrait[] All() => People.Select(a => (a.who, a.file)).Append((Amma.Name, Horns)).Select(a =>
        {
            var t = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Dir}{a.Item2}.png");
            if (!t) Debug.LogError("CAST no face of " + a.Item1 + ": run Sapuwa/10 Faces for the subtitles");
            return new Portrait { who = a.Item1, face = t };
        }).ToArray();
    }
}
