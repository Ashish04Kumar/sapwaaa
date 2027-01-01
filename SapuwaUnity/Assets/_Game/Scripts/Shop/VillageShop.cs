using System;
using System.Collections.Generic;
using UnityEngine;

namespace Sapuwa
{
    /// <summary>
    /// A shop in the village: money goes, chai, paan or a clay pot comes. What it sells is in GameData.
    /// It stands where the shop model stands; customers come from its back (-Z), looking at it.
    /// </summary>
    public class VillageShop : MonoBehaviour
    {
        const float Counter = 1.017f;             // its top above the ground of the shop
        static readonly Vector3 Serve = new(0.13f, Counter, -1.15f);
        internal static readonly Vector3 Mouth = new(0.0015f, 0.045f, 0.345f);     // between his lips, from the head bone
        public const float Lasts = 60f;           // seconds a chai or a paan works
        const int MostPots = 6;

        public Interactable spot;
        public AudioSource coins;
        public Transform chaiGlass, paan;
        public ClayPot potPrefab;
        public Keeper keeper;                     // may be missing
        public Transform world;                   // pots he puts down belong to it

        public event Action<string> Sold;
        public IReadOnlyList<ClayPot> Pots => _pots;

        Player _p;
        ShopPanel _panel;
        bool _left, _greets;
        ShopItem _wish;
        readonly List<ClayPot> _pots = new();     // those he bought
        Interactable _put;

        void Start()
        {
            _p = Game.I.player;
            spot.normal = Use;
            chaiGlass.gameObject.SetActive(false);
            paan.gameObject.SetActive(false);
            _put = Interactable.Make("PUT", _p.transform, 2f, new Vector3(0, 0.4f, 0.6f), PutPot);
            _put.lead = -0.4f;                    // anything else in reach comes first
            _put.withLoad = true;
            _put.usable = false;
            foreach (var a in Save.Pots) Stand(NewPot(), a.at, M.Yaw(a.yaw));
        }

        void Update() => _put.usable = _p.carrying is ClayPot c && !_p.busy && _pots.Contains(c) && Room(_p, out _);

        // --- buying ---------------------------------------------------------------------------------

        public async Awaitable Use(Player p)
        {
            if (!await p.GoTo(spot.transform)) { p.busy = false; return; }
            var hud = Game.I.hud;
            _panel = hud.shop;
            _left = false;
            _wish = null;
            Vector3 here = p.transform.position;
            Look(here, false);
            p.hero.ShowLook("smug");
            if (keeper) keeper.Act("greet");
            _greets = true;
            Greet().Forget();
            await Async.Wait(0.35f);
            _panel.soldOut.Clear();
            _panel.Open(Game.I.data.paanShop);
            _panel.Buy += Want;
            _panel.Leave += Leave;
            int bought = 0;
            while (!_left)
            {
                bool full = _pots.Count >= MostPots;
                if (full != _panel.soldOut.Contains("matka")) { if (full) _panel.soldOut.Add("matka"); else _panel.soldOut.Remove("matka"); _panel.Refresh(); }
                if (_wish != null)
                {
                    var it = _wish;
                    _wish = null;
                    Hush();
                    if (Save.Money < it.price)
                    {
                        _panel.Refuse();
                        Save.AddCount("poor");
                        if (keeper) keeper.Act("laugh");
                        await Game.I.dialogue.Quiet();
                        await Say("shop_poor");
                        continue;
                    }
                    _panel.Busy = true;
                    Save.AddMoney(-it.price);
                    coins.PlayAt(coins.clip);
                    bought++;
                    if (keeper) keeper.Act("give");
                    await Game.I.dialogue.Quiet();
                    _panel.Show(false);
                    if (it.id != "matka") Look(here, true);
                    await Give(it.id);
                    Sold?.Invoke(it.id);
                    if (!p.carrying)
                    {
                        Look(here, false);
                        await Async.Wait(0.3f);
                        _panel.Show(true);
                    }
                    _panel.Busy = false;
                    if (p.carrying) break;
                }
                await Async.Frame();
            }
            _panel.Buy -= Want;
            _panel.Leave -= Leave;
            _panel.Show(false);
            Hush();
            var d = Game.I.dialogue;
            if (bought == 0) { await d.Quiet(); await Say("shop_out"); }
            else if (!d.Running) d.Play("shop_bye", true).Forget();
            d.Soft = d.Running;                   // Dada may finish while he walks away, unless somebody else speaks
            p.view.Release();
            p.busy = false;
        }

