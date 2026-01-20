using System;
using UnityEngine;

namespace Game.NPC
{
    [Serializable]
    public struct NpcTraits
    {
        [Range(0f, 1f)] public float bravery;
        [Range(0f, 1f)] public float greed;
        [Range(0f, 1f)] public float empathy;
        [Range(0f, 1f)] public float aggression;

        public NpcTraits(float bravery, float greed, float empathy, float aggression)
        {
            this.bravery = bravery;
            this.greed = greed;
            this.empathy = empathy;
            this.aggression = aggression;
        }
    }
}
