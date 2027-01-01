using System.Linq;
using NUnit.Framework;
using Sapuwa.EditorTools;
using UnityEditor;
using UnityEngine;

namespace Sapuwa.Tests
{
    /// <summary>A new recording under the same id: mouth, words and looks must follow it.</summary>
    public class VoiceTests
    {
        /// the same line spoken slower and with a pause in front: the words must come later by as much
        [Test] public void TheMouthFollowsASlowerRecording()
        {
            var data = AssetDatabase.LoadAssetAtPath<GameData>(DataBuilder.Out);
            var line = data.lines.Where(l => l.voice && l.track.words.Length >= 5).OrderByDescending(l => l.voice.length).First();
            string path = AssetDatabase.GetAssetPath(line.voice);
            float[] loud = VoiceFitter.Loudness(line.voice);
            var voice = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            const float Pause = 0.4f, Slower = 1.2f;
            int rate = 16000, n = (int)((voice.length * Slower + Pause) * rate);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (i / (float)rate - Pause) / Slower * 50f;
                if (t >= 0 && t < loud.Length - 1) d[i] = Mathf.Lerp(loud[(int)t], loud[(int)t + 1], t - (int)t) * 0.8f * Mathf.Sin(i * 0.12f);
            }
            var slow = AudioClip.Create("slow", n, 1, rate, false);
            slow.SetData(d, 0);
            var fit = VoiceFitter.Fit(line.track, voice, slow);
            Assert.AreEqual(slow.length, fit.seconds, 0.01f);
            float worst = 0f;
            for (int i = 0; i < line.track.words.Length; i++) worst = Mathf.Max(worst, Mathf.Abs(fit.words[i] - (line.track.words[i] * Slower + (i == 0 && line.track.words[i] < 0.05f ? fit.words[i] : Pause))));
            Debug.Log($"{line.id}: worst word {worst:0.00} s off");
            Assert.Less(worst, 0.25f);
            Assert.Greater(fit.jaw.Max(), line.track.jaw.Max() * 0.6f);
        }

        /// a file in the folder for own recordings is all it takes; away with it, and the temporary voice is back
        [Test] public void OwnRecordingsAreFoundAndCanBeTakenBack()
        {
            var before = AssetDatabase.LoadAssetAtPath<GameData>(DataBuilder.Out).lines.First(l => l.voice && !l.custom);
            string id = before.id, mine = $"Assets/_Game/Audio/voice/custom/{id}.ogg";
            Assert.IsFalse(System.IO.File.Exists(mine));
            float[] words = before.track.words.ToArray();
            try
            {
                System.IO.File.Copy(AssetDatabase.GetAssetPath(before.voice), mine);
                AssetDatabase.ImportAsset(mine);
                DataBuilder.Run();
                var now = AssetDatabase.LoadAssetAtPath<GameData>(DataBuilder.Out).lines.First(l => l.id == id);
                Assert.IsTrue(now.custom);
                Assert.AreEqual(mine, AssetDatabase.GetAssetPath(now.voice));
                Assert.AreEqual(words.Length, now.track.words.Length);
                for (int i = 0; i < words.Length; i++) Assert.AreEqual(words[i], now.track.words[i], 0.06f, "word " + i);
            }
            finally { AssetDatabase.DeleteAsset(mine); DataBuilder.Run(); }
            var after = AssetDatabase.LoadAssetAtPath<GameData>(DataBuilder.Out).lines.First(l => l.id == id);
            Assert.IsFalse(after.custom);
            CollectionAssert.AreEqual(words, after.track.words);
        }
    }
}
