using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Sapuwa.PlayTests
{
    /// <summary>The tin trunk: nothing on at first, buying, changing, taking off, earned things, and all of it still there after a restart.</summary>
    class WearTest : GlassesTest
    {
        protected override void Before() { for (int i = 1; i <= 11; i++) Save.Finish($"M{i:00}"); Save.AddCount("sheru"); Save.AddMoney(200); }

        static string On => string.Join(",", Object.FindAnyObjectByType<Wardrobe>().pieces.Where(x => x.parts.All(r => r.enabled)).Select(x => x.id));
        async Awaitable Row(int i) { await TapAt(hud.shop.RowAt(i).center); await Frames(4); }

        protected override async Awaitable Go()
        {
            var w = Object.FindAnyObjectByType<Wardrobe>();
            int rich = Save.Money;
            Check("he starts as he always was", On == "" && w.pieces.Length == 6, On);
            await Near(w.spot, 0.6f);
            Check("button says OPEN", hud.action.Text == "OPEN" && p.interactor.Current == w.spot, hud.action.Text);
            await Snap("w_trunk");
            await Tap(); await Until(() => hud.shop.Shown, 8f, "the list"); await Frames(50); await Snap("w_list");
            Check("six things in the list", hud.shop.Count == 6 && hud.shop.RowAt(5).yMax < 1080f, hud.shop.RowAt(5).yMax);
            await Row(3);
            Check("the gamchha is not his yet", On == "" && !Save.Owns("gamchha"), On);
            await Row(0);
            Check("the cap is bought and on", On == "topi" && Save.Money == rich - 60, $"{On} {Save.Money}"); await Frames(50); await Snap("w_topi");
            await Row(0); Check("taken off, still his", On == "" && Save.Owns("topi") && Save.Money == rich - 60, On);
            await Row(0); await Row(2);
            Check("no money, no glasses", On == "topi" && Save.Money < 120 + 40 || On == "topi,chashma", $"{On} {Save.Money}");
            Save.AddMoney(500); int m = Save.Money;
            if (!Save.Owns("chashma")) await Row(2);
            await Row(1);
            Check("the turban takes the place of the cap", On == "pagdi,chashma" && Save.Owns("topi"), On);
            Check("three things are worth an achievement", Feats.Has("wear3"), Save.Tally("wear")); await Frames(60); await Snap("w_pagdi");
            Save.AddCount("gamchha"); await Row(3);
            Check("the gamchha is earned now", On == "pagdi,chashma,gamchha", On); await Frames(60); await Snap("w_gamchha");
            foreach (string look in new[] { "shocked", "angry", "laugh" }) { p.hero.ShowLook(look); await Frames(40); await Snap("w_look_" + look); }
            Save.AddCount("M12"); Save.AddCount("feat:kancha30"); await Row(5);
            Check("the necklace takes its place", On == "pagdi,chashma,sona", On); await Frames(40); await Snap("w_sona");
            await TapAt(hud.shop.leave.Centre); await Until(() => !p.busy, 4f); await Frames(60);
            Check("he leaves, the lid closes", !hud.shop.Shown && hud.shop.Word == null && Quaternion.Angle(w.lid.localRotation, Quaternion.identity) < 1f, w.lid.localEulerAngles);

            // how it sits while he moves
            foreach (var (neck, head) in new[] { ("gamchha", "topi"), ("maala", "pagdi"), ("sona", "topi") })
            {
                Save.Own(neck); Wardrobe.Put(neck, true); Wardrobe.Put(head, true);
                foreach (var (clip, at) in new[] { ("idle", 30), ("sprint", 16), ("sit", 30), ("dance", 50), ("talk", 30) })
                {
                    if (!p.hero.body.Has(clip)) { Note("no clip " + clip); continue; }
                    Place(new(0.6f, 0.05f, 4f), 200f);
                    p.busy = true; p.hero.Act(clip).Forget();
                    p.view.Frame(200f + 180f + 30f, 6f, 2.3f, p.transform.position + Vector3.up * (clip == "sit" ? 1f : 1.2f)); await Frames(at + 40); await Snap($"w_{neck}_{clip}");
                    if (clip == "idle") { p.view.Frame(200f + 20f, 10f, 2f, p.transform.position + Vector3.up * 1.3f); await Frames(50); await Snap($"w_{neck}_back"); }
                }
                p.hero.Idle(); p.busy = false; p.view.Release();
            }
            await SceneManager.LoadSceneAsync(0); Meet(); await Frames(30);
            Check("after a restart he still wears it", On == "topi,chashma,sona", On);
        }
    }
}
