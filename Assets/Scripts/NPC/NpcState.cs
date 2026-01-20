using System;
using System.Collections.Generic;
using Game.World;
using UnityEngine;

namespace Game.NPC
{
    [Serializable]
    public class NpcState
    {
        public NpcId id;
        public string name;
        public NpcRole role;
        public Faction faction;
        public NpcTraits traits;
        public RelationshipState relationshipToPlayer;
        public List<MemoryEntry> memoryList = new List<MemoryEntry>();
        public Vector3 position;
        public float maxHealth;
        public float currentHealth;

        public static NpcState Create(string npcName, NpcRole npcRole, Faction npcFaction, NpcTraits npcTraits, RelationshipState relationship, Vector3 npcPosition)
        {
            return new NpcState
            {
                id = NpcId.New(),
                name = npcName,
                role = npcRole,
                faction = npcFaction,
                traits = npcTraits,
                relationshipToPlayer = relationship,
                position = npcPosition
            };
        }

        public void EnsureId()
        {
            if (string.IsNullOrEmpty(id.value))
            {
                id = NpcId.New();
            }
        }

        public void AddMemory(string text, int timestampMinutes, float importance)
        {
            memoryList.Add(new MemoryEntry
            {
                text = text,
                timestampMinutes = timestampMinutes,
                importance = importance
            });
        }
    }
}
