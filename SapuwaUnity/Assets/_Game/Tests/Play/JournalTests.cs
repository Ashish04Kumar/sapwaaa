using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Sapuwa.PlayTests
{
    /// <summary>The journal, playing a mission again, marbles, achievements, chapter cards - and a save game from before all that.</summary>
    class JournalTest : GlassesTest
    {
        protected override void Before()
        {
            // as milestone 3 wrote it: nothing of marbles, clothes or counts
            string old = System.IO.Path.Combine(Application.persistentDataPath, Save.FileName);
            System.IO.File.WriteAllText(old, "{\"version\":1,\"money\":70,\"done\":[\"M01\",\"M02\"],\"tally\":[{\"what\":\"chai\",\"n\":12},{\"what\":\"sheru\",\"n\":1}],\"pots\":[]}");
        }

        async Awaitable Open() { await TapAt(hud.BookAt); await Frames(4); }

        protected override async Awaitable Go()
        {
            var j = hud.journal;
            Check("the old save game is whole", Save.Done("M02") && Save.Tally("chai") == 12 && Missions.IsNew("M03"), $"₹{Save.Money}");
            await Until(() => hud.notices.Text != "", 5f, "the news");
            Check("what was earned long ago is given now", Feats.Has("chai10") && Save.Money == 120 && hud.notices.Text.StartsWith("Chai Premi"), $"{hud.notices.Text}, ₹{Save.Money}");
            await Frames(30); await Snap("j_toast");
            await Open();
            Check("the journal is open, the game stands", j.Shown && Time.timeScale == 0f && AudioListener.pause, Time.timeScale);
            Check("only what he knows", j.Items.Count(i => i.button == "AGAIN") == 2 && j.Items.Any(i => i.right == "NEXT") && j.Items.Count(i => i.title.Contains("???")) == 3, string.Join(" | ", j.Items.Select(i => i.title)));
            await Snap("j_story");
            for (int t = 1; t < 3; t++) { await TapAt(j.TabAt(t).center); Check("tab " + t, j.Tab == t && j.Items.Count > 3, j.Items.Count); await Frames(3); await Snap("j_tab" + t); }
            // the list follows the finger
            Vector2 mid = new(900, 800);
            float was = j.ButtonY(4);
            Down(3, mid); await Frames(2); for (int i = 1; i <= 10; i++) { Move(3, mid - new Vector2(0, 40 * i)); await Frames(1); } Up(3, mid - new Vector2(0, 400)); await Frames(2);
            Check("it scrolls", was - j.ButtonY(4) > 250f, was - j.ButtonY(4)); await Snap("j_scrolled");
            await TapAt(j.TabAt(0).center);
            int again = j.Items.ToList().FindIndex(i => i.button == "AGAIN");
            await TapAt(j.ButtonAt(again).center); await Frames(5);
            Check("once more", !j.Shown && Time.timeScale == 1f && !AudioListener.pause && Missions.Again == "M01" && Missions.IsNew("M01") && Missions.NextGiver() == "bull" && !Missions.IsNew("M03"), Missions.NextGiver());
            await Open();
            Check("it can be cancelled", j.Items[again].button == "CANCEL", j.Items[again].button);
            await TapAt(j.ButtonAt(again).center); await TapAt(j.CloseAt.center); await Frames(3);
            Check("back to the story", !j.Shown && Missions.IsNew("M03"), Missions.NextGiver());

            // marbles
            var m = Object.FindAnyObjectByType<Marbles>();
            Check("thirty marbles", m.all.Length == 30 && m.all.All(x => x.gameObject.activeSelf), m.all.Length);
            int stuck = 0;
            for (int i = 0; i < 30; i++)
            {
                var k = m.all[i]; Vector3 at = k.position;
                if (i < 3)                                            // from a little further, on foot
                {
                    float yaw = 0f;
                    for (; yaw < 360f; yaw += 30f) { Vector3 f = at.Flat() + Vector3.up + M.Yaw(yaw) * Vector3.back * 2.5f; if (!Physics.CheckSphere(f, 0.4f, Layers.SolidMask) && !Physics.SphereCast(f, 0.35f, M.Yaw(yaw) * Vector3.forward, out _, 2.5f, Layers.SolidMask)) break; }
                    Place(at.Flat() + M.Yaw(yaw) * Vector3.back * 2.5f + Vector3.up * 0.1f, yaw); await Frames(15); await Snap("j_kancha" + i);
                    for (int f = 0; f < 120 && k.gameObject.activeSelf; f++) { var v = Towards(at, 1f); Aim(v.x, v.y); await Frames(1); }
                    LetGo();
                }
                else { Place(at.Flat() + Vector3.up * 0.1f, 0f); await Frames(4); }
                if (k.gameObject.activeSelf) { stuck++; Note($"{k.name} at {at} not reached from {p.transform.position}"); }
            }
            await Frames(10);
            Check("all found", stuck == 0 && Save.Tally("kancha") == 30 && Feats.Has("kancha10") && Feats.Has("kancha30") && Save.Money == 320, $"{Save.Tally("kancha")}, ₹{Save.Money}");
            await Frames(60); await Snap("j_king");

            // a chapter begins
            Save.Finish("M03"); Missions.SetNote("");
            Missions.Start("M04"); await Frames(80);
            Check("the card of chapter 2", hud.notices.Chapter == "Sheru Bhai Aaye", hud.notices.Chapter); await Snap("j_chapter");
            await Open();
            Check("nothing else can begin now", j.Items.All(i => i.button == null) && j.Items.Any(i => i.right == "NOW"), ""); await TapAt(j.CloseAt.center);

            // and all that is still there tomorrow
            Save.Write();
            Save.Load();
            Check("the save game keeps it", Save.Tally("kancha") == 30 && Save.Has("k07") && Feats.Has("kancha30"), Save.Tally("kancha"));
        }
    }
}