        /// the first words; if Dada is still calling him over, after that
        async Awaitable Greet()
        {
            await Game.I.dialogue.Quiet();
            if (!_greets) return;
            _greets = false;
            bool met = Save.Tally("dada") > 0;
            if (!met) Save.AddCount("dada");
            await Game.I.dialogue.Play(met ? "shop_in" : "shop_first", true);
        }

        /// he has decided: whoever speaks ends his sentence, and no more
        void Hush() { _greets = false; Game.I.dialogue.EndSoon(); }

        /// over his shoulder, far enough round that Dada's face is free; both on the left half beside the list; or from the side, to see his face
        void Look(Vector3 here, bool side)
        {
            if (side) _p.view.Frame(_p.Yaw + 98.5f, 2.3f, 1.55f, here - transform.forward * 0.12f + Vector3.up * 1.36f);
            else _p.view.Frame(_p.Yaw + 46f, 5.7f, 2.4f, here + transform.forward * 0.45f + transform.right * 0.62f + Vector3.up * 1.28f);
        }

        void Want(ShopItem it) { if (!_panel.Busy) _wish = it; }
        void Leave() => _left = true;

        async Awaitable Give(string id)
        {
            switch (id)
            {
                case "chai":
                    await ToMouth(chaiGlass, 3, 0.045f);
                    _p.chai = Lasts;
                    await Say("shop_chai");
                    Save.AddCount("chai");
                    if (Save.Tally("chai") % 2 == 0) await Riddle();
                    break;
                case "paan":
                    await ToMouth(paan, 1, 0f);
                    await Chew();
                    _p.paan = Lasts;
                    await Say("shop_paan");
                    break;
                case "matka":
                    var c = NewPot();
                    c.transform.SetPositionAndRotation(transform.TransformPoint(0, Counter, -1.08f), transform.rotation);
                    await _p.TakePot(c);
                    await Say("shop_matka");
                    break;
            }
        }

        /// with every second chai Dada has a riddle; whoever knows the answer gets the money back
        async Awaitable Riddle()
        {
            var d = Game.I.dialogue;
            await d.Quiet();
            Look(_p.transform.position, false);
            await d.Play("dada_paheli");
            if (!d.Chosen.StartsWith("paheli_sahi")) return;
            Save.AddCount("paheli");
            Save.AddMoney(Array.Find(Game.I.data.paanShop.items, i => i.id == "chai").price);
            coins.PlayAt(coins.clip);
        }

        /// his right hand fetches a small thing from the counter and brings it to his mouth
        async Awaitable ToMouth(Transform thing, int sips, float halfHigh)
        {
            var l = _p.hero.limbs;
            thing.localScale = Vector3.one * 0.01f;
            thing.SetLocalPositionAndRotation(Serve, Quaternion.identity);
            thing.gameObject.SetActive(true);
            Async.To(0.01f, 1.25f, 0.25f, v => thing.localScale = Vector3.one * v, Ease.BackOut).Forget();
            // the wrist goes beside and a little behind it, so that the fingers close round it
            Vector3 beside = transform.rotation * new Vector3(0.045f, 0.035f, -0.11f);
            l.handAt = thing.position + beside;
            Async.To(0f, 0.62f, 0.25f, v => l.gripR = v, Ease.InOut, 0.4f).Forget();
            await Async.Over(0.5f, k => { l.hand = k; l.bend = 20f * k; });
            await Async.Wait(0.15f);
            Vector3 from = thing.position;
            await Async.Over(0.7f, k => { l.bend = 20f * (1f - k); Hold(thing, Vector3.Lerp(from, MouthAt(halfHigh), k), 0f, beside); });
            for (int i = 0; i < sips; i++)
                await Async.Over(sips > 1 ? 0.62f : 0.2f, k => Hold(thing, MouthAt(halfHigh), halfHigh > 0f ? Mathf.Sin(k * Mathf.PI) * 54.4f : 0f, beside));
            if (halfHigh > 0f)                    // the empty glass goes back
            {
                Vector3 top = thing.position, home = transform.TransformPoint(Serve);
                await Async.Over(0.6f, k => { l.bend = 20f * k; Hold(thing, Vector3.Lerp(top, home, k), 0f, beside); });
            }
            else thing.gameObject.SetActive(false);
            await Async.Over(0.45f, k => { l.hand = 1f - k; l.bend = (halfHigh > 0f ? 20f : 0f) * (1f - k); l.gripR = 0.62f * Mathf.Clamp01(1f - k * 1.5f); });
            thing.gameObject.SetActive(false);
        }

