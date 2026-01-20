using System;

namespace Game.NPC
{
    [Serializable]
    public struct NpcId
    {
        public string value;

        public static NpcId New()
        {
            return new NpcId { value = Guid.NewGuid().ToString("N") };
        }

        public override string ToString()
        {
            return value;
        }
    }
}
