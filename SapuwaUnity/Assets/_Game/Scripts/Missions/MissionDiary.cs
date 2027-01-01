using System;
using UnityEngine;

namespace Sapuwa
{
    /// <summary>
    /// Mission 9, "Udhaar Ki Diary": the wind has the pages of Dada's book of debts. They rest, flee when somebody comes near,
    /// get tired and can be caught. Then Sheru offers money for the pages with his name: take it, or stay honest.
    /// </summary>
    [DefaultExecutionOrder(160)]                  // Sheru belongs to whoever comes last
    public class MissionDiary : MonoBehaviour
    {
        const string Id = "M09";
        const float Shy = 4.6f, Catch = 1.15f;    // metres at which a page flees, and at which he has it
        const float Flies = 4.3f;                 // metres per second: a runner is faster, a walker is not
        const float Breath = 1.5f;                // so long it can flee,
        const float Tired = 1.3f;                 // and so long it rests then
        const float Leash = 8f;                   // never further away from its place
        const float High = 1.15f;
        const int Bribe = 50;

        public Player player;
        public Sheru sheru;
        public Keeper keeper;
        public Interactable dada;
        public Transform[] pages;
        public Transform mark;                    // the arrow on the screen follows it: the nearest page

        internal class Page { public Transform t; public Vector3 home; public float flee, rest, phase; public bool had; public Vector3 way; }
        internal Page[] _pages = Array.Empty<Page>();
        internal bool _sold;
        int _had;
        bool _told;

        void Start()
        {
            _pages = Array.ConvertAll(pages, t => new Page { t = t, home = t.position, phase = t.GetSiblingIndex() * 1.7f });
            dada.instead = p => Missions.IsOn(Id, "back") ? Back(p) : Begin(p);
            Missions.StepChanged += SetUp;
            SetUp();
        }

        void OnDestroy() => Missions.StepChanged -= SetUp;

        void SetUp()
        {
            bool on = Missions.IsOn(Id, "pages");
            dada.usable = Missions.IsNew(Id) || Missions.IsOn(Id, "back");
            if (Missions.IsOn(Id, "sheru")) sheru.spot.instead = Offer;
            foreach (var g in _pages) g.t.gameObject.SetActive(on && !g.had);
        }

        // --- the pages ------------------------------------------------------------------------------

        void Update()
        {
            if (!Missions.IsOn(Id, "pages")) return;
            float dt = Time.deltaTime, near = float.MaxValue;
            Vector3 me = player.transform.position;
            foreach (var g in _pages)
            {
                if (g.had) continue;
                float away = M.FlatDistance(g.t.position, me);
                if (away < near) { near = away; mark.position = g.t.position.Flat(); }
                if (away < Catch && !player.busy) { Take(g).Forget(); return; }
                Fly(g, me, away, dt);
            }
        }

        void Fly(Page g, Vector3 me, float away, float dt)
        {
            Vector3 at = g.t.position;
            if (g.rest > 0f) g.rest -= dt;
            else if (away < Shy && player.speed > 0.3f)
            {
                if (g.flee <= 0f)
                {
                    g.flee = Breath;
                    if (away < 4f) { _told = !_told; if (_told) Game.I.dialogue.Play("m09_flee", true).Forget(); }
                }
                // away from him, but not out of its corner of the village
                Vector3 off = (at - me).Flat().normalized, home = (g.home - at).Flat();
                g.way = Free(at, (off + home * (home.magnitude / (Leash * Leash))).normalized);
            }
            if (g.flee > 0f)
            {
                at += g.way * (Flies * Mathf.Clamp01(g.flee * 3f) * dt);
                if ((g.flee -= dt) <= 0f) g.rest = Tired;
            }
            g.phase += dt * (g.flee > 0f ? 9f : 2.2f);
            at.y = g.home.y + High + 0.16f * Mathf.Sin(g.phase) + (g.flee > 0f ? 0.2f : 0f);
            g.t.SetPositionAndRotation(at, Quaternion.Euler(35f * Mathf.Sin(g.phase * 0.9f), g.phase * 40f, 30f * Mathf.Cos(g.phase * 1.3f)));
        }

        /// this way, or beside whatever stands there
        static Vector3 Free(Vector3 at, Vector3 way)
        {
            for (int k = 0; k < Turns.Length; k++)
            {
                Vector3 w = M.Yaw(Turns[k]) * way;
                if (!Physics.SphereCast(at.Flat() + Vector3.up, 0.35f, w, out _, 1.6f, Layers.VehicleMask, QueryTriggerInteraction.Ignore)) return w;
            }
            return Vector3.zero;
        }
        static readonly float[] Turns = { 0f, 40f, -40f, 80f, -80f, 120f, -120f };

        async Awaitable Take(Page g)
        {
            g.had = true;
            _had++;
            var l = player.hero.limbs;
            Vector3 from = g.t.position;
            await Async.Over(0.22f, k => { l.handAt = Vector3.Lerp(player.hero.HandR.position, g.t.position, 0.7f); l.hand = k; g.t.position = Vector3.Lerp(from, player.hero.MiddleR.position, k); g.t.localScale = Vector3.one * (1f - 0.6f * k); }, Ease.Linear);
            g.t.gameObject.SetActive(false);
            g.t.localScale = Vector3.one;
            Async.Over(0.3f, k => l.hand = 1f - k, Ease.Linear).Forget();
            if (!Missions.IsOn(Id, "pages")) return;
            string talk = "m09_page" + _had;
            if (_had < _pages.Length)
            {
                Missions.SetNote($" ({_pages.Length - _had} left)");
                Game.I.dialogue.Play(talk, true).Forget();
                return;
            }
            Missions.SetNote("");
            await Game.I.dialogue.Play(talk, true);
            if (Missions.IsOn(Id, "pages")) Missions.Go("sheru");
        }

        // --- the story ------------------------------------------------------------------------------

        async Awaitable Begin(Player p)
        {
            if (await p.GoTo(dada.transform))
            {
                await keeper.Scene(p, "m09_start");
                _had = 0;
                _sold = false;
                foreach (var g in _pages) { g.had = false; g.flee = g.rest = 0f; g.t.position = g.home + Vector3.up * High; }
                Missions.Start(Id);
                Missions.SetNote($" ({_pages.Length} left)");
            }
            p.busy = false;
        }

        async Awaitable Offer(Player p)
        {
            if (await p.GoTo(sheru.spot.transform))
            {
                await sheru.Scene(p, "m09_sheru");
                _sold = Game.I.dialogue.Chosen == "m09_sauda";
                if (_sold) Save.AddMoney(Bribe);
                Missions.Go("back");
            }
            p.busy = false;
        }

        async Awaitable Back(Player p)
        {
            if (await p.GoTo(dada.transform))
            {
                await keeper.Scene(p, _sold ? "m09_end_sauda" : "m09_end_sach");
                if (!_sold && Save.Tally("gamchha") == 0) Save.AddCount("gamchha");
                Missions.Complete(_sold ? 0 : Missions.Running.bonus);
            }
            p.busy = false;
        }
    }
}
