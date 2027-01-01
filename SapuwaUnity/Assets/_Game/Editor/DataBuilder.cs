using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

namespace Sapuwa.EditorTools
{
    /// <summary>
    /// Turns the readable files in Assets/_Game/Data into one asset the game loads at once: no text parsing on the phone.
    /// To replace a voice, put Audio/voice/custom/[ID].wav (or .ogg, .mp3) into the project and run this again.
    /// </summary>
    public static class DataBuilder
    {
        public const string Out = "Assets/_Game/Data/GameData.asset", ManifestFile = "Docs/voice_manifest.csv";
        const string Data = "Assets/_Game/Data/", Audio = "Assets/_Game/Audio/";
        static readonly string[] Looks = { "neutral", "grin", "smug", "shocked", "angry", "sad", "scared", "laugh", "peer" };

        static JObject Json(string f) => JObject.Parse(File.ReadAllText(f));
        static IEnumerable<string> Files(string dir) => Directory.GetFiles(Data + dir, "*.json").OrderBy(x => x);

        [MenuItem("Sapuwa/7 Words, voices, missions")]
        public static void Run()
        {
            var d = AssetDatabase.LoadAssetAtPath<GameData>(Out);
            if (!d) { d = ScriptableObject.CreateInstance<GameData>(); AssetDatabase.CreateAsset(d, Out); }
            d.missions = Files("missions").Select(f => Json(f).ToObject<MissionDef>()).ToArray();
            var story = Json(Data + "story.json");
            d.chapters = story["chapters"].ToObject<ChapterDef[]>(); d.feats = story["feats"].ToObject<FeatDef[]>(); d.wear = story["wear"].ToObject<WearDef[]>();
            d.paanShop = Json(Data + "shop/paan_shop.json").ToObject<ShopDef>();
            var lines = new List<DialogueLine>();
            var talks = new List<Talk>();
            var choices = new List<ChoiceDef>();
            int wrong = 0, custom = 0;
            void Bad(string s) { wrong++; Debug.LogError("DATA " + s); }
            foreach (string f in Files("dialogue"))
            {
                var j = Json(f);
                foreach (var p in ((JObject)j["lines"]).Properties())
                {
                    var l = new DialogueLine { id = p.Name, who = (string)p.Value["who"], text = (string)p.Value["text"], say = (string)p.Value["say"] ?? "", gesture = (string)p.Value["gesture"] ?? "" };
                    l.looks = (p.Value["look"] ?? new JArray()).Select(x => ((string)x).Split('@')).Select(x => new LookCue { look = x[0], word = int.Parse(x[1]) }).ToArray();
                    foreach (var c in l.looks) if (!Looks.Contains(c.look)) Bad($"{l.id}: no look {c.look}");
                    if (lines.Any(x => x.id == l.id)) Bad("two lines called " + l.id);
                    if (p.Value["sound"] != null)
                    {
                        string s = (string)p.Value["sound"];
                        l.sound = AssetDatabase.LoadAssetAtPath<AudioClip>($"{Audio}sfx/{s}.wav");
                        l.hard = s == "bull_long";
                        if (!l.sound) Bad($"{l.id}: no sound {s}");
                    }
                    l.voice = Voice("custom", l.id);
                    l.custom = l.voice;
                    if (l.custom) custom++;
                    else l.voice = Voice("generated", l.id);
                    if (!l.voice && !l.sound) Bad($"{l.id}: no voice");
                    string t = $"{Data}performance/{l.id}.json";
                    var timing = File.Exists(t) ? Json(t) : new JObject();
                    l.track = timing.ToObject<PerformanceTrack>();
                    if (l.custom && (string)timing["voice"] == "custom")         // already fitted, see KeepFitted
                    {
                        float k = l.voice.length / l.track.seconds;
                        if (Mathf.Abs(k - 1f) > 0.02f)                           // yet another recording: stretched evenly
                        {
                            l.track.fps /= k; l.track.seconds = l.voice.length;
                            l.track.words = l.track.words.Select(w => w * k).ToArray();
                            Debug.LogWarning($"DATA {l.id}: another recording than the fitted one, mouth only stretched evenly");
                        }
                    }
                    else if (l.custom && l.track.Valid && Voice("generated", l.id) is AudioClip first)
                    {
                        l.track = VoiceFitter.Fit(l.track, first, l.voice);
                        l.voice = Voice("custom", l.id);                         // it was read again meanwhile
                        Debug.Log($"DATA {l.id}: your recording, {l.voice.length:0.00} s instead of {first.length:0.00} s, mouth and looks fitted to it");
                    }
                    if (l.voice && !l.track.Valid) Bad($"{l.id}: no mouth timing");
                    if (l.track.seconds <= 0f && l.sound) l.track.seconds = l.sound.length;
                    lines.Add(l);
                }
                foreach (var p in ((JObject)j["talks"]).Properties())
                {
                    if (talks.Any(x => x.id == p.Name)) Bad("two talks called " + p.Name);
                    var t = new Talk { id = p.Name, versions = p.Value.Select(v => new TalkVersion { lines = v.Select(x => (string)x).ToArray() }).ToArray() };
                    // "rank" of the file counts for all its talks, "rules" for a single one
                    var rule = j["rules"]?[p.Name];
                    string rank = (string)(rule?["rank"] ?? j["rank"] ?? "interaction");
                    if (!System.Enum.TryParse(rank, true, out t.rank)) Bad($"{t.id}: no rank {rank}");
                    t.cooldown = (float?)rule?["cooldown"] ?? 0f;
                    t.patience = (float?)rule?["patience"] ?? (t.rank == Rank.Story ? 8f : t.rank == Rank.Mission ? 2.5f : 0f);
                    talks.Add(t);
                }
                foreach (var p in ((JObject)j["rules"] ?? new JObject()).Properties()) if (j["talks"][p.Name] == null) Bad("rules for a talk that is not there: " + p.Name);
                foreach (var p in ((JObject)j["choices"] ?? new JObject()).Properties()) choices.Add(new ChoiceDef { id = p.Name, options = p.Value.ToObject<ChoiceOption[]>() });
            }
            foreach (var t in talks) foreach (var v in t.versions) for (int i = 0; i < v.lines.Length; i++)
            {
                string id = v.lines[i];
                if (id[0] != '?') { if (lines.All(l => l.id != id)) Bad($"{t.id}: no line {id}"); }
                else if (i < v.lines.Length - 1) Bad($"{t.id}: words after the choice {id} would never be heard");
                else if (choices.All(c => c.id != id[1..])) Bad($"{t.id}: no choice {id[1..]}");
            }
            foreach (var c in choices)
            {
                if (c.options.Length is < 2 or > 3) Bad($"choice {c.id} has {c.options.Length} answers, the screen has room for three");
                foreach (var o in c.options) if (talks.All(t => t.id != o.then)) Bad($"choice {c.id}: no talk {o.then}");
            }
            d.lines = lines.ToArray();
            d.talks = talks.ToArray();
            d.choices = choices.ToArray();
            EditorUtility.SetDirty(d);
            AssetDatabase.SaveAssets();
            Manifest(lines);
            Debug.Log($"DATA {lines.Count} lines ({custom} with your own voice), {talks.Count} talks, {d.missions.Length} missions, {d.paanShop.items.Length} goods, {wrong} mistakes");
        }

