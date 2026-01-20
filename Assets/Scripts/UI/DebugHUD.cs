using Game.Player;
using Game.Time;
using Game.World;
using UnityEngine;

namespace Game.UI
{
    public class DebugHUD : MonoBehaviour
    {
        private GameTimeService timeService;
        private WorldSimulator worldSimulator;
        private RumorBoard rumorBoard;
        private PlayerController player;

        private float fpsTimer;
        private int frameCount;
        private float fps;

        public void Initialize(GameTimeService time, WorldSimulator world, RumorBoard rumors, PlayerController playerController)
        {
            timeService = time;
            worldSimulator = world;
            rumorBoard = rumors;
            player = playerController;
        }

        private void Update()
        {
            frameCount++;
            fpsTimer += UnityEngine.Time.unscaledDeltaTime;
            if (fpsTimer >= 0.5f)
            {
                fps = frameCount / fpsTimer;
                frameCount = 0;
                fpsTimer = 0f;
            }
        }

        private void OnGUI()
        {
            GUILayout.BeginArea(new Rect(10, 10, 420, 180), GUI.skin.box);
            GUILayout.Label($"FPS: {fps:0.}");

            if (timeService != null)
            {
                GUILayout.Label($"Time: {timeService.Now}");
            }

            if (worldSimulator != null && worldSimulator.State != null)
            {
                GUILayout.Label($"Faction balance - Good: {worldSimulator.State.goodPower:0.00} Evil: {worldSimulator.State.evilPower:0.00}");
                GUILayout.Label($"Tension: {worldSimulator.State.tension:0.00}");
                GUILayout.Label($"Last rumor: {worldSimulator.State.lastEvent}");
            }

            if (player != null)
            {
                GUILayout.Label($"Dash cooldown: {player.DashCooldownRemaining:0.00}s");
                if (player.Health != null)
                {
                    GUILayout.Label($"Player HP: {player.Health.CurrentHealth:0}/{player.Health.MaxHealth:0}");
                }
            }

            GUILayout.EndArea();
        }
    }
}
