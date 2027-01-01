using System;
using UnityEngine;

namespace Sapuwa
{
    /// <summary>
    /// Mission 5, "Chashma Gayab": Sheru's sunglasses are gone. Look at the string bed and the pump, ask Chunni Dada - or look
    /// around: Bholu wears them. He wants hay for them. Who finds Bholu without Dada's hint gets a little more.
    /// </summary>
    [DefaultExecutionOrder(150)]                  // after the other missions (Bholu and Sheru belong to whoever comes last) and after the arms
    public class MissionGlasses : MonoBehaviour
    {
        const string Id = "M05";
        static readonly Vector3 Arms = new(0, 0.86f, 0.37f);          // the hay, in his own space

        public Player player;
        public Sheru sheru;
        public Bull bull;
        public Keeper keeper;
        public Interactable cot, pump, dada, stack;
        public Transform glasses, bundle;         // the things themselves
        public Transform onBull, onHero;          // where the glasses sit

        internal bool _gone;                      // they are on Bholu's nose
        internal bool _early;                     // found without the hint
        Action _fly;

        void Start()
        {
            cot.instead = p => Search(p, cot, "m05_cot", "pump");
            pump.instead = p => Search(p, pump, "m05_pump", "dada");
            dada.instead = Ask;
            stack.instead = TakeHay;
            _gone = Missions.IsNew(Id);
            Missions.StepChanged += SetUp;
            SetUp();
        }

        void OnDestroy() => Missions.StepChanged -= SetUp;

        void Update()
        {
            // nobody sees how they disappear
            if (_gone || !Missions.IsNew(Id) || player.busy || Seen(sheru.body) || Seen(bull.body)) return;
            _gone = true;
            SetUp();
        }

        static bool Seen(Body b) => Array.Exists(b.skins, r => r.isVisible);

        void SetUp()
        {
            bool isNew = Missions.IsNew(Id), on = Missions.IsRunning(Id);
            string step = on ? Missions.Step.id : "";
            if (isNew) sheru.spot.instead = Begin;
            else if (on) sheru.spot.instead = step == "back" ? Back : Wait;
            cot.usable = step == "cot"; pump.usable = step == "pump"; dada.usable = step == "dada"; stack.usable = step == "hay";
            if (step is "cot" or "pump" or "dada" or "bholu") bull.spot.instead = Find;
            if (step == "feed") { bull.spot.instead = Feed; bull.spot.verb = "GIVE"; bull.spot.withLoad = true; }
            sheru.Bare = _gone;
            glasses.gameObject.SetActive(_gone);
            if (_gone && step != "back") Hang(onBull);
        }

        void Hang(Transform where)
        {
            glasses.SetParent(where, false);
            glasses.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            glasses.localScale = Vector3.one;
        }

        // --- the story ------------------------------------------------------------------------------

        async Awaitable Begin(Player p)
        {
            p.busy = true;
            if (!_gone)                                               // straight after the race: some time goes by
            {
                await Game.I.hud.Fade(true);
                _gone = true;
                SetUp();
                await Async.Wait(0.5f);
                await Game.I.hud.Fade(false);
            }
            if (await p.GoTo(sheru.spot.transform))
            {
                _early = false;
                if (Save.Tally("sheru") == 0) await sheru.Scene(p, "sheru_first");
                await sheru.Scene(p, "m05_start");
                Missions.Start(Id);
            }
            p.busy = false;
        }

        async Awaitable Wait(Player p)
        {
            if (await p.GoTo(sheru.spot.transform)) await sheru.Scene(p, "m05_wait");
            p.busy = false;
        }

        /// bends down, looks to both sides, finds something else
        async Awaitable Search(Player p, Interactable spot, string talk, string next)
        {
            if (await p.GoTo(spot.transform))
            {
                p.view.Frame(p.Yaw + 180f - 52f, 9f, 2.7f, p.transform.position + p.transform.forward * 0.25f + Vector3.up);
                var h = p.hero;
                h.ShowLook("neutral");
                await Async.Over(0.55f, k => { h.limbs.bend = 48f * k; h.Seat = -0.24f * k; });
                await Async.Over(1.3f, k => h.limbs.bend = 48f + 9f * Mathf.Sin(k * Mathf.PI * 4f), Ease.Linear);
                await Async.Over(0.5f, k => { h.limbs.bend = 48f * (1f - k); h.Seat = -0.24f * (1f - k); });
                await Game.I.dialogue.Play(talk);
                p.view.Release();
                Missions.Go(next);
            }
            p.busy = false;
        }

        async Awaitable Ask(Player p)
        {
            if (await p.GoTo(dada.transform))
            {
                await keeper.Scene(p, "m05_dada");
                Missions.Go("bholu");
            }
            p.busy = false;
        }

        async Awaitable Find(Player p)
        {
            bool early = Missions.Step.id != "bholu";
            if (!await bull.Talk(p, early ? "m05_early" : "m05_bholu")) return;
            _early = early;
            Missions.Go("hay");
        }

