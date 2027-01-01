using System;
using UnityEngine;

namespace Sapuwa
{
    /// <summary>
    /// The tin trunk beside the string bed, and what Sapuwa has on. He begins without anything; what is in the trunk is bought
    /// or earned (Data/story.json, "wear"), and every piece can be taken off again. One thing for each place: head, eyes, neck.
    /// </summary>
    public class Wardrobe : MonoBehaviour
    {
        [Serializable] public class Piece { public string id; public Renderer[] parts; }

        const float Open = -112f;                 // degrees the lid turns back

        public Player player;
        public Interactable spot;
        public Transform lid;
        public AudioSource creak, coins;
        public Piece[] pieces;
        public Transform nose;                    // mission 5 puts Sheru's glasses here; then his own stay away

        static Wardrobe _i;
        ShopDef _list;
        WearDef[] _all;
        WearDef _wish;
        bool _left, _borrowed;
        float _angle;

        void Awake() { _i = this; spot.normal = Use; }

        void Start()
        {
            _all = Game.I.data.wear;
            _list = new ShopDef { title = "TIN TRUNK", items = Array.ConvertAll(_all, w => new ShopItem { id = w.id, name = w.name, hint = w.hint, price = w.price }) };
            Save.Counted += Earned;
            Show();
        }

        void OnDestroy() => Save.Counted -= Earned;

        void Update()
        {
            bool b = nose.childCount > 0;
            if (b != _borrowed) { _borrowed = b; Show(); }
        }

        void Show()
        {
            foreach (var p in pieces)
            {
                bool on = Save.Wears(p.id) && !(_borrowed && p.id == "chashma");
                foreach (var r in p.parts) r.enabled = on;
            }
        }

        /// something in the trunk is his now
        void Earned(string what)
        {
            foreach (var w in _all)
                if (w.need != "" && !Save.Owns(w.id) && (what == w.need || what == "feat:" + w.need) && Feats.Earned(w)) Game.I.hud.notices.Say("IN THE TRUNK", w.name);
        }

        /// on or off; whatever was in the same place goes back into the trunk
        public static void Put(string id, bool on)
        {
            var me = Array.Find(_i._all, w => w.id == id);
            if (on) foreach (var w in _i._all) if (w != me && w.slot == me.slot) Save.Wear(w.id, false);
            Save.Wear(id, on);
            _i.Show();
        }

        // --- the trunk ------------------------------------------------------------------------------

        static (string, bool) Word(ShopItem it)
        {
            var w = Array.Find(_i._all, x => x.id == it.id);
            if (Save.Owns(w.id)) return (Save.Wears(w.id) ? "TAKE OFF" : "WEAR", false);
            if (w.need != "") return Feats.Earned(w) ? ("TAKE", false) : ("LOCKED", true);
            return (null, false);
        }

        public async Awaitable Use(Player p)
        {
            if (!await p.GoTo(spot.transform)) { p.busy = false; return; }
            var panel = Game.I.hud.shop;
            _left = false; _wish = null;
            // from the other side of the trunk: he on the left, the list on the right
            p.view.Frame(p.Yaw + 180f + 24f, 3f, 2.3f, p.transform.position + Vector3.up * 1.22f - p.transform.right * 0.62f);
            p.hero.ShowLook("smug");
            creak.PlayAt(creak.clip, 0.62f, 0.05f);
            await Lid(Open);
            panel.soldOut.Clear();
            panel.Word = Word;
            panel.Open(_list);
            panel.Buy += Want;
            panel.Leave += Leave;
            while (!_left)
            {
                if (_wish != null) { var w = _wish; _wish = null; Choose(w, panel); }
                await Async.Frame();
            }
            panel.Buy -= Want;
            panel.Leave -= Leave;
            panel.Show(false);
            panel.Word = null;
            var d = Game.I.dialogue;
            d.Soft = d.Running;
            creak.PlayAt(creak.clip, 0.7f, 0.05f);
            Lid(0f).Forget();
            p.view.Release();
            p.busy = false;
        }

        void Want(ShopItem it) => _wish = Array.Find(_all, w => w.id == it.id);
        void Leave() => _left = true;

        void Choose(WearDef w, ShopPanel panel)
        {
            bool mine = Save.Owns(w.id);
            if (!mine && (w.need != "" ? !Feats.Earned(w) : Save.Money < w.price))
            {
                panel.Refuse();
                if (w.need == "") Save.AddCount("poor");
                return;
            }
            if (!mine)
            {
                if (w.price > 0) { Save.AddMoney(-w.price); coins.PlayAt(coins.clip); }
                Save.Own(w.id);
            }
            bool on = !Save.Wears(w.id);
            Put(w.id, on);
            panel.Refresh();
            player.hero.ShowLook(on ? "grin" : "smug");
            if (on && !mine || !Game.I.dialogue.Running) Say(on ? "wear" : "wear_off").Forget();
        }

        static async Awaitable Say(string talk)
        {
            Game.I.dialogue.EndSoon();
            await Game.I.dialogue.Play(talk, true);
        }

        async Awaitable Lid(float to)
        {
            float a = _angle;
            await Async.Over(0.55f, k => { _angle = Mathf.Lerp(a, to, k); lid.localRotation = Quaternion.Euler(_angle, 0, 0); }, Ease.InOut);
        }
    }
}
