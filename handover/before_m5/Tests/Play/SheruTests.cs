using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Sapuwa.PlayTests
{
    /// <summary>Sheru in the village: the first meeting, his other talks, face, glasses, hair, and that he is no ghost.</summary>
    class SheruTest : PlayTest
    {
        protected Sheru sheru;
        protected void MeetSheru() => sheru = Object.FindAnyObjectByType<Sheru>();
        protected float Height => sheru.transform.position.y - GroundAt(sheru.transform.position + Vector3.right * 0.001f);

        protected override async Awaitable Go()
        {
            MeetSheru();
            await Snap("s_0");
            Check("he stands on the ground with folded arms", Mathf.Abs(Height) < 0.02f && sheru.Clip == "fold_arms", $"{Height:0.000} m, {sheru.Clip}");
            Check("no mission from him yet", !Missions.IsNew("M04") && sheru.spot.instead == null && !Object.FindAnyObjectByType<MissionRace>().flag.gameObject.activeSelf, Missions.NextGiver());

            // he is solid
            Vector3 way = (sheru.transform.position - new Vector3(0.2f, 0, -4f)).Flat().normalized;
            Place(sheru.transform.position - way * 2.5f + Vector3.up * 0.1f, M.Yaw(way));
            await Push(0, 1); await Frames(80); LetGo(); await Frames(10);
            Check("Sapuwa cannot run through him", M.FlatDistance(p.transform.position, sheru.transform.position) > 0.5f, $"{M.FlatDistance(p.transform.position, sheru.transform.position):0.00} m");

            await Near(sheru.spot, 0.9f);
            Check("button says TALK", hud.action.Text == "TALK" && p.interactor.Current == sheru.spot, hud.action.Text);
            float widest = 0f;
            var heads = new Dictionary<string, float>();              // how free the speaker's face is
            async Awaitable Listen(string shot)
            {
                said.Clear();
                await Tap();
                await Until(() => Game.I.dialogue.Running, 8f, "the talk");
                int n = 0, f = 0;
                while (p.busy && f++ < 60 * 40)
                {
                    await Frames(1);
                    widest = Mathf.Max(widest, sheru.face.jaw);
                    if (said.Count <= n || Game.I.dialogue.Speaker == "") continue;
                    n = said.Count;
                    await Frames(75);
                    await Snap($"{shot}_{n}");
                    bool his = Game.I.dialogue.Speaker == Sheru.Name;
                    if (Game.I.dialogue.Speaker == "") continue;
                    Vector3 eye = cam.lens.transform.position, face = sheru.body.Bone("Head").position + Vector3.up * 0.08f, other = p.hero.HeadAt;
                    if (!his) (face, other) = (other, face);
                    float free = Vector3.Distance(other, eye) > Vector3.Distance(face, eye) ? 90f : Vector3.Angle(face - eye, other - eye);
                    Vector3 v = cam.lens.WorldToViewportPoint(face);
                    heads[$"{shot} {n}"] = v.z > 0 && v.x > 0.1f && v.x < 0.9f && v.y > 0.25f && v.y < 0.95f ? free : 0f;
                }
            }
            await Listen("s_first");
            Check("first meeting: four lines, he begins", said.Count == 4 && said[0].StartsWith("Sheru: Namaste"), said.Count);
            Check("his mouth opens while he speaks", widest > 0.45f, widest);
            var all = new List<string>();
            for (int i = 0; i < 3; i++) { await Frames(20); await Listen("s_talk" + i); all.AddRange(said); }
            Check("three other talks, no line twice", all.Count == 8 && all.Distinct().Count() == 8, all.Count);
            Check("the speaker's face is always free and in the picture", heads.Count >= 10 && heads.Values.Min() > 11f, $"{heads.Count} looks, least {heads.OrderBy(h => h.Value).First()}");
            await Frames(30);
            Check("mouth rests, arms folded again", sheru.face.speaking < 0.01f && sheru.Clip == "fold_arms", sheru.Clip);

            // left alone he does his hair
            Place(new(0.2f, 0.1f, -4f), M.Yaw(sheru.transform.position - new Vector3(0.2f, 0, -4f)));
            await Until(() => sheru.Clip == "hair", 25f, "his hair");
            await Frames(60); await Snap("s_hair");
            await Until(() => sheru.Clip == "fold_arms", 5f, "the end of his hair");

            // what nobody sees is not moved, so the face can only be checked while pictures are made
            if (shots == null) { Note("without -shots nothing is drawn: glasses and looks not checked"); return; }

            // glasses: down the nose for a look over them, back afterwards
            Vector3 Glasses() => sheru.body.Bone("Head").InverseTransformPoint(sheru.body.Bone("glasses").position);
            sheru._vainOff = true;
            sheru.ShowLook("neutral"); await Frames(60);
            Vector3 up = Glasses();
            sheru.ShowLook("peer"); await Frames(60);
            float down = Vector3.Distance(up, Glasses()) * sheru.body.Bone("Head").lossyScale.x;
            sheru.ShowLook("neutral"); await Frames(60);
            Check("he looks over his glasses and puts them back", down > 0.025f && down < 0.033f && Vector3.Distance(up, Glasses()) < 0.001f, $"{down * 1000:0} mm");
            // a look stays on the face, his and Sapuwa's
            float Shape(Body b, string n) => b.skins.OfType<SkinnedMeshRenderer>().Where(s => s.isVisible && s.sharedMesh.blendShapeCount > 0).Select(s => s.GetBlendShapeWeight(s.sharedMesh.GetBlendShapeIndex(n))).DefaultIfEmpty(-1f).Max();
            p.busy = true;
            sheru.ShowLook("scared"); p.hero.ShowLook("scared"); await Frames(100);
            Check("a look stays on both faces", Shape(sheru.body, "BrowSad_L") > 140f && Shape(p.hero.body, "BrowSad_L") > 130f, $"{Shape(sheru.body, "BrowSad_L"):0} and {Shape(p.hero.body, "BrowSad_L"):0} of 150 and 140");
            p.busy = false;
            var eyeAt = new GameObject("close").transform;
            Vector3 head = sheru.body.Bone("Head").position + Vector3.up * 0.06f;
            eyeAt.position = head + sheru.transform.rotation * new Vector3(0.42f, 0.02f, 1.25f);
            eyeAt.rotation = Quaternion.LookRotation(head - eyeAt.position);
            cam.Take(eyeAt, () => 34f);
            foreach (string l in new[] { "neutral", "peer", "smug", "grin", "laugh", "shocked", "angry", "sad", "scared" }) { sheru.ShowLook(l); await Frames(50); await Snap("look_" + l); }
            sheru.ShowLook("neutral");
            p.busy = true;
            head = p.hero.HeadAt + Vector3.up * 0.06f;
            eyeAt.position = head + p.transform.rotation * new Vector3(-0.42f, 0.02f, 1.25f);
            eyeAt.rotation = Quaternion.LookRotation(head - eyeAt.position);
            foreach (string l in new[] { "neutral", "smug", "grin", "laugh", "shocked", "angry", "sad", "scared" }) { p.hero.ShowLook(l); await Frames(50); await Snap("sap_" + l); }
            p.busy = false;
            eyeAt.position = sheru.transform.position + sheru.transform.rotation * new Vector3(0.7f, 1.15f, 3.4f);
            eyeAt.rotation = Quaternion.LookRotation(sheru.transform.position + Vector3.up * 0.95f - eyeAt.position);
            foreach (string c in new[] { "idle", "talk", "dance", "yes", "no", "fold_arms" }) { sheru.Show(c); await Frames(70); await Snap("body_" + c); }
            cam.GiveBack();
        }
    }

    /// <summary>Mission 4: loses by only running, wins by sprinting, and everything on the way.</summary>
    class RaceTest : SheruTest
    {
        protected MissionRace race;
        protected override void Before() { foreach (string m in new[] { "M01", "M02", "M03" }) Save.Finish(m); }

        protected override async Awaitable Go()
        {
            MeetSheru();
            race = Object.FindAnyObjectByType<MissionRace>();
            await Snap("r_0");
            Check("Sheru has the next mission", Missions.NextGiver() == "sheru" && Goal.Find("sheru") && hud.objective.MarkerShown, Missions.NextGiver());
            Check("line and flag are there", race.line.gameObject.activeInHierarchy && race.flag.gameObject.activeInHierarchy, race.Length + " m");
            string hit = "";
            for (float s = 0; s < race.Length; s += 0.25f)
            {
                Vector3 at = race.At(s);
                at.y = GroundAt(at);
                foreach (var c in Physics.OverlapCapsule(at + Vector3.up * 0.75f, at + Vector3.up * 1.4f, 0.4f, Layers.SolidMask, QueryTriggerInteraction.Ignore)) if (c != sheru.solid && !hit.Contains(c.name)) hit += $" {c.transform.parent.name}/{c.name} at {s:0} m";
            }
            Check("nothing stands in Sheru's way", hit == "", hit == "" ? "free" : hit);

            Vector3 park = auto.transform.position;
            Park(new(-0.3f, 0, 14f), 20f);                             // right in the way
            await Begin(1);
            Check("the rickshaw makes room", Vector3.Distance(auto.transform.position, park) < 0.1f, auto.transform.position);
            await Run(1f, "r_lose");
            Check("who only runs, loses", said.Any(x => x.Contains("Sher toh sher hota hai")) && !Save.Done("M04") && Save.Money == 0, "₹" + Save.Money);
            Check("he may try again", Missions.IsNew("M04") && sheru.spot.instead != null && !Interactable.none, Missions.NextGiver());

            await Begin(2);
            await Run(1.6f, "r_win");
            Check("who sprints, wins", said.Any(x => x.Contains("Dost ko jeetne diya")) && Save.Done("M04") && Save.Money == 80, "₹" + Save.Money);
            Check("line and flag are gone, and he has the next mission", !race.line.gameObject.activeSelf && !race.flag.gameObject.activeSelf && Missions.NextGiver() == "sheru" && Missions.IsNew("M05"), Missions.NextGiver());

            Place(new(0.4f, 0.1f, -9f), 0f);
            await Until(() => !sheru.Walking && M.FlatDistance(sheru.transform.position, sheru.HomeAt) < 0.1f, 15f, "Sheru at home");
            Check("he goes home and folds his arms", sheru.Clip == "fold_arms" && sheru.solid.enabled && sheru.spot.usable, sheru.Clip);
            foreach (var m in Game.I.data.missions) Save.Finish(m.id);
            Missions.SetNote("");
            Check("nothing left to do", Missions.NextGiver() == null && sheru.spot.instead == null, Missions.NextGiver());
            said.Clear();
            await Use(sheru.spot, 0.9f);
            Check("now he is a friend", said.Count == 2 && said[0].Contains("dost"), said.FirstOrDefault());
        }

        protected async Awaitable Begin(int round)
        {
            said.Clear();
            await Near(sheru.spot, 0.8f);
            await Tap();
            await Until(() => Game.I.dialogue.LastTalk == "m04_count" && Game.I.dialogue.Running, 60f, "the count");
            await Frames(50);
            await Snap("r_count" + round);
            string words = string.Join(" | ", said);
            Check("before race " + round, round == 1 ? words.Contains("Namaste") && words.Contains("Toh ho jaaye race") : words.Contains("Phir aa gaya") && !words.Contains("Namaste"), said.Count + " lines");
            await Until(() => race._racing, 5f, "the start");
            Check("both at the line, side by side", Mathf.Abs(p.transform.position.z - sheru.transform.position.z) < 0.3f && M.FlatDistance(p.transform.position, sheru.transform.position) is > 1f and < 2f, $"{M.FlatDistance(p.transform.position, sheru.transform.position):0.00} m apart");
            Check("the player can run at once, on foot only", !p.busy && Missions.IsOn("M04", "turn") && Interactable.none, Missions.Step?.text);
        }

        static readonly Vector3[] Course = { new(0.7f, 0, 8f), new(0.2f, 0, 14f), new(-0.4f, 0, 20.5f), new(0.1f, 0, 26.4f), new(-0.2f, 0, 20.5f), new(0.5f, 0, 13f), new(0.8f, 0, 6f), new(0.8f, 0, -3f) };

        async Awaitable Run(float much, string shot)
        {
            sheru.body.animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;     // the bones are needed also when nothing is drawn
            int leg = 0, t = 0, floats = 0, slides = 0, looks = 0;
            bool hair = false, touched = false;
            float near = 9f, most = 0f, over = 0f;
            Vector3[] was = null;
            string[] balls = { "ball_l", "ball_r" };
            var slip = new List<float>();
            while (race._racing && t < 60 * 40)
            {
                if (leg < Course.Length - 1 && M.FlatDistance(p.transform.position, Course[leg]) < 1.2f) leg++;
                Vector2 v = Towards(Course[leg], much);
                Aim(v.x, v.y);
                await Frames(1);
                t++;
                hair |= sheru.Clip == "hair";
                touched |= Missions.IsOn("M04", "back");
                near = Mathf.Min(near, M.FlatDistance(p.transform.position, sheru.transform.position));
                most = Mathf.Max(most, race._v);
                if (Mathf.Abs(Height) > 0.05f) floats++;
                var at = balls.Select(b => sheru.body.Bone(b).position).ToArray();
                float low = at.Min(x => x.y);
                if (was != null && race._v > 6.5f)
                    for (int k = 0; k < 2; k++) if (at[k].y < low + 0.004f && at[k].y < sheru.transform.position.y + 0.075f && was[k].y < sheru.transform.position.y + 0.09f) slip.Add(M.FlatDistance(at[k], was[k]) * 60f);
                was = at;
                if (t is 40 or 110 or 170 or 230 or 330 or 430 or 520 or 600) { await Snap($"{shot}_{t}"); looks++; }
            }
            over = race.Ahead;
            LetGo();
            slip.Sort();
            float mid = slip.Count > 0 ? slip[slip.Count / 2] : 99f;
            Note($"{shot}: {t / 60f:0.0} s, Sheru {race._s:0.0} of {race.Length:0.0} m, ahead {over:0.0} m, closest {near:0.00} m, fastest {most:0.0} m/s, feet {mid:0.0} m/s ({slip.Count}); said: {string.Join(" | ", said.Skip(System.Math.Max(0, said.Count - 3)))}");
            Check(shot + ": hair on the way, flag touched", hair && touched, $"{hair} {touched}");
            Check(shot + ": Sheru stays on the ground", floats == 0, floats + " pictures");
            Check(shot + ": they never run through each other", near > 0.55f, $"{near:0.00} m");
            Check(shot + ": his feet hold the ground", mid < 2.6f, $"{mid:0.00} m/s");
            int n = said.Count, f = 0;
            while (p.busy || Missions.IsRunning("M04"))
            {
                await Frames(1);
                if (said.Count > n && Game.I.dialogue.Speaker != "") { n = said.Count; await Frames(70); await Snap($"{shot}_end{n}"); }
                if (++f > 60 * 40) { Check("the scene after the race ends", false, "40 s"); break; }
            }
            await Frames(50); await Snap(shot + "_banner");
        }
    }

    /// <summary>Mission 4 when the player just walks off: Sheru waits dancing, comes in alone, and nothing hangs.</summary>
    class LazyRaceTest : RaceTest
    {
        protected override async Awaitable Go()
        {
            MeetSheru();
            race = Object.FindAnyObjectByType<MissionRace>();
            await Begin(1);
            int t = 0, danced = 0;
            Vector3 off = new(1f, 0, -24f);
            while (Missions.IsRunning("M04") && t++ < 60 * 70)
            {
                if (!p.busy && M.FlatDistance(p.transform.position, off) > 1.5f) { Vector2 v = Towards(off, 1f); Aim(v.x, v.y); } else LetGo();
                await Frames(1);
                if (race._dancing) danced++;
                if (danced == 120) await Snap("l_dance");
            }
            LetGo();
            Check("the race ends without him", !Missions.IsRunning("M04") && Missions.IsNew("M04"), $"{t / 60f:0.0} s");
            Check("Sheru dances while he waits, but not for ever", danced > 60 * 5 && danced < 60 * 22, $"{danced / 60f:0.0} s");
            await Frames(30);
            Check("Sapuwa is free and may use things again", !p.busy && !Interactable.none, $"{p.busy} {Interactable.none}");
            await Until(() => !sheru.Walking && M.FlatDistance(sheru.transform.position, sheru.HomeAt) < 0.1f, 20f, "Sheru at home");
            Check("he is home again and can be asked again", sheru.spot.usable && sheru.spot.instead != null && sheru.Clip == "fold_arms", sheru.Clip);
        }
    }
}
