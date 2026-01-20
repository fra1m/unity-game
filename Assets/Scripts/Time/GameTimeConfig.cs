using UnityEngine;

namespace Game.Time
{
    [CreateAssetMenu(menuName = "Game/Time/GameTimeConfig")]
    public class GameTimeConfig : ScriptableObject
    {
        public float timeScale = 10f;
        public int tickMinutes = 10;
        public int startDay = 1;
        public int startHour = 8;
        public int startMinute = 0;
    }
}
