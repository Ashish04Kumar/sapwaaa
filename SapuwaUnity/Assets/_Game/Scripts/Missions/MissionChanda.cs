using UnityEngine;

namespace Sapuwa
{
    /// <summary>
    /// Mission 11, "Chanda Chor Kaun?": the money for the fair is gone. Three clues in any order, then say who it was. Every
    /// wrong name costs money. The box lies in the haystack; the next morning the fair stands.
    /// </summary>
    [DefaultExecutionOrder(161)]                  // after the laddoos: loudspeaker and Sheru belong to whoever comes last
    public class MissionChanda : MonoBehaviour
    {
        const string Id = "M11";
        const int Fine = 10;
        static readonly Vector3 Arms = new(0, 0.84f, 0.36f);          // the box, in his own space

        public Player player;
        public Sheru sheru;
        public Keeper keeper;
        public Amma amma;
        public Interactable ground, dada, stack;  // where the box stood; the shop; the hay
        public Transform mark;                    // the arrow on the screen follows it: the nearest clue
        public Transform box;

        internal bool[] _seen = new bool[3];      // ground, Sheru, Dada
        internal int _wrong;

        void Start()
        {
            ground.instead = Ground;
            dada.instead = Ask;
            stack.instead = Dig;
            dada.lead = 0.6f;
            Missions.StepChanged += SetUp;
            SetUp();
        }

        void OnDestroy() => Missions.StepChanged -= SetUp;

        void SetUp()
        {
            bool clues = Missions.IsOn(Id, "clues");
            if (Missions.IsNew(Id)) amma.spot.instead = Begin;
            else if (Missions.IsOn(Id, "accuse")) amma.spot.instead = Accuse;
            else if (Missions.IsOn(Id, "back")) amma.spot.instead = Back;
            amma.spot.withLoad = Missions.IsOn(Id, "back");
            ground.usable = clues && !_seen[0];
            if (clues) sheru.spot.instead = _seen[1] ? null : Question;
            dada.usable = clues && !_seen[2];
            stack.usable = Missions.IsOn(Id, "hay");
        }

        void Update()
        {
            if (!Missions.IsOn(Id, "clues")) return;
            float near = float.MaxValue;
            for (int i = 0; i < 3; i++)
            {
                if (_seen[i]) continue;
                Vector3 at = i == 0 ? ground.Focus : i == 1 ? sheru.transform.position : dada.transform.position;
                float far = M.FlatDistance(at, player.transform.position);
                if (far < near) { near = far; mark.position = at.Flat(); }
            }
        }

        void Found(int i)
        {
            _seen[i] = true;
            int left = System.Array.FindAll(_seen, s => !s).Length;
            if (left > 0) Missions.SetNote($" ({left} clues left)");
            else { Missions.SetNote(""); Missions.Go("accuse"); }
        }

        // --- the story ------------------------------------------------------------------------------

        async Awaitable Begin(Player p)
        {
            if (await p.GoTo(amma.spot.transform))
            {
                await amma.Scene(p, "m11_start");
                _seen = new bool[3];
                _wrong = 0;
                Missions.Start(Id);
                Missions.SetNote(" (3 clues left)");
            }
            p.busy = false;
        }

        /// down on one knee like a real inspector
        async Awaitable Ground(Player p)
        {
            if (await p.GoTo(ground.transform))
            {
                p.view.Frame(p.Yaw + 180f - 48f, 9f, 2.5f, p.transform.position + p.transform.forward * 0.3f + Vector3.up * 0.85f);
                await Crouch(p, 1f);
                await Game.I.dialogue.Play("m11_haat");
                await Crouch(p, 0f);
                p.view.Release();
                Found(0);
            }
            p.busy = false;
        }

        static async Awaitable Crouch(Player p, float deep)
        {
            var h = p.hero; var l = h.limbs;
            float bend = l.bend, seat = h.Seat;
            await Async.Over(0.55f, k => { l.bend = Mathf.Lerp(bend, 42f * deep, k); h.Seat = Mathf.Lerp(seat, -0.36f * deep, k); });
        }

        async Awaitable Question(Player p)
        {
            if (await p.GoTo(sheru.spot.transform))
            {
                await sheru.Scene(p, "m11_sheru");
                Found(1);
            }
            p.busy = false;
        }

        async Awaitable Ask(Player p)
        {
            if (await p.GoTo(dada.transform))
            {
                await keeper.Scene(p, "m11_dada");
                Found(2);
            }
            p.busy = false;
        }

        async Awaitable Accuse(Player p)
        {
            if (await p.GoTo(amma.spot.transform))
            {
                var d = Game.I.dialogue;
                d.Answered += Count;
                try { await amma.Scene(p, "m11_kaun"); }
                finally { d.Answered -= Count; }
                Missions.Go("hay");
            }
            p.busy = false;
        }

        void Count(string talk)
        {
            if (talk == "m11_sahi") return;
            _wrong++;
            int pay = Mathf.Min(Fine, Save.Money);
            if (pay > 0) Save.AddMoney(-pay);
        }

        async Awaitable Dig(Player p)
        {
            if (await p.GoTo(stack.transform))
            {
                var l = p.hero.limbs;
                Transform h = p.hero.transform;
                Vector3 from = stack.Focus;
                void Reach(Vector3 at) { l.handAt = at + h.right * 0.16f; l.handLAt = at - h.right * 0.16f; }
                p.view.Frame(p.Yaw + 180f + 50f, 6f, 2.6f, p.transform.position + p.transform.forward * 0.3f + Vector3.up * 1.05f);
                Reach(from);
                await Async.Over(0.35f, k => { l.hand = l.handL = k; l.bend = 30f * k; }, Ease.Linear);
                await Async.Over(1.1f, k => Reach(from + h.right * (0.10f * Mathf.Sin(k * Mathf.PI * 6f))), Ease.Linear);      // rummages
                box.gameObject.SetActive(true);
                box.SetParent(transform, true);
                p.carrying = this;
                await Async.Over(0.55f, k =>
                {
                    Vector3 at = Vector3.Lerp(from, h.TransformPoint(Arms), k);
                    box.SetPositionAndRotation(at, h.rotation);
                    Reach(at);
                    l.hold = k; l.bend = 30f * (1f - k);
                }, Ease.Linear);
                l.hand = l.handL = 0f;
                box.SetParent(h, true);
                box.SetLocalPositionAndRotation(Arms, Quaternion.identity);
                await Game.I.dialogue.Play("m11_hay");
                p.view.Release();
                Missions.Go("back");
            }
            p.busy = false;
        }

        async Awaitable Back(Player p)
        {
            if (await p.GoTo(amma.spot.transform))
            {
                await amma.Scene(p, "m11_end");
                var hud = Game.I.hud;
                await hud.Fade(true, 0.6f);                           // night, and the next morning
                p.hero.limbs.hold = 0f;
                p.carrying = null;
                box.SetParent(transform, false);
                box.gameObject.SetActive(false);
                Missions.Complete(_wrong == 0 ? Missions.Running.bonus : 0);
                await Async.Wait(0.5f);
                await hud.Fade(false, 0.6f);
            }
            p.busy = false;
        }
    }
}
