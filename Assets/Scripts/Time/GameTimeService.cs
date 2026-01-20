using System;
using UnityEngine;

namespace Game.Time
{
    public class GameTimeService : MonoBehaviour
    {
        public event Action<GameTimeSnapshot> OnTick;

        [SerializeField] private GameTimeConfig config;

        private float totalMinutes;
        private int lastTickIndex;
        private bool initialized;

        public GameTimeSnapshot Now { get; private set; }
        public int TotalMinutes => Mathf.Max(0, Mathf.FloorToInt(totalMinutes));

        public void Initialize(GameTimeConfig gameTimeConfig)
        {
            config = gameTimeConfig;
            totalMinutes = ((config.startDay - 1) * 1440) + (config.startHour * 60) + config.startMinute;
            lastTickIndex = Mathf.FloorToInt(totalMinutes / Mathf.Max(1, config.tickMinutes));
            UpdateSnapshot();
            initialized = true;
        }

        public void SetTime(GameTimeSnapshot snapshot)
        {
            totalMinutes = ((snapshot.Day - 1) * 1440) + (snapshot.Hour * 60) + snapshot.Minute;
            lastTickIndex = Mathf.FloorToInt(totalMinutes / Mathf.Max(1, config.tickMinutes));
            UpdateSnapshot();
        }

        private void Update()
        {
            if (!initialized)
            {
                return;
            }

            totalMinutes += UnityEngine.Time.deltaTime * config.timeScale;
            UpdateSnapshot();

            int tickMinutes = Mathf.Max(1, config.tickMinutes);
            int tickIndex = Mathf.FloorToInt(totalMinutes / tickMinutes);
            if (tickIndex > lastTickIndex)
            {
                for (int i = lastTickIndex + 1; i <= tickIndex; i++)
                {
                    OnTick?.Invoke(Now);
                }

                lastTickIndex = tickIndex;
            }
        }

        private void UpdateSnapshot()
        {
            int minutes = Mathf.Max(0, Mathf.FloorToInt(totalMinutes));
            int day = (minutes / 1440) + 1;
            int dayMinutes = minutes % 1440;
            int hour = dayMinutes / 60;
            int minute = dayMinutes % 60;
            Now = new GameTimeSnapshot(day, hour, minute);
        }
    }
}
