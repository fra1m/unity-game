using System;
using UnityEngine;

namespace Game.NPC
{
    [Serializable]
    public struct RelationshipState
    {
        [Range(-1f, 1f)] public float trust;
        [Range(-1f, 1f)] public float fear;
        [Range(-1f, 1f)] public float respect;
        [Range(-1f, 1f)] public float affection;

        public RelationshipState(float trust, float fear, float respect, float affection)
        {
            this.trust = trust;
            this.fear = fear;
            this.respect = respect;
            this.affection = affection;
        }

        public static RelationshipState Neutral()
        {
            return new RelationshipState(0f, 0f, 0f, 0f);
        }
    }
}
