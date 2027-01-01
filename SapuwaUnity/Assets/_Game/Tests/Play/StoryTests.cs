using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Sapuwa.PlayTests
{
    /// <summary>The bull, the pump and the string bed: mouth, hand, seat and the way back.</summary>
    class TalkTest : PlayTest
    {
        protected override void Before() => Save.Finish("M01");
        Dialogue Talk => Game.I.dialogue;

        protected override async Awaitable Go()
        {
            await Bull_(); await Pump_(); await Cot();
            // from the wrong side he walks round
            foreach (var (what, spot, from, middle) in new[] { ("hand pump", pump.spot, pump.transform.TransformPoint(0.1f, 0.05f, -1.25f), pump.transform.position), ("charpai", cot.spot, cot.transform.TransformPoint(0.2f, 0.05f, 1f), cot.transform.position) })
            {
                Place(from, M.Yaw(middle - from));
                await Frames(20);
                spot.normal(p).Forget();
                int t = 0;
                while ((p._walkTo != null || t < 5) && t < 700) { await Frames(1); t++; }
                await Frames(20);
                Check("walks round the " + what, M.FlatDistance(p.transform.position, spot.transform.position) < 0.15f, $"{M.FlatDistance(p.transform.position, spot.transform.position):0.00} m from the place after {t / 60f:0.0} s");
                await Until(() => !p.busy || p.interactor.held, 25f);
                p.interactor.held = null;
                await Until(() => !p.busy, 5f);
            }
        }

        async Awaitable Bull_()
        {
            await Near(bull.spot, 1f);
            Check("button says TALK", hud.action.Text == "TALK" && p.interactor.Current == bull.spot, hud.action.Text);
            await Tap();
            await Until(() => Talk.Running, 6f);
            await Frames(75);
            await Snap("bull_1");
            float off = Mathf.Abs(Mathf.DeltaAngle(p.Yaw, M.Yaw(bull.transform.TransformPoint(0, 1.2f, 1.1f) - p.transform.position)));
            Check("he faces the bull", off < 12f, $"{off:0} degrees off");
            await Until(() => said.Count == 2, 8f); await Frames(20); await Snap("bull_2");
            await Until(() => said.Count == 5, 14f); await Frames(100); await Snap("bull_3");
            await Until(() => !p.busy, 20f);
            Check("five lines with the bull", said.Count == 5, said.Count);
            Check("mouth opens while speaking", mouth > 0.45f, mouth);
            await Frames(30);
            Check("mouth rests afterwards", p.hero.face.speaking < 0.01f && p.hero.face.jaw == 0f, p.hero.face.speaking);
            Check("back to the game", hud.stick.Shown && !hud.box.Shown && p.hero.Clip == "idle", p.hero.Clip);
            await Tap();
            await Until(() => said.Count == 6, 6f);
            await Frames(10);
            Down(3, new(900, 300)); await Frames(1); Up(3, new(900, 300));
            int f = 0;
            while (said.Count < 7 && f < 300) { await Frames(1); f++; }
            Check("a tap skips a line", f < 40, f + " frames");
            Check("the second talk is a different one", said[5] != said[0], said[5]);
            await Until(() => !p.busy, 20f);
        }

        async Awaitable Pump_()
        {
            await Near(pump.spot, 0.9f);
            Check("button says PUMP", hud.action.Text == "PUMP", hud.action.Text);
            await Tap();
            var l = p.hero.limbs;
            await Until(() => l.hand > 0.99f, 6f);
            float worst = 0f, lift = 0f;
            Quaternion rest = pump.lever.rotation;
            for (int n = 0; l.hand > 0.99f && n < 900; n++)
            {
                await Frames(1);
                if (l.hand > 0.99f) worst = Mathf.Max(worst, l.miss);
                lift = Mathf.Max(lift, Quaternion.Angle(rest, pump.lever.rotation));
                if (n == 70) await Snap("pump_1");
                if (n == 200) await Snap("pump_2");
            }
            Check("the lever moves", lift > 40f, $"{lift:0} degrees");
            Check("his hand stays on the lever", worst < 0.03f, $"{worst * 1000f:0} mm away at most");
            Check("water reached the bucket", pump.bucket.Fill > 0.2f, $"{pump.bucket.Fill * 100f:0} % full");
            await Until(() => Talk.Running, 4f); await Frames(60); await Snap("pump_3");
            await Until(() => !p.busy, 12f);
            Check("water stops", pump._flow == 0f && !pump.stream.enabled, pump._flow);
        }

        async Awaitable Cot()
        {
            await Near(cot.spot, 0.9f);
            Check("button says SIT", hud.action.Text == "SIT", hud.action.Text);
            await Tap();
            await Until(() => Talk.Running, 8f); await Frames(50); await Snap("cot_1");
            float foot = Bone("foot_l").y - p.transform.position.y;
            Check("feet on the ground while sitting", Mathf.Abs(foot - 0.114f) < 0.02f, $"ankle at {foot:0.000} m, 0.114 is flat on the ground");
            await Until(() => p.interactor.held, 15f); await Frames(15);
            Check("button says STAND", hud.action.Text == "STAND" && p.interactor.Current, hud.action.Text);
            await Tap();
            await Until(() => !p.busy, 6f);
            Vector3 b = p.hero.transform.localPosition;
            Check("stands again", p.hero.Clip == "idle" && Mathf.Abs(b.y) < 0.02f && Mathf.Abs(b.z) < 0.001f, b);
            Vector3 from = p.transform.position;
            await Stick(0.74f, -0.74f, 60);
            Check("and can walk away", Vector3.Distance(from, p.transform.position) > 1f, Vector3.Distance(from, p.transform.position));
        }
    }

    /// <summary>Mission 1 to the end: first running, so the water spills, then walking.</summary>
    class MissionTest : PlayTest
    {
        protected override async Awaitable Go()
        {
            await Snap("m_0");
            Check("the marker shows Bholu before the start", Missions.NextGiver() == "bull" && Goal.Find("bull") && hud.objective.MarkerShown, Missions.NextGiver());
            await Use(bull.spot, 1f);
            Check("mission starts", Missions.IsOn("M01", "fill") && said.Count == 3, $"{Missions.Step?.text}, {said.Count} lines");
            Check("the task is on the screen", hud.objective.TaskText.StartsWith(Missions.Step.text), hud.objective.TaskText);
            await Frames(40); await Snap("m_1");
            await Use(pump.spot, 0.9f);
            Check("bucket full, next step", pump.bucket.Fill > 0.99f && Missions.IsOn("M01", "take"), $"{pump.bucket.Fill * 100:0} %, {Missions.Step.text}");
            await Frames(12);
            Check("TAKE is there without walking first", hud.action.Text == "TAKE" && p.interactor.Current == pump.bucketSpot, hud.action.Text);
            await Tap();
            var l = p.hero.limbs;
            await Until(() => l.hand > 0.995f, 8f); await Frames(1);
            Check("his hand reaches the handle", l.miss < 0.03f, Hands);
            await Snap("m_2");
            await Until(() => !p.busy, 6f);
            Check("he carries it", p.carrying == pump.bucket && Missions.IsOn("M01", "give"), Missions.Step.text);
            Check("he cannot sit or talk to others with it", !p.interactor.Current || p.interactor.Current.withLoad, p.interactor.Current);

            Place(new(0.6f, 0.1f, 4f), 0);
            await Stick(0, 0.6f, 60);
            Check("walking keeps the water", pump.bucket.Fill > 0.99f, pump.bucket.Fill);
            await Snap("m_3");
            await Stick(0, 1f, 50);
            await Snap("m_4");
            Check("running spills it", pump.bucket.Fill < 0.9f, $"{pump.bucket.Fill * 100:0} % after 0.8 s");
            await Stick(0, 1f, 60);
            await Until(() => Missions.IsOn("M01", "fill"), 10f);
            Check("he complains and must fill again", said[^1].Contains("zameen pee gayi"), said[^1]);
            await Near(pump.bucketSpot, 0.8f);
            Check("button says REFILL", hud.action.Text == "REFILL", hud.action.Text);
            await Use(pump.bucketSpot, 0.8f);
            Check("refilled", p.carrying == null && pump.HasBucket && pump.bucket.Fill > 0.99f && Missions.IsOn("M01", "take"), pump.bucket.Fill);
            await Use(pump.bucketSpot, 0.8f);

            int t = 0;
            while (Vector3.Distance(p.transform.position, bull.spot.transform.position) > 1.2f && t < 1200)
            {
                Vector2 v = Towards(bull.spot.transform.position, 0.62f);
                Aim(v.x, v.y);
                if (t == 200) await Snap("m_5");
                await Frames(1);
                t++;
            }
            LetGo(); await Frames(20);
            Check("reaches Bholu with the water", pump.bucket.Fill > 0.95f && t < 1200, $"{pump.bucket.Fill * 100:0} % after {t / 60f:0.0} s");
            Check("button says GIVE", hud.action.Text == "GIVE", hud.action.Text);
            await Tap();
            await Until(() => l.hand > 0.995f, 8f); await Frames(1);
            Check("he sets it down with his hand on it", l.miss < 0.03f, Hands);
            await Snap("m_5b");
            await Until(() => bull.drink > 0.99f, 25f); await Frames(60); await Snap("m_6");
            await Until(() => !p.busy, 20f); await Frames(40); await Snap("m_7");
            Check("bucket empty, mission done, paid", pump.bucket.Fill < 0.1f && Save.Done("M01") && Save.Money == 50, "₹" + Save.Money);
            Save.Load();
            Check("still there after a restart", Save.Money == 50 && Save.Done("M01"), Save.Money);
            Check("Bholu talks as usual again", bull.spot.instead == null && bull.spot.verb == "TALK", bull.spot.verb);
            Place(new(-6, 0.1f, -9), 0); await Frames(10);
            Check("the bucket is back at the pump", pump.HasBucket, pump.bucket.transform.position);
            string file = Path.Combine(Application.persistentDataPath, Save.FileName);
            Save.AddCount("one"); Save.AddCount("two");
            File.WriteAllText(file, "{broken");
            Save.Load();
            Check("a broken save falls back to the copy before it", Save.Money == 50 && Save.Tally("one") == 1, Save.Money);
            File.WriteAllText(file, "{broken"); File.WriteAllText(file + ".old", "");
            Save.Load();
            Check("two broken files start fresh", Save.Money == 0 && !Save.Done("M01"), Save.Money);
        }
    }

    /// <summary>Buys chai, paan and a clay pot: no money, one tap too many, putting the pot somewhere, a new start.</summary>
    class ShopTest : PlayTest
    {
        readonly List<string> _sold = new();
        protected override void Before() { Save.Finish("M01"); Save.Finish("M02"); Save.Finish("M03"); }

        async Awaitable Buy(int i) { await Press(hud.shop.RowAt(i).center); }
        async Awaitable Press(Vector2 at) { Down(3, at); await Frames(3); Up(3, at); await Frames(2); }
        Vector3 Lips => p.hero.Head.position + p.hero.Head.rotation * VillageShop.Mouth;
        Dialogue Talk => Game.I.dialogue;
        bool DadaSpoke => said.Count > 0 && said[^1].StartsWith(Keeper.Name);

        /// until nobody speaks; how far Dada opened his mouth meanwhile
        async Awaitable<float> Listen(float seconds)
        {
            float jaw = 0f;
            await Until(() => { jaw = Mathf.Max(jaw, shop.keeper._open); return !Talk.Running; }, seconds, "the end of the talk");
            return jaw;
        }

        protected override async Awaitable Go()
        {
            shop.Sold += _sold.Add;
            await Near(shop.spot, 0.6f); await Frames(10);
            await Until(() => Talk.Running, 2f, "his call"); await Frames(40); await Snap("s_call");
            Check("Dada calls him over", DadaSpoke && Talk.Soft, said[^1]);
            Check("button says SHOP", hud.action.Text == "SHOP" && p.interactor.Current == shop.spot, hud.action.Text);
            await Snap("s_0");
            await Tap();
            await Until(() => hud.shop.Shown, 6f);
            Check("the list is open", hud.shop.Count == 3, hud.shop.Count);
            Rect last = hud.shop.RowAt(2);
            Check("the list is on the screen", last.xMax <= hud.Canvas.x && last.yMax <= 1080 && last.x > 0, last);
            Check("stick and button are away", !hud.stick.Shown && !p.interactor.Current, hud.action.Text);
            await Until(() => said.Count == 3, 14f, "the first words"); await Frames(50); await Snap("s_first");
            Check("the first time he tells his name", said[1].StartsWith("Sapuwa") && said[2].Contains("Chunni Dada bol"), said[2]);
            float jaw = await Listen(8f);
            Check("his mouth moves with it, then closes", jaw > 0.5f && shop.keeper._open == 0f, $"{jaw:0.00}, now {shop.keeper._open:0.00}");
            await Frames(20); await Snap("s_1");
            await Buy(0);
            await Until(() => Talk.Running, 2f);
            Check("no money, no chai", Save.Money == 5 && Feats.Has("poor") && p.chai == 0f && _sold.Count == 0, said[^1]);
            await Snap("s_poor");
            await Until(() => DadaSpoke, 6f, "his answer"); await Frames(30); await Snap("s_answer");
            Vector3 eye = cam.lens.transform.position;
            float apart = Vector3.Angle(shop.keeper.body.Bone("Head").position - eye, p.hero.Head.position - eye);
            Check("nobody's head hides his face", apart > 13f, $"{apart:0.0} degrees apart");
            Check("no credit, and the list stays open", hud.shop.Shown && !hud.shop.Busy && said[^1].Contains("Udhaar?"), said[^1]);
            Check("he bought in the middle of his answer", Talk.Running, Talk.Speaker);

            Save.AddMoney(100);
            await Buy(0); await Buy(0); await Buy(1);
            float nearest = 9f, inHand = 0f; int shown = 0;
            for (int i = 0; i < 900; i++)
            {
                await Frames(1);
                if (shop.chaiGlass.gameObject.activeSelf)
                {
                    shown++;
                    nearest = Mathf.Min(nearest, Vector3.Distance(shop.chaiGlass.TransformPoint(0, 0.08f, 0), Lips));
                    if (shown > 45 && shown < 200) inHand = Mathf.Max(inHand, Vector3.Distance(shop.chaiGlass.position, Bone("middle_01_r")));
                    if (shown is 20 or 60 or 95 or 130 or 215) await Snap("s_chai_" + shown);
                }
                else if (_sold.Count > 0) break;
            }
            Check("one chai, paid once", _sold.SequenceEqual(new[] { "chai" }) && Save.Money == 95, $"{string.Join(",", _sold)}, {Save.Money} left");
            Check("the glass reaches his mouth", nearest < 0.05f, $"{nearest:0.000} m");
            Check("his hand stays at the glass", inHand < 0.16f, $"{inHand:0.000} m at most");
            Check("chai works", p.chai > 50f, p.chai);
            await Until(() => !hud.shop.Busy, 2f); await Frames(20); await Snap("s_chai_answer");
            Check("Dada has an answer to the chai, the list is back", DadaSpoke && Talk.Running && hud.shop.Shown, said[^1]);
            await Until(() => !Talk.Running, 8f);

            await Buy(1);
            nearest = 9f; shown = 0;
            for (int i = 0; i < 900 && _sold.Count < 2; i++)
            {
                await Frames(1);
                if (!shop.paan.gameObject.activeSelf) continue;
                shown++;
                nearest = Mathf.Min(nearest, Vector3.Distance(shop.paan.position, Lips));
                if (shown is 40 or 75) await Snap("s_paan_" + shown);
            }
            Check("one paan", _sold.Count == 2 && _sold[1] == "paan" && Save.Money == 80 && p.paan > 50f, $"{Save.Money} left");
            Check("the paan reaches his mouth", nearest < 0.05f, $"{nearest:0.000} m");
            await Until(() => !Talk.Running && !hud.shop.Busy, 8f);
            await Press(hud.shop.leave.Centre);
            await Until(() => !p.busy, 6f); await Frames(5);
            Check("out again", !hud.shop.Shown && hud.stick.Shown && !cam.Framing, hud.stick.Shown);
            Check("Dada says goodbye while he can already walk", DadaSpoke && Talk.Running && Talk.Soft, said[^1]);
            Talk.Play("pump", true).Forget(); await Frames(5);
            Check("and is silent when somebody else speaks", said[^1].StartsWith("Sapuwa") && Talk.Running && !Talk.Soft && shop.keeper._open == 0f, said[^1]);
            await Until(() => !Talk.Running, 10f);
            var l = p.hero.limbs;
            Check("his hands are free again", l.hand == 0f && l.bend == 0f && l.gripR == 0f, $"{l.hand} {l.bend} {l.gripR}");

            Place(new(0.6f, 0, 12.5f), 0); await Frames(10);
            float top = 0f;
            Aim(0, 3f);
            for (int i = 0; i < 130; i++) { await Frames(1); top = Mathf.Max(top, p.speed); }
            await Snap("s_power");
            LetGo(); await Frames(40);
            Check("chai makes him faster", top > Player.Sprint * 1.12f, $"{top:0.00} m/s, usual {Player.Sprint:0.00}");
            p.chai = p.paan = 0.02f; await Frames(10);
            Check("and it ends", p.chai == 0f && p.paan == 0f, p.chai);

            await Near(shop.spot, 0.6f); await Tap();
            await Until(() => hud.shop.Shown, 6f); await Until(() => !Talk.Running, 14f);
            await Buy(2);
            await Until(() => p.carrying is ClayPot, 6f); await Until(() => !p.busy, 10f);
            Check("he carries a pot he paid for", p.carrying is ClayPot && Save.Money == 40 && _sold[^1] == "matka", Save.Money + " left");
            await Frames(10); await Snap("s_pot");
            Check("no PUT where the counter is", !p.interactor.Current || p.interactor.Current.verb != "PUT", hud.action.Text);
            Place(new(-1.2f, 0, 10f), -114.6f); await Frames(15);
            Check("button says PUT", p.interactor.Current && hud.action.Text == "PUT", hud.action.Text);
            await Tap();
            await Until(() => p.carrying == null && !p.busy, 6f);
            var c = shop.Pots[0];
            await Frames(14); await Snap("s_put");
            Vector3 at = c.transform.position;
            Check("it stands on the ground", Mathf.Abs(at.y - GroundAt(at + Vector3.right * 0.25f)) < 0.05f, $"{at.y - GroundAt(at + Vector3.right * 0.25f):0.000} over the ground");
            Check("and is written down", Save.Pots.Count == 1, Save.Pots.Count);
            Check("button says TAKE", hud.action.Text == "TAKE", hud.action.Text);
            await Tap();
            await Until(() => p.carrying == c && !p.busy, 6f);
            Check("taken again", p.carrying == c && Save.Pots.Count == 0, Save.Pots.Count);
            Place(new(0.4f, 0, 8.6f), -34.4f); await Frames(15);
            await Tap();
            await Until(() => p.carrying == null && !p.busy, 6f);
            Vector3 stood = c.transform.position;

            await SceneManager.LoadSceneAsync(0);                 // the game starts again
            Meet();
            shop.Sold += _sold.Add;
            await Frames(30);
            Check("the pot is still there", shop.Pots.Count == 1 && Vector3.Distance(shop.Pots[0].transform.position, stood) < 0.01f, shop.Pots.Count);
            Check("money too", Save.Money == 40, Save.Money);
            Place(stood + new Vector3(0, 0, -1.6f), 0);
            Aim(0, 1);
            float closest = 9f;
            for (int i = 0; i < 80; i++) { await Frames(1); closest = Mathf.Min(closest, M.FlatDistance(p.transform.position, stood)); }
            LetGo();
            Check("he cannot walk through it", closest > 0.35f && closest < 0.6f, $"{closest:0.00} m at the closest");

            for (int i = 0; i < 5; i++) shop.NewPot().transform.position = new Vector3(30, 0, -30 - i);
            await Near(shop.spot, 0.6f); await Tap();
            await Until(() => hud.shop.Shown, 6f);
            Save.AddMoney(100);
            await Until(() => !Talk.Running, 14f);
            await Buy(2); await Frames(30);
            Check("six pots are enough", hud.shop.soldOut.Contains("matka") && Save.Money == 140, Save.Money);
            int n = said.Count;
            await Press(hud.shop.leave.Centre);
            await Until(() => !p.busy, 8f);
            Check("he leaves with a word, and Dada has the last one", said.Count == n + 2 && said[^2].StartsWith("Sapuwa") && DadaSpoke && Save.Money == 140, said[^1]);
            Check("he tells his name only once", said.FindAll(s => s.Contains("Chunni Dada bol")).Count == 1, Save.Tally("dada"));
            Note("said: " + string.Join(" | ", said));
        }
    }
}