        Vector3 MouthAt(float halfHigh)
        {
            var h = _p.hero;
            return h.HeadAt + h.HeadTurn * Mouth - Vector3.up * (halfHigh * 1.7f);
        }

        /// the thing at this place, tilted towards him, and his hand on it
        void Hold(Transform thing, Vector3 at, float tilt, Vector3 beside)
        {
            Quaternion b = transform.rotation * Quaternion.AngleAxis(-tilt, Vector3.right);
            Vector3 up = Vector3.up * 0.08f;
            thing.SetPositionAndRotation(at - (b * up - up), b);
            _p.hero.limbs.handAt = thing.position + beside;
        }

        async Awaitable Chew()
        {
            var f = _p.hero.face;
            f.speaking = 1f;
            await Async.Over(1.5f, k => f.jaw = 0.32f * Mathf.Abs(Mathf.Sin(k * Mathf.PI * 4f)), Ease.Linear);
            f.jaw = 0f;
            f.speaking = 0f;
        }

        /// until Sapuwa has said his part. Dada's answer goes on by itself: the camera is back on him and the list is open
        async Awaitable Say(string talk)
        {
            var d = Game.I.dialogue;
            d.Play(talk, true).Forget();
            while (d.Running && d.Speaker != Keeper.Name) await Async.Frame();
        }

        // --- pots he owns ---------------------------------------------------------------------------

        internal ClayPot NewPot()
        {
            var c = Instantiate(potPrefab, world);
            _pots.Add(c);
            c.Broke += x => { _pots.Remove(x); Note(); };
            return c;
        }

        static readonly Collider[] One = new Collider[1];

        /// where a pot would stand in front of him; false if there is no level and empty ground
        static bool Room(Player p, out Vector3 at)
        {
            at = p.transform.TransformPoint(0, 0, 0.52f);
            if (!Physics.Raycast(at + Vector3.up * 1.4f, Vector3.down, out var hit, 1.9f, Layers.SolidMask, QueryTriggerInteraction.Ignore)) return false;
            at = hit.point;
            return hit.normal.y >= 0.85f && Mathf.Abs(hit.point.y - p.transform.position.y) <= 0.35f
                && Physics.OverlapSphereNonAlloc(hit.point + Vector3.up * 0.24f, 0.17f, One, Layers.SolidMask, QueryTriggerInteraction.Ignore) == 0;
        }

        async Awaitable PutPot(Player p)
        {
            if (!Room(p, out Vector3 at) || p.carrying is not ClayPot c) return;
            p.busy = true;
            p.speed = 0f;
            Quaternion turn = M.Yaw(p.Yaw);
            await p.PutPot(world, at, turn);
            Stand(c, at, turn);
            Note();
            p.busy = false;
        }

        /// it stands there: one can bump into it and take it again
        void Stand(ClayPot c, Vector3 at, Quaternion turn)
        {
            c.transform.SetPositionAndRotation(at, turn);
            var body = new GameObject("Body") { layer = Layers.Solid };
            body.transform.SetParent(c.transform, false);
            var round = body.AddComponent<CapsuleCollider>();
            round.radius = 0.16f;
            round.height = 1.2f;                  // higher than the pot, or he would climb over it as over a doorstep
            round.center = new Vector3(0, 0.5f, 0);
            Interactable take = null;
            take = Interactable.Make("TAKE", c.transform, 1.1f, new Vector3(0, 0.2f, 0), async p =>
            {
                p.busy = true;
                p.speed = 0f;
                Destroy(take.gameObject);
                Destroy(body);
                await p.TakePot(c);
                Note();
                p.busy = false;
            });
            Physics.SyncTransforms();
        }

        void Note()
        {
            var a = new List<Save.PotPlace>();
            foreach (var c in _pots) if (c && c != _p.carrying) a.Add(new Save.PotPlace { at = c.transform.position, yaw = c.transform.eulerAngles.y });
            Save.KeepPots(a);
        }
    }
}
