using UnityEngine;

namespace Sapuwa
{
    /// <summary>The one place that knows who is in the scene. It holds references, not rules.</summary>
    [DefaultExecutionOrder(-1000)]
    public class Game : MonoBehaviour
    {
        public static Game I { get; private set; }

        public GameData data;
        public Player player;
        public FollowCamera view;
        public Hud hud;
        public Dialogue dialogue;
        public Bull bull;

        void Awake()
        {
            I = this;
            Async.Token = destroyCancellationToken;
            Save.Load();
            ControlsLayout.Load();
            Missions.Begin(data.missions);
            Feats.Begin(data.feats);
        }

        void OnApplicationPause(bool away) { if (away) Save.Write(); }
        void OnDestroy() { if (I == this) I = null; }
    }
}
