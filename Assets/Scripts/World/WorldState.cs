using System;
using UnityEngine;

namespace Game.World
{
    [Serializable]
    public class WorldState
    {
        public float goodPower = 0.5f;
        public float evilPower = 0.5f;
        public float tension = 0.2f;
        public string lastEvent = "A quiet day.";

        public void Clamp()
        {
            goodPower = Mathf.Clamp01(goodPower);
            evilPower = Mathf.Clamp01(evilPower);
            tension = Mathf.Clamp01(tension);
        }
    }
}
