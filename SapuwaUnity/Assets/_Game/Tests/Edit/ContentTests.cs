using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Sapuwa.EditorTools;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Sapuwa.Tests
{
    /// <summary>Words, voices, models and the scene: everything there, nothing too heavy.</summary>
    public class ContentTests
    {
        static GameData Data => AssetDatabase.LoadAssetAtPath<GameData>(DataBuilder.Out);

        [Test] public void EveryLineHasVoiceMouthAndLooks()
        {
            foreach (var l in Data.lines)
            {
                Assert.IsTrue(l.voice || l.sound, l.id + " is silent");
                if (!l.voice) continue;
                Assert.IsTrue(l.track.Valid, l.id + " has no mouth timing");
                Assert.AreEqual(l.text.Split(' ').Length, l.track.words.Length, l.id + " word count");
                Assert.AreEqual(l.track.jaw.Length, l.track.wide.Length, l.id);
                Assert.AreEqual(l.track.jaw.Length, l.track.narrow.Length, l.id);
                Assert.Less(Mathf.Abs(l.track.seconds - l.voice.length), 0.35f, $"{l.id}: mouth {l.track.seconds:0.00} s, voice {l.voice.length:0.00} s");
            }
            Assert.GreaterOrEqual(Data.lines.Length, 100);
        }

        /// a line whose speaker nobody plays would be heard, but no mouth would move
        [Test] public void EverySpeakerIsSomebody()
        {
            foreach (var l in Data.lines) CollectionAssert.Contains(new[] { "Sapuwa", "Bholu", Keeper.Name, Sheru.Name, Amma.Name }, l.who, l.id);
            Assert.GreaterOrEqual(Data.lines.Count(l => l.who == Keeper.Name), 17);
            Assert.GreaterOrEqual(Data.lines.Count(l => l.who == Sheru.Name), 17);
        }

        [Test] public void EveryTalkHasItsLines()
        {
            foreach (var t in Data.talks) { Assert.IsNotEmpty(t.versions, t.id); foreach (var v in t.versions) foreach (string id in v.lines) Assert.IsTrue(id[0] == '?' ? Data.choices.Any(c => c.id == id[1..]) : Data.lines.Any(l => l.id == id), t.id + " " + id); }
        }

        [Test] public void MissionsAreInAChain()
        {
            Assert.AreEqual(14, Data.missions.Count(m => !m.game));
            foreach (var m in Data.missions)
            {
                Assert.IsNotEmpty(m.steps, m.id);
                Assert.Greater(m.money, 0, m.id);
                if (!string.IsNullOrEmpty(m.after)) Assert.IsTrue(Data.missions.Any(x => x.id == m.after), m.id);
            }
        }

        /// motions that came later move the bones of the model they belong to, not of another one
        [Test] public void LaterClipsFitTheirModel()
        {
            var files = AssetDatabase.FindAssets("t:Model", new[] { "Assets/_Game/Art/Characters" }).Select(AssetDatabase.GUIDToAssetPath).Where(f => f.EndsWith("_more.fbx")).ToArray();
            Assert.AreEqual(2, files.Length);
            foreach (string f in files)
            {
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(f.Replace("_more.fbx", ".fbx")).transform;
                var clips = AssetDatabase.LoadAllAssetsAtPath(f).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__")).ToArray();
                Assert.IsNotEmpty(clips, f);
                foreach (var c in clips) foreach (var b in AnimationUtility.GetCurveBindings(c)) Assert.IsTrue(model.Find(b.path), $"{f} {c.name}: no {b.path}");
            }
        }

        /// a zero in a clip would wipe the look off a face in every frame
        [Test] public void ClipsLeaveTheFaceAlone()
        {
            foreach (string g in AssetDatabase.FindAssets("t:AnimationClip", new[] { "Assets/_Game/Art/Characters" }))
                foreach (var c in AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath(g)).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__")))
                    Assert.IsFalse(AnimationUtility.GetCurveBindings(c).Any(b => b.propertyName.StartsWith("blendShape")), $"{AssetDatabase.GUIDToAssetPath(g)} {c.name}");
        }

        [Test] public void ScriptsUseOneFileForEachComponent()
        {
            foreach (string f in Directory.GetFiles("Assets/_Game/Scripts", "*.cs", SearchOption.AllDirectories))
                foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(File.ReadAllText(f), @"class (\w+) *: *(MonoBehaviour|ScriptableObject)"))
                    Assert.AreEqual(Path.GetFileNameWithoutExtension(f), m.Groups[1].Value, f);
        }

        [Test] public void PhoneTexturesAreCompressedAndSmallEnough()
        {
            var wrong = new List<string>();
            foreach (string g in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/_Game/Art" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(g);
                if (path.Contains("/Generated/") || AssetImporter.GetAtPath(path) is not TextureImporter i) continue;
                var s = i.GetPlatformTextureSettings("Android");
                bool astc = s.overridden ? s.format.ToString().StartsWith("ASTC") : i.textureCompression != TextureImporterCompression.Uncompressed;
                int size = s.overridden ? s.maxTextureSize : i.maxTextureSize;
                if (!astc || size > 2048 || i.isReadable) wrong.Add($"{path} {s.format} {size} readable {i.isReadable}");
            }
            Assert.IsEmpty(wrong, string.Join("\n", wrong));
        }

        [Test] public void TheSceneIsWhole()
        {
            var scene = EditorSceneManager.OpenScene(WorldBuilder.Scene);
            var all = scene.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<Transform>(true)).ToArray();
            foreach (var t in all) Assert.AreEqual(0, GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject), t.name);
            foreach (var r in all.SelectMany(t => t.GetComponents<Renderer>()))
                foreach (var m in r.sharedMaterials) Assert.IsTrue(m && m.shader && m.shader.isSupported && !m.shader.name.Contains("Error"), r.name + " has a broken material");
            // nothing the scripts need is left empty
            var may = new HashSet<string> { "clip", "stream" };
            foreach (var b in all.SelectMany(t => t.GetComponents<MonoBehaviour>()).Where(b => b.GetType().Namespace == "Sapuwa"))
                foreach (var f in b.GetType().GetFields().Where(f => !f.IsNotSerialized && !f.IsStatic && typeof(Object).IsAssignableFrom(f.FieldType)))
                    Assert.IsTrue((Object)f.GetValue(b), $"{b.name}.{b.GetType().Name}.{f.Name} is empty");
            foreach (var c in all.SelectMany(t => t.GetComponents<MeshCollider>())) Assert.Greater(c.sharedMesh ? c.sharedMesh.vertexCount : 0, 2, c.name + " has no shape to stand on");
            // everything has something to draw, and knows how large its picture lies on it (else streaming loads soft pictures)
            foreach (var f in all.SelectMany(t => t.GetComponents<MeshFilter>()).Where(f => f.GetComponent<MeshRenderer>()))
            {
                if (f.name == "Stream") continue;                         // the water of the pump, made while it flows
                Assert.IsTrue(f.sharedMesh && f.sharedMesh.GetIndexCount(0) > 0, f.name + " is empty");
                if (!AssetDatabase.GetAssetPath(f.sharedMesh).StartsWith(WorldBuilder.Gen)) continue;
                var look = f.GetComponent<Renderer>().sharedMaterial;
                if (!look.HasTexture("_BaseMap") || look.GetTexture("_BaseMap") is not Texture2D { streamingMipmaps: true }) continue;   // the wires have none, the far trees are always loaded whole
                Assert.AreNotEqual(1f, f.sharedMesh.GetUVDistributionMetric(0), f.name + " has no picture size");
            }
            Assert.IsNotNull(LightmapSettings.lightProbes, "no light probes");
            Assert.Greater(LightmapSettings.lightmaps.Length, 0, "no baked light");
            foreach (var m in LightmapSettings.lightmaps)              // as an ordinary picture it loses its bright part, and the phone shows pale houses
            {
                var t = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(m.lightmapColor));
                Assert.AreEqual(TextureImporterType.Lightmap, t.textureType, "baked light imported as an ordinary picture");
                Assert.IsFalse(t.GetPlatformTextureSettings("Android").overridden, "baked light packed by hand for Android");
            }
        }

        /// triangles of the people and animals when they are close
        [TestCase("Sapuwa", 45000)] [TestCase("Bholu", 8000)] [TestCase("Dadaji", 20000)] [TestCase("Sheru", 30000)]
        public void PeopleAreLightEnough(string who, int most)
        {
            var scene = EditorSceneManager.OpenScene(WorldBuilder.Scene);
            var o = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Body>()).First(b => b.name == who);
            var g = o.GetComponentInChildren<LODGroup>().GetLODs();
            long last = long.MaxValue;
            for (int i = 0; i < g.Length; i++)
            {
                long n = g[i].renderers.Sum(r => { var m = ((SkinnedMeshRenderer)r).sharedMesh; long k = 0; for (int s = 0; s < m.subMeshCount; s++) k += m.GetIndexCount(s) / 3; return k; });
                if (i == 0) Assert.LessOrEqual(n, most);
                Assert.Less(n, last, $"level {i} of {who} is not lighter");
                last = n;
            }
        }
    }
}