        async Awaitable TakeHay(Player p)
        {
            if (await p.GoTo(stack.transform))
            {
                var l = p.hero.limbs;
                Transform h = p.hero.transform;
                Vector3 from = stack.Focus;
                void Reach(Vector3 at) { l.handAt = at + h.right * 0.17f; l.handLAt = at - h.right * 0.17f; }
                Reach(from);
                await Async.Over(0.35f, k => { l.hand = l.handL = k; l.bend = 30f * k; }, Ease.Linear);
                bundle.gameObject.SetActive(true);
                p.carrying = this;
                await Async.Over(0.5f, k =>
                {
                    Vector3 at = Vector3.Lerp(from, h.TransformPoint(Arms), k);
                    bundle.SetPositionAndRotation(at, h.rotation);
                    bundle.localScale = Vector3.one * Mathf.Lerp(0.5f, 1f, k);
                    Reach(at);
                    l.hold = k; l.bend = 30f * (1f - k);
                }, Ease.Linear);
                l.hand = l.handL = 0f;
                bundle.SetParent(h, true);
                bundle.SetLocalPositionAndRotation(Arms, Quaternion.identity);
                Missions.Go("feed");
                Game.I.dialogue.Play("m05_hay", true).Forget();
            }
            p.busy = false;
        }

        async Awaitable Feed(Player p)
        {
            var near = new GameObject("near").transform;
            Vector3 here = bull.transform.TransformPoint(Bull.NoseDown);
            near.SetPositionAndRotation(here + bull.spot.transform.rotation * new Vector3(0, 0, -0.62f), bull.spot.transform.rotation);
            if (await p.GoTo(bull.spot.transform) && await p.GoTo(near))
            {
                var l = p.hero.limbs;
                var d = Game.I.dialogue;
                await d.Room("m05_give");
                Vector3 mid = Vector3.Lerp(p.transform.position, here, 0.45f);
                p.view.Frame(p.Yaw + 180f + 54.4f, 5f, 2.5f, new Vector3(mid.x, p.transform.position.y + 1.15f, mid.z));
                await d.Play("m05_give");
                // down it goes, and his nose after it
                bundle.SetParent(transform, true);
                Vector3 from = bundle.position;
                here.y = p.transform.position.y + 0.06f;
                Async.Over(0.4f, k => l.hold = 1f - k, Ease.Linear, 0.35f).Forget();
                await Async.Over(0.6f, k => { bundle.position = Vector3.Lerp(from, here, k); l.bend = 34f * Mathf.Sin(k * Mathf.PI); });
                p.carrying = null;
                await Async.To(0f, 1f, 0.7f, v => bull.drink = v);
                Async.Over(2.6f, k => bundle.localScale = Vector3.one * (1f - 0.96f * k), Ease.Linear).Forget();
                await Async.Wait(0.5f);
                // the glasses slip; he has them before Bholu notices
                l.handAt = glasses.position;
                await Async.Over(0.35f, k => { l.hand = k; l.bend = 24f * k; });
                await Jump(p.hero.MiddleR, onHero.lossyScale, 0.3f, 0.10f);
                await Async.Over(0.35f, k => l.bend = 24f * (1f - k));
                Async.Over(0.6f, k => l.handAt = Vector3.Lerp(l.handAt, p.hero.HeadAt + p.transform.forward * 0.2f, k)).Forget();
                await Async.Wait(0.45f);
                await Jump(onHero, onHero.lossyScale, 0.3f, 0.05f);
                await Async.Over(0.35f, k => l.hand = 1f - k);
                await d.Play("m05_wear");
                await Async.To(1f, 0f, 0.6f, v => bull.drink = v);
                bundle.gameObject.SetActive(false);
                p.view.Release();
                Missions.Go("back");
            }
            Destroy(near.gameObject);
            p.busy = false;
        }

        /// the glasses fly a short way to a place that moves, and stay there
        async Awaitable Jump(Transform to, Vector3 size, float time, float high, Action<Vector3> hand = null)
        {
            float k = 0f;
            Vector3 from = default, was = default; Quaternion turn = default;
            bool first = true;
            _fly = () =>
            {
                if (first) { glasses.GetPositionAndRotation(out from, out turn); was = glasses.lossyScale; glasses.SetParent(transform, true); first = false; }
                Vector3 at = Vector3.Lerp(from, to.position, k) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * high);
                glasses.SetPositionAndRotation(at, Quaternion.Slerp(turn, to.rotation, k));
                glasses.localScale = Vector3.Lerp(was, size, k);
                hand?.Invoke(at);
            };
            await Async.Over(time, v => k = v);
            await Async.Frame();
            _fly = null;
            Hang(to);
            glasses.localScale = size / to.lossyScale.x;
        }

        void LateUpdate() => _fly?.Invoke();                          // the arms have their pose only now

        async Awaitable Back(Player p)
        {
            if (await p.GoTo(sheru.spot.transform))
            {
                await sheru.Scene(p, "m05_back");
                var l = p.hero.limbs;
                Vector3 mid = Vector3.Lerp(p.transform.position, sheru.transform.position, 0.5f) + Vector3.up * 1.45f;
                p.view.Frame(p.Yaw + 78f, 4f, 2.3f, mid);
                l.handAt = p.hero.HeadAt + p.transform.forward * 0.16f;
                await Async.Over(0.35f, k => l.hand = k);
                Transform nose = new GameObject("nose").transform;
                nose.SetPositionAndRotation(sheru.body.Bone("glasses").position, sheru.transform.rotation);
                await Jump(nose, Vector3.one, 0.7f, 0f, at => l.handAt = Vector3.Lerp(at, p.transform.TransformPoint(0.2f, 1.45f, 0.5f), 0.4f));
                glasses.SetParent(transform, true);
                Destroy(nose.gameObject);
                _gone = false;
                sheru.Bare = false;
                glasses.gameObject.SetActive(false);
                Async.Over(0.35f, k => l.hand = 1f - k).Forget();
                await sheru.Scene(p, "m05_end");
                Missions.Complete(_early ? Missions.Running.bonus : 0);
            }
            p.busy = false;
        }
    }
}
