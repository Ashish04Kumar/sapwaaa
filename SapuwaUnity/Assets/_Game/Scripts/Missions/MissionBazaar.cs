using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace Sapuwa
{
    /// <summary>
    /// Mission 8, "Bazaar Mein Bholu": the market stands alone, because all sellers are at lunch, and Bholu eats from stall to
    /// stall. Shoo him away three times before everything is gone. The fourth stall sells chillies: he runs to the pump and
    /// needs water. Sheru watches all this from the top of a cart, where it is safe.
    /// </summary>
    [DefaultExecutionOrder(150)]                  // Bholu and Sheru belong to whoever comes last
    public class MissionBazaar : MonoBehaviour
    {
        const string Id = "M08";
        const float Hunger = 0.030f;              // of all vegetables, in one second
        const float Good = 0.5f;                  // so much left is worth the bonus
        const float Trot = 3.3f;

        public Player player;
        public Sheru sheru;
        public Bull bull;
        public Keeper keeper;
        public HandPump pump;
        public Interactable dada, shoo, cart;
        public Transform[] eats;                  // where Bholu stands at each stall; the last one sells chillies
        public MeshFilter[] goods;                // what lies there
        public Transform inside, outside;         // of the gate
        public Transform[] toPump;                // the way there; the last one is where he drinks
        public Transform stand, down;             // Sheru on the cart, and beside it
        public AudioSource munch;

        internal float _stock = 1f;
        internal int _stall = -1;
        internal bool _scared, _scene;
        bool _tried, _atPump, _hushed;
        float _nod;
        Mesh[] _heap;
        internal int[] _all;                      // corners of the triangles in a full heap
        float[] _left;
        Vector3 _homeAt; float _homeYaw;

        void Start()
        {
            _homeAt = bull.transform.position; _homeYaw = bull.Yaw;
            _heap = new Mesh[goods.Length]; _all = new int[goods.Length]; _left = new float[goods.Length];
            for (int i = 0; i < goods.Length; i++) { _heap[i] = goods[i].mesh; _all[i] = (int)_heap[i].GetIndexCount(0); _left[i] = 1f; }
            dada.instead = Begin;
            shoo.instead = Shoo;
            cart.instead = End;
            Missions.StepChanged += SetUp;
            SetUp();
        }

        void OnDestroy()
        {
            Missions.StepChanged -= SetUp;
            foreach (var m in _heap ?? Array.Empty<Mesh>()) Destroy(m);
        }

        void SetUp()
        {
            bool on = Missions.IsRunning(Id);
            dada.usable = Missions.IsNew(Id);
            cart.usable = Missions.IsOn(Id, "back");
            if (on) pump.spot.instead = Missions.IsOn(Id, "water") ? Water : null;
            if (on) bull.spot.usable = false;
            if (on || _hushed) keeper.hush = _hushed = on;                     // he has no time to call customers
        }

        /// how much of a heap is still there; the topmost things go first
        void Leave(int i, float part)
        {
            _left[i] = part;
            _heap[i].SetSubMesh(0, new SubMeshDescriptor(0, Mathf.CeilToInt(_all[i] / 3 * Mathf.Clamp01(part)) * 3) { vertexCount = _heap[i].vertexCount, bounds = _heap[i].bounds },
                MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontNotifyMeshUsers);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            bool eats = _stall >= 0 && !bull.Walking && !_scared;
            float nod = Mathf.MoveTowards(_nod, eats ? 0.82f + 0.16f * Mathf.Sin(Time.time * 5.5f) : 0f, dt * 2.2f);
            if (nod != 0f || _nod != 0f) bull.nod = nod;                       // otherwise his head belongs to others, such as Ludo
            _nod = nod;
            if (eats != munch.isPlaying) { if (eats) munch.PlayAt(munch.clip, -5f, 0.06f); else munch.Stop(); }
            shoo.usable = eats && !_scene && Missions.IsOn(Id, "shoo");
            if (Missions.IsOn(Id, "shoo") && !_scene && eats)
            {
                _stock = Mathf.Max(_stock - Hunger * dt, 0f);
                Leave(_stall, _left[_stall] - Hunger * 2.4f * dt);
                Missions.Meter = _stock;
                if (_stock <= 0f && !player.busy) Lost().Forget();
            }
            // the sellers fill the baskets again while nobody looks
            if (Missions.Running == null && Array.Exists(_left, x => x < 1f) && !Array.Exists(goods, g => g.GetComponent<Renderer>().isVisible)) Fill();
        }

        void Fill() { for (int i = 0; i < goods.Length; i++) Leave(i, 1f); }

        // --- the story ------------------------------------------------------------------------------

        async Awaitable Begin(Player p)
        {
            if (await p.GoTo(dada.transform))
            {
                p.busy = true;
                await keeper.Scene(p, _tried ? "m08_again" : "m08_start");
                _tried = true;
                var hud = Game.I.hud;
                await hud.Fade(true);
                Fill();
                bull.Put(eats[0].position); bull.Yaw = eats[0].eulerAngles.y;
                sheru.taken = true;
                sheru.solid.enabled = sheru.spot.usable = false;
                sheru.transform.SetPositionAndRotation(stand.position, stand.rotation);
                sheru.Show("idle", 0f);
                sheru.Feel("scared");
                _stall = 0; _stock = 1f; _scared = _atPump = false;
                Missions.Start(Id);
                await hud.Fade(false);
                Arrive().Forget();
            }
            p.busy = false;
        }

        async Awaitable Arrive()
        {
            Vector3 mid = (inside.position + eats[2].position) / 2f;
            while (player.busy || M.FlatDistance(player.transform.position, inside.position) > 3f && M.FlatDistance(player.transform.position, mid) > 6f) await Async.Frame();
            var p = player;
            _scene = p.busy = true;
            p.view.Frame(eats[0].eulerAngles.y + 52f, 6f, 3.2f, bull.transform.position + bull.transform.forward * 0.7f + Vector3.up * 1.05f);
            await Async.Wait(1.8f);
            float to = M.Yaw(sheru.transform.position - p.transform.position), from = p.Yaw;
            await Async.Over(0.25f, k => p.Yaw = Mathf.LerpAngle(from, to, k));
            await Talk("m08_arrive");
            Missions.Least = Good;
            Missions.Meter = _stock;
            Missions.Go("shoo");
            _scene = p.busy = false;
        }

        /// the picture shows whoever speaks
        async Awaitable Talk(string talk)
        {
            var d = Game.I.dialogue;
            var v = player.view;
            await d.Room(talk);
            void Cut(string who, string text)
            {
                if (text == "") return;
                if (who == Sheru.Name) v.Frame(sheru.Yaw + 180f + 24f, -7f, 3.1f, sheru.transform.position + Vector3.up * 0.95f);
                else if (who == "Bholu") v.Frame(bull.Yaw + 180f - 40f, 4f, 3f, bull.transform.TransformPoint(0, 1.1f, 0.8f));
                else v.Frame(player.Yaw + 180f + 28f, 3f, 2.3f, player.transform.position + Vector3.up * 1.42f);
            }
            d.LineStarted += Cut;
            try { await d.Play(talk); }
            finally { d.LineStarted -= Cut; }
            v.Release();
        }

        // --- hunting --------------------------------------------------------------------------------

        async Awaitable Shoo(Player p)
        {
            p.busy = true;
            int n = _stall;
            p.speed = 0f;
            Transform h = p.hero.transform;
            var l = p.hero.limbs;
            float from = p.Yaw, to = M.Yaw(bull.transform.TransformPoint(0, 0, 0.6f) - p.transform.position);
            Async.Over(0.2f, k => p.Yaw = Mathf.LerpAngle(from, to, k)).Forget();
            var d = Game.I.dialogue;
            d.Play("m08_shoo" + (n + 1), true).Forget();
            await Async.Over(0.85f, k =>
            {
                l.hand = l.handL = Mathf.Clamp01(k * 6f) * Mathf.Clamp01((1f - k) * 6f);
                float w = 0.17f * Mathf.Sin(k * Mathf.PI * 7f);
                l.handAt = h.TransformPoint(0.36f + w, 1.72f, 0.34f); l.handLAt = h.TransformPoint(-0.36f + w, 1.72f, 0.34f);
            }, Ease.Linear);
            l.hand = l.handL = 0f;
            Next(n + 1).Forget();
            p.busy = false;
        }

        /// he is scared for a moment, then he is hungry again
        async Awaitable Next(int n)
        {
            _scared = true;
            bull.Snort(true);
            await Async.Wait(0.35f);
            Say(n).Forget();
            // round in the middle of the lane, not through the tables
            Vector3 here = bull.transform.position, there = eats[n].position;
            Vector3 Middle(Vector3 v) => new(v.x, v.y, inside.position.z);
            await bull.Go(Vector3.Lerp(here, Middle(there), 0.4f), Trot, true);
            await bull.Go(Vector3.Lerp(Middle(there), there, 0.35f), Trot, true);
            await bull.Go(there, Trot);
            await bull.Turn(eats[n].eulerAngles.y);
            _stall = n;
            _scared = false;
            if (n == eats.Length - 1) Chilli().Forget();
        }

        async Awaitable Say(int n)
        {
            if (n <= 2) await Game.I.dialogue.Play("m08_run", true);
        }

        async Awaitable Chilli()
        {
            _scene = true;
            while (player.busy) await Async.Frame();
            var p = player;
            p.busy = true;
            p.view.Frame(bull.Yaw + 48f, 8f, 3f, bull.transform.TransformPoint(0, 0.95f, 0.9f));
            Async.To(1f, 0.72f, 1.5f, v => Leave(_stall, v), Ease.Linear).Forget();
            float from = p.Yaw, to = M.Yaw(bull.transform.position - p.transform.position);
            await Async.Over(0.25f, k => p.Yaw = Mathf.LerpAngle(from, to, k));
            await Async.Wait(1.3f);
            _scared = true;
            Run().Forget();
            await Talk("m08_mirchi");
            Missions.Meter = -1f;
            Missions.Go("water");
            _scene = p.busy = false;
        }

        /// out of the gate and to the pump, after the first hard snort
        async Awaitable Run()
        {
            var d = Game.I.dialogue;
            bool hot = false;
            void Hear(string who, string text) { if (who == "Bholu") hot = true; }
            d.LineStarted += Hear;
            for (float t = 0; !hot && t < 6f; t += Time.deltaTime) await Async.Frame();
            d.LineStarted -= Hear;
            await Async.Wait(1.5f);
            _stall = -1;
            await bull.Go(inside.position, 3.8f, true);
            await bull.Go(outside.position, 3.8f, true);
            for (int i = 0; i < toPump.Length; i++) await bull.Go(toPump[i].position, 3.8f, i < toPump.Length - 1);
            await bull.Turn(toPump[^1].eulerAngles.y);
            _atPump = true;
        }

        async Awaitable Water(Player p)
        {
            if (await p.GoTo(pump.spot.transform))
            {
                var d = Game.I.dialogue;
                await d.Room("m08_pump");
                p.view.Frame(p.Yaw + 180f + 60f, 5.7f, 3.3f, pump.transform.TransformPoint(new Vector3(0.1f, 1.05f, 0.1f)));
                await pump.Pump(p.hero);
                await d.Play("m08_pump");
                while (!_atPump) await Async.Frame();
                Vector3 mid = Vector3.Lerp(pump.HomeAt, p.transform.position, 0.3f);
                p.view.Frame(bull.Yaw + 74f, 7f, 3.5f, new Vector3(mid.x, p.transform.position.y + 0.95f, mid.z));
                await bull.Drink(pump.bucket);
                await d.Play("m08_drunk");
                p.view.Release();
                Missions.Go("back");
                Home().Forget();
            }
            p.busy = false;
        }

        async Awaitable Home()
        {
            await bull.Go(_homeAt, 1.1f);
            await bull.Turn(_homeYaw);
        }

        async Awaitable End(Player p)
        {
            if (await p.GoTo(cart.transform))
            {
                _scene = true;
                await Talk("m08_end");
                p.view.Frame(sheru.Yaw + 180f + 40f, 4f, 4f, Vector3.Lerp(stand.position, down.position, 0.6f) + Vector3.up * 1.1f);
                await sheru.StandUp(down.position, down.eulerAngles.y);
                sheru.Feel("smug");
                await Async.Wait(0.8f);
                p.view.Release();
                _tried = false;
                Missions.Complete(_stock >= Good ? Missions.Running.bonus : 0);
                _scene = false;
                bull.spot.usable = true;
                SheruHome().Forget();
            }
            p.busy = false;
        }

        async Awaitable SheruHome()
        {
            await sheru.WalkTo(inside.position, sheru.Yaw, 1.9f);
            await sheru.WalkTo(outside.position, sheru.Yaw, 1.9f);
            sheru.taken = false;
            await sheru.GoHome(1.9f);
        }

        /// nothing is left to save
        async Awaitable Lost()
        {
            var p = player;
            _scene = p.busy = true;
            await Talk("m08_fail");
            var hud = Game.I.hud;
            await hud.Fade(true);
            _stall = -1;
            bull.Put(_homeAt); bull.Yaw = _homeYaw;
            bull.spot.usable = true;
            sheru.BeHome();
            Missions.Fail();
            _scene = false;
            await hud.Fade(false);
            p.busy = false;
        }
    }
}
