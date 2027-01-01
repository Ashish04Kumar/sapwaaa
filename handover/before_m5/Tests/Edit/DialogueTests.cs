using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Sapuwa.EditorTools;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Sapuwa.Tests
{
    /// <summary>Rules of the talks, and the tools that show and change a performance.</summary>
    public class DialogueTests
    {
        static GameData Data => AssetDatabase.LoadAssetAtPath<GameData>(DataBuilder.Out);

        [TestCase(2)] [TestCase(3)] [TestCase(4)] [TestCase(7)]
        public void VersionsComeInOrderThenShuffledNeverTwiceRunning(int count)
        {
            foreach (string talk in new[] { "sheru", "idle", "pump" })
            {
                var all = Enumerable.Range(0, count * 40).Select(n => Turns.Version(talk, n, count)).ToArray();
                CollectionAssert.AreEqual(Enumerable.Range(0, count), all.Take(count), "first in the written order");
                for (int r = 0; r < 40; r++) CollectionAssert.AreEquivalent(Enumerable.Range(0, count), all.Skip(r * count).Take(count), "every round holds each one once");
                for (int i = 1; i < all.Length; i++) Assert.AreNotEqual(all[i - 1], all[i], $"{talk} {i}: the same twice running");
                if (count > 2) Assert.Greater(Enumerable.Range(1, 39).Select(r => string.Join("", all.Skip(r * count).Take(count))).Distinct().Count(), 2, "later rounds differ");
            }
        }

        /// a talk the code asks for but nobody wrote would stop the game in the middle
        [Test] public void EveryTalkTheCodeAsksForExists()
        {
            var there = Data.talks.Select(t => t.id).ToHashSet();
            var asked = new HashSet<string>();
            foreach (string f in Directory.GetFiles("Assets/_Game/Scripts", "*.cs", SearchOption.AllDirectories))
                foreach (Match m in Regex.Matches(File.ReadAllText(f), @"\b(?:Play|Say|Talk|Scene|Word|Room)\((?:[\w.]+, )?""([a-z]\w*)""[,)]")) asked.Add(m.Groups[1].Value);
            asked.ExceptWith(new[] { "talk", "idle_sit" });
            var clips = AssetDatabase.FindAssets("t:AnimationClip", new[] { "Assets/_Game/Art/Characters" }).SelectMany(g => AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath(g))).OfType<AnimationClip>().Select(c => c.name).ToHashSet();
            var none = asked.Where(a => !there.Contains(a) && !clips.Contains(a)).ToArray();
            Assert.Greater(asked.Count, 20);
            Assert.IsEmpty(none, string.Join(" ", none));
        }

        [Test] public void MissionsOutrankSmallTalk()
        {
            foreach (var t in Data.talks.Where(t => Regex.IsMatch(t.id, "^m0[1-8]_"))) Assert.GreaterOrEqual((int)t.rank, (int)Rank.Ambient, t.id);
            Assert.AreEqual(Rank.Mission, Data.Talk("m05_give").rank);
            Assert.AreEqual(Rank.Interaction, Data.Talk("sheru").rank);
            Assert.AreEqual(Rank.Ambient, Data.Talk("idle").rank);
            Assert.Greater(Data.Talk("idle").cooldown, 10f);
        }

        [Test] public void EveryAnswerFitsItsRowAndLeadsSomewhere()
        {
            Assert.GreaterOrEqual(Data.choices.Length, 5);
            foreach (var c in Data.choices)
            {
                Assert.That(c.options.Length, Is.InRange(2, 3), c.id);
                foreach (var o in c.options) { Assert.LessOrEqual(o.label.Length, 24, o.label); Assert.DoesNotThrow(() => Data.Talk(o.then), o.then); }
                Assert.IsTrue(Data.talks.Any(t => t.versions.Any(v => v.lines[^1] == "?" + c.id)), c.id + " is never asked");
            }
        }

        [Test] public void EverybodyHasAFaceForTheSubtitles()
        {
            var scene = EditorSceneManager.OpenScene(WorldBuilder.Scene);
            var hud = scene.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<Hud>(true)).First();
            foreach (string who in Data.lines.Select(l => l.who).Distinct()) Assert.IsTrue(hud.portraits.First(p => p.who == who).face, who);
        }

        [Test] public void TheManifestKnowsEveryLine()
        {
            var lines = File.ReadAllLines(DataBuilder.ManifestFile);
            Assert.AreEqual(Data.lines.Length + 1, lines.Length);
            foreach (var l in Data.lines) Assert.IsTrue(lines.Any(x => x.StartsWith(l.id + ",") && !x.Contains(",missing,")), l.id);
        }

        // --- performance preview --------------------------------------------------------------------

        static DialogueLine Copy(string id) => JsonUtility.FromJson<DialogueLine>(JsonUtility.ToJson(Data.Line(id)));

        /// saving without a change leaves the readable file as it was; a change is found again and touches nothing else
        [Test] public void ALineIsSavedAndOnlyThat()
        {
            string dir = "Temp/performance_test/";
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
            Directory.CreateDirectory(dir + "dialogue"); Directory.CreateDirectory(dir + "performance");
            const string Id = "SHR_ASK_003";
            foreach (string f in new[] { "dialogue/sheru.json", "dialogue/ludo.json", $"performance/{Id}.json" }) File.Copy(PerformanceEdit.Data + f, dir + f);
            string was = File.ReadAllText(dir + "dialogue/sheru.json"), other = File.ReadAllText(dir + "dialogue/ludo.json");
            var e = new PerformanceEdit(Copy(Id), dir);
            e.Save(null);
            Assert.AreEqual(was, File.ReadAllText(dir + "dialogue/sheru.json"));

            e.looks[0] = new LookCue { look = "angry", word = 1 };
            e.gesture = "yes";
            e.Touch();
            float third = e.Track.words[2];
            e.MoveWord(2, third + 0.05f);
            e.Later = 0.1f;
            Assert.IsTrue(e.Changed);
            e.Save(null);
            Assert.IsFalse(e.Changed);
            string now = File.ReadAllText(dir + "dialogue/sheru.json");
            StringAssert.Contains("angry@1", now);
            string[] a = was.Split('\n'), b = now.Split('\n');
            Assert.AreEqual(a.Length, b.Length);
            Assert.AreEqual(2, a.Where((l, i) => l != b[i]).Count(), "only the look and the gesture differ");
            Assert.AreEqual(other, File.ReadAllText(dir + "dialogue/ludo.json"));
            var track = JsonUtility.FromJson<PerformanceTrack>(File.ReadAllText($"{dir}performance/{Id}.json"));
            Assert.AreEqual(third + 0.15f, track.words[2], 0.002f);
            Assert.AreEqual(e.Track.jaw.Length, track.jaw.Length);
            Directory.Delete(dir, true);
        }

        [Test] public void AWordStaysBetweenItsNeighbours()
        {
            var e = new PerformanceEdit(Copy("SHR_ASK_001"));
            e.MoveWord(3, 99f); Assert.AreEqual(e.Track.words[4], e.Track.words[3], 1e-4f);
            e.MoveWord(3, -1f); Assert.AreEqual(e.Track.words[2], e.Track.words[3], 1e-4f);
            e.Back(); Assert.IsFalse(e.Changed);
        }

        /// a mouth that comes too late is found and laid back
        [Test] public void AlignFindsAShiftedMouth()
        {
            var l = Copy("SHR_ASK_001");
            l.voice = Data.Line(l.id).voice;
            var e = new PerformanceEdit(l) { loud = VoiceFitter.Loudness(l.voice) };
            e.Align();
            float good = e.Fits, was = e.Later;
            Assert.Greater(good, 0.4f);
            e.Later = was + 0.2f;
            Assert.Less(e.Fits, good - 0.1f);
            e.Align();
            Assert.AreEqual(was, e.Later, 0.021f);
            Assert.AreEqual(good, e.Fits, 0.02f);
        }

        /// the preview shows the character, and his mouth opens with the voice
        [TestCase("SAP_ASK_001")] [TestCase("SHR_ASK_001")] [TestCase("DAD_PAH_010")]
        public void ThePreviewShowsAMovingMouth(string id)
        {
            var l = Data.Line(id);
            using var s = new PerformanceStage(l.who);
            var e = new PerformanceEdit(l) { gesture = "", looks = new List<LookCue>() };
            int top = System.Array.IndexOf(l.track.jaw, l.track.jaw.Max());
            s.Pose(e, top / l.track.fps);
            float open = s.Jaw;
            var a = s.Still(200, 200).GetPixels32();
            s.Pose(e, l.track.seconds + 0.3f);
            float shut = s.Jaw;
            var b = s.Still(200, 200).GetPixels32();
            Assert.Greater(Mathf.Abs(open - shut), 8f, "degrees of the jaw");
            Assert.Greater(a.Distinct().Count(), 300, "an empty picture");
            Assert.Greater(a.Where((c, i) => Mathf.Abs(c.r - b[i].r) + Mathf.Abs(c.g - b[i].g) + Mathf.Abs(c.b - b[i].b) > 40).Count(), 60, "the picture does not change");
            Assert.IsTrue(EditorSound.Works, "Unity's own preview of sounds has another name now");
        }
    }
}
