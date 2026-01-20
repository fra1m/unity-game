using System;
using System.Collections.Generic;
using Game.NPC;
using Game.Time;
using Game.World;
using UnityEngine;

namespace Game.Save
{
    [Serializable]
    public class SaveData
    {
        public PlayerSave player;
        public GameTimeSnapshot time;
        public WorldState world;
        public List<NpcState> npcs;
        public List<RumorEvent> rumors;
    }

    [Serializable]
    public class PlayerSave
    {
        public Vector3 position;
        public float maxHealth;
        public float currentHealth;
    }
}
