using UnityEngine;

namespace Sapuwa
{
    /// <summary>The string bed: sit down, say something, stand up again with the button or the stick.</summary>
    public class Charpai : MonoBehaviour
    {
        const float Lift = 0.062f;                // the bed is this much higher than the chair the clip was made for
        const float Back = 0.17f;                 // he slides this far back onto it while sitting down

        public Interactable spot;

        void Awake() => spot.normal = Use;

        public async Awaitable Use(Player p)
        {
            if (p.interactor.held == spot) { p.interactor.held = null; return; }      // he is sitting: get up
            if (!await p.GoTo(spot.transform)) { p.busy = false; return; }
            var h = p.hero;
            p.view.Frame(p.Yaw + 180f + 31.5f, 4.6f, 2.6f, p.transform.position + Vector3.up * 0.95f);
            Slide(h, -Back, Lift, 0.75f, 0.3f).Forget();
            await h.Act("sit_down");
            h.Act("sit", 0.15f).Forget();
            h.ShowLook("smug");
            await Async.Wait(0.4f);
            await Game.I.dialogue.Play("cot");
            spot.verb = "STAND";
            p.interactor.held = spot;
            while (p.interactor.held == spot && Steering.Move.magnitude < 0.3f) await Async.Frame();
            p.interactor.held = null;
            spot.verb = "SIT";
            Slide(h, 0f, 0f, 0.7f, 0.1f).Forget();
            await h.Act("stand_up");
            h.Idle();
            p.view.Release();
            p.busy = false;
        }

        static async Awaitable Slide(Hero h, float forward, float lift, float time, float wait)
        {
            float z = h.transform.localPosition.z, y = h.Seat;
            await Async.Over(time, k =>
            {
                var at = h.transform.localPosition;
                at.z = Mathf.Lerp(z, forward, k);
                h.transform.localPosition = at;
                h.Seat = Mathf.Lerp(y, lift, k);
            }, Ease.InOut, wait);
        }
    }
}
