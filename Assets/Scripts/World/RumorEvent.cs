using System;

namespace Game.World
{
    [Serializable]
    public class RumorEvent
    {
        public string text;
        public int day;
        public int hour;
        public int minute;
        public string source;

        public string Timestamp
        {
            get { return $"Day {day} {hour:00}:{minute:00}"; }
        }
    }
}
