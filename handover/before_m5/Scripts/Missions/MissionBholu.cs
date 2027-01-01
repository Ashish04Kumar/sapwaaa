using UnityEngine;

namespace Sapuwa
{
    /// <summary>
    /// Mission 1, "Bholu Ki Pyaas": talk to Bholu, fill the bucket, carry it to him without running, get fifty rupees.
    /// Only this file knows the story. The pump, the bucket and the bull know nothing about missions.
    /// </summary>
    public class MissionBholu : MonoBehaviour
    {
        const string Id = "M01";

        public Player player;
        public HandPump pump;
        public Bull bull;

        void Start()
        {
            Missions.StepChanged += SetUp;
            pump.Pumped += () => { if (Missions.IsOn(Id, "fill")) Missions.Go("take"); };
            pump.bucket.Spilt += () => Spilt().Forget();
            SetUp();
        }

        void OnDestroy() => Missions.StepChanged -= SetUp;

        /// what the buttons do at this point of the story
        void SetUp()
        {
            bool fill = Missions.IsOn(Id, "fill"), take = Missions.IsOn(Id, "take"), give = Missions.IsOn(Id, "give");
            bull.spot.instead = Missions.IsNew(Id) ? Begin : give ? Give : null;
            bull.spot.verb = give ? "GIVE" : "TALK";
            bull.spot.withLoad = give;
            pump.talk = fill ? "m01_full" : "pump";
            bool again = fill && player.carrying != null;
            pump.spot.usable = !take;
            var b = pump.bucketSpot;
            b.usable = take || again;
            b.withLoad = again;
            b.verb = again ? "REFILL" : "TAKE";
            b.instead = again ? Refill : Take;
        }

        async Awaitable Begin(Player p) { if (await bull.Talk(p, "m01_start")) Missions.Start(Id); }

        async Awaitable Take(Player p)
        {
            if (await p.GoTo(pump.bucketSpot.transform))
            {
                await p.PickUp(pump.bucket);
                Missions.Go("give");
            }
            p.busy = false;
        }

        /// too much is gone: he says so on the spot, then back to the pump
        async Awaitable Spilt()
        {
            if (!Missions.IsOn(Id, "give") || player.busy) return;
            player.busy = true;
            await Game.I.dialogue.Play("m01_spilt");
            Missions.Go("fill");
            player.busy = false;
        }

        async Awaitable Refill(Player p)
        {
            if (await p.GoTo(pump.bucketSpot.transform))
            {
                await p.PutDown(pump.transform, pump.HomeAt, pump.HomeTurn);
                SetUp();
                await pump.Use(p);
            }
            p.busy = false;
        }

        async Awaitable Give(Player p)
        {
            // close enough to set the bucket down under his nose, then one step back so he can drink
            var near = new GameObject("near").transform;
            Vector3 here = bull.transform.TransformPoint(Bull.NoseDown);
            near.SetPositionAndRotation(here + bull.spot.transform.rotation * new Vector3(-0.24f, 0, -0.36f), bull.spot.transform.rotation);
            if (await p.GoTo(bull.spot.transform) && await p.GoTo(near))
            {
                Vector3 mid = Vector3.Lerp(p.transform.position, here, 0.45f);
                p.view.Frame(p.Yaw + 180f + 54.4f, 5.7f, 2.8f, new Vector3(mid.x, p.transform.position.y + 1.1f, mid.z));
                here.y = p.transform.position.y;
                await p.PutDown(bull.transform.parent, here, M.Yaw(-40f));
                await p.GoTo(bull.spot.transform);
                var d = Game.I.dialogue;
                await d.Play("m01_give");
                await bull.Drink(pump.bucket);
                await d.Play("m01_thanks");
                p.view.Release();
                Missions.Complete();
            }
            Destroy(near.gameObject);
            p.busy = false;
        }

        /// the empty bucket goes home when nobody looks
        void Update()
        {
            if (Missions.Running != null || player.carrying || player.busy || pump.HasBucket) return;
            Vector3 me = player.transform.position;
            if (Vector3.Distance(me, pump.bucket.transform.position) > 9f && Vector3.Distance(me, pump.transform.position) > 4f)
                pump.bucket.StandAt(pump.transform, pump.HomeAt, pump.HomeTurn);
        }
    }
}
