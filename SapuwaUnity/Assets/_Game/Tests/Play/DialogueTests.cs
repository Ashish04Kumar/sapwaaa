using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Sapuwa.PlayTests
{
    /// <summary>Who may speak when, answers to choose from, Dada's riddle, faces beside the words, and what he says to himself.</summary>
    class DialogueTest : PlayTest
    {
        Dialogue Talk => Game.I.dialogue;
        Sheru _sheru;
        protected override void Before() { foreach (string m in new[] { "M01", "M02", "M03", "M04", "M05", "M06", "M07", "M08" }) Save.Finish(m); Save.AddMoney(30); Save.AddCount("chai"); Save.AddCount("dada"); Save.AddCount("sheru"); }

        readonly List<string> _heard = new();                 // talks in the order they began
        async Awaitable Hear(string talk, bool casual, List<string> no = null) { if (!await Talk.Play(talk, casual)) no?.Add(talk); }
        async Awaitable Silence(float s = 30f) { await Until(() => !Talk.Running, s, "silence"); await Frames(2); }

        protected override async Awaitable Go()
        {
            _sheru = Object.FindAnyObjectByType<Sheru>();
            Talk.LineStarted += (who, text) => { if (text != "" && (_heard.Count == 0 || _heard[^1] != Talk.LastTalk)) _heard.Add(Talk.LastTalk); };
            Place(new(0.6f, 0, 12.5f), 0); await Frames(10);
            var no = new List<string>();

            // --- who may speak ---
            Hear("m02_broken", true, no).Forget(); await Frames(20);
            Hear("idle", true, no).Forget(); await Frames(3);
            Check("small talk stays silent while a mission speaks", Talk.LastTalk == "m02_broken" && no.SequenceEqual(new[] { "idle" }), string.Join(",", no));
            await Silence();
            Hear("idle", true, no).Forget(); await Frames(20);
            Check("alone it is heard, with his face beside the words", Talk.LastTalk == "idle" && hud.box.FaceShown, hud.box.Words);
            await Snap("d_idle");
            Hear("m02_broken", true, no).Forget(); await Frames(6);
            Check("a mission cuts it short", Talk.LastTalk == "m02_broken" && Talk.Rank == Rank.Mission, Talk.LastTalk);
            await Silence();
            no.Clear();
            Hear("idle", true, no).Forget(); await Frames(3);
            Check("not the same small talk again so soon", !Talk.Running && no.Count == 1, no.Count);

            _heard.Clear();
            Hear("m02_broken", true, no).Forget(); await Frames(5);
            Hear("pump", false, no).Forget(); Hear("m08_pump", false, no).Forget(); await Frames(5);      // two scenes wait, the mission first
            Check("a scene waits for a running word of the same or a higher rank", Talk.LastTalk == "m02_broken", Talk.LastTalk);
            for (int i = 0; i < 60 * 40 && (_heard.Count < 3 || Talk.Running); i++) { await Frames(1); if (Talk.Running && !Talk.Casual && i % 40 == 39) Talk.Next(); }
            Check("then the more important one comes first", _heard.SequenceEqual(new[] { "m02_broken", "m08_pump", "pump" }), string.Join(" ", _heard));
            await Silence();

            // --- answers ---
            await Near(_sheru.spot, 0.9f);
            const string Friend = "sheru_friend";                 // the version that ends with a question comes next
            for (int n = 0; Turns.Version(Friend, n, Game.I.data.Talk(Friend).versions.Length) != 2; n++) Save.Heard(Friend);
            said.Clear();
            await Tap();
            await Until(() => Talk.Question != null, 14f, "the question");
            await Frames(20); await Snap("d_question");
            Check("three answers under the thumb", hud.choice.Shown && hud.choice.Count == 3 && Rects().All(r => r.xMax <= hud.Canvas.x && r.yMax < 1080 && r.height >= 90), string.Join(" ", Rects()));
            Check("no words are hidden by them", said.Count == 1 && Talk.Running, said.Count);
            await TapAt(new Vector2(500, 300)); await Frames(20);
            Check("a tap beside them chooses nothing", Talk.Question != null, "still asking");
            Down(3, hud.choice.RowAt(0).center); await Frames(3); await Snap("d_press"); Move(3, new Vector2(400, 400)); await Frames(2); Up(3, new Vector2(400, 400)); await Frames(5);
            Check("a finger that slides away takes it back", Talk.Question != null, "still asking");
            await TapAt(hud.choice.RowAt(1).center); await Frames(5);
            Check("the answer is spoken by Sapuwa", !hud.choice.Shown && Talk.Chosen == "sheru_shaam_chai" && Talk.Speaker == Hero.Name, said[^1]);
            Check("in a scene there is no face beside the words", !hud.box.FaceShown, "none");
            await Frames(40); await Snap("d_answer");
            await Until(() => !p.busy, 20f, "the end");
            Check("and Sheru has the last word", said.Count == 3 && said[2].StartsWith(Sheru.Name), said[^1]);

            // --- Dada's riddle with the second chai ---
            await Near(shop.spot, 0.6f); await Frames(10); await Tap();
            await Until(() => hud.shop.Shown, 6f); await Silence();
            await TapAt(hud.shop.RowAt(0).center);
            await Until(() => Talk.Question != null, 40f, "the riddle"); await Frames(20); await Snap("d_riddle");
            Check("the list is away while he asks", !hud.shop.Shown && hud.choice.Count == 3 && Save.Money == 20, Save.Money + " left");
            int right = System.Array.FindIndex(Talk.Question.options, o => o.then.StartsWith("paheli_sahi"));
            await TapAt(hud.choice.RowAt(right).center);
            await Until(() => Save.Money == 30, 20f, "the money back");
            Check("the right answer pays the chai", Save.Money == 30 && said[^1].StartsWith(Keeper.Name), said[^1]);
            await Until(() => hud.shop.Shown && !hud.shop.Busy, 5f, "the list");
            await TapAt(hud.shop.leave.Centre);
            await Until(() => !p.busy, 8f); await Silence();

            // --- what he says to himself ---
            said.Clear();
            int His() => said.Count(x => x.StartsWith("Sapuwa"));          // the loudspeaker talks whenever it likes, and he lets it finish
            Place(new(-9.5f, 0.05f, 39f), 0f); await Until(() => His() > 0, 15f, "his words about the tank");
            Check("he sees the water tank for the first time", His() == 1 && Talk.LastTalk == "found_tank", string.Join(" | ", said));
            await Snap("d_tank");
            await Silence();
            Place(new(0.6f, 0, 12.5f), 0); await Frames(40);
            Place(new(-9.5f, 0.05f, 39f), 0f); await Frames(90);
            Check("and says it only once", His() == 1, string.Join(" | ", said));
            await Silence(); string tank = said.First(x => x.StartsWith("Sapuwa"));
            Place(new(0.6f, 0, 20.5f), 0); await Until(() => His() > 1, 60f, "small talk");       // an announcement starts his 25 seconds anew
            Check("left standing he talks to himself", His() == 2 && said.Last(x => x.StartsWith("Sapuwa")) != tank, string.Join(" | ", said));
            await Silence();
        }

        IEnumerable<Rect> Rects() => Enumerable.Range(0, hud.choice.Count).Select(hud.choice.RowAt);
    }
}
