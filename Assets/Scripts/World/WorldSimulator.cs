using System;
using Game.Time;
using UnityEngine;

namespace Game.World
{
    public class WorldSimulator : MonoBehaviour
    {
        [SerializeField] private WorldState state = new WorldState();

        private GameTimeService timeService;
        private RumorBoard rumorBoard;
        private System.Random rng;

        public WorldState State => state;

        public void Initialize(GameTimeService gameTimeService, RumorBoard board, int seed)
        {
            if (timeService != null)
            {
                timeService.OnTick -= HandleTick;
            }

            timeService = gameTimeService;
            rumorBoard = board;
            rng = new System.Random(seed);
            timeService.OnTick += HandleTick;
        }

        public void SetState(WorldState newState)
        {
            state = newState ?? new WorldState();
            state.Clamp();
        }

        private void HandleTick(GameTimeSnapshot now)
        {
            float swing = (float)(rng.NextDouble() * 0.2 - 0.1);
            float evilSwing = (float)(rng.NextDouble() * 0.15 - 0.07);

            state.goodPower = Mathf.Clamp01(state.goodPower + swing);
            state.evilPower = Mathf.Clamp01(state.evilPower - swing * 0.6f + evilSwing);
            state.tension = Mathf.Clamp01(state.tension + 0.01f + (float)rng.NextDouble() * 0.02f);

            string eventText = GenerateEvent();
            state.lastEvent = eventText;

            var rumor = new RumorEvent
            {
                text = eventText,
                day = now.Day,
                hour = now.Hour,
                minute = now.Minute,
                source = "World"
            };

            if (rumorBoard != null)
            {
                rumorBoard.AddRumor(rumor);
            }
        }

        private string GenerateEvent()
        {
            float balance = state.goodPower - state.evilPower;
            if (balance > 0.2f)
            {
                return "Villagers celebrate a small victory for the light.";
            }

            if (balance < -0.2f)
            {
                return "Whispers say the dark cult grows bolder tonight.";
            }

            if (state.tension > 0.7f)
            {
                return "Tension spikes as patrols clash near the old gate.";
            }

            return "Travelers trade rumors of uneasy peace.";
        }
    }
}
