using System;

namespace Game.Time
{
    [Serializable]
    public struct GameTimeSnapshot
    {
        public int Day;
        public int Hour;
        public int Minute;

        public GameTimeSnapshot(int day, int hour, int minute)
        {
            Day = day;
            Hour = hour;
            Minute = minute;
        }

        public override string ToString()
        {
            return $"Day {Day} {Hour:00}:{Minute:00}";
        }
    }
}