        /// Docs/voice_manifest.csv: which line has which voice, for whoever records or makes the final ones
        static void Manifest(List<DialogueLine> lines)
        {
            var s = new System.Text.StringBuilder("id,who,language,state,seconds,file,text,say\n");
            string Q(string x) => "\"" + x.Replace("\"", "\"\"") + "\"";
            foreach (var l in lines)
            {
                var c = l.voice ? l.voice : l.sound;
                s.Append(string.Join(",", l.id, Q(l.who), l.voice || !l.sound ? "hi" : "", !c ? "missing" : l.custom ? "final" : l.voice ? "temporary" : "sound",
                    (c ? c.length : 0f).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture), c ? AssetDatabase.GetAssetPath(c)[Audio.Length..] : "", Q(l.text), Q(l.say))).Append('\n');
            }
            Directory.CreateDirectory("Docs");
            string now = s.ToString();
            if (!File.Exists(ManifestFile) || File.ReadAllText(ManifestFile) != now) File.WriteAllText(ManifestFile, now);
        }

        /// Writes the timing fitted to your own voices into Data/performance. After that the temporary voices of these lines are not needed any more.
        public static void KeepFitted()
        {
            int n = 0;
            foreach (var l in AssetDatabase.LoadAssetAtPath<GameData>(Out).lines.Where(l => l.custom && l.track.Valid))
            {
                string t = $"{Data}performance/{l.id}.json";
                var j = Json(t);
                if ((string)j["voice"] == "custom") continue;
                j["voice"] = "custom"; j["seconds"] = l.track.seconds; j["fps"] = l.track.fps;
                j["words"] = JArray.FromObject(l.track.words); j["jaw"] = JArray.FromObject(l.track.jaw);
                j["wide"] = JArray.FromObject(l.track.wide); j["narrow"] = JArray.FromObject(l.track.narrow);
                File.WriteAllText(t, j.ToString(Newtonsoft.Json.Formatting.None));
                n++;
            }
            Debug.Log($"DATA kept the timing of {n} own voices");
        }

        static AudioClip Voice(string kind, string id) =>
            new[] { ".wav", ".ogg", ".mp3" }.Select(e => AssetDatabase.LoadAssetAtPath<AudioClip>($"{Audio}voice/{kind}/{id}{e}")).FirstOrDefault(c => c);
    }
}
