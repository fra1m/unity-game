using System.Collections.Generic;
using System.IO;
using Game.NPC;
using Game.Player;
using Game.Time;
using Game.World;
using UnityEngine;

namespace Game.Save
{
    public class SaveService
    {
        private readonly GameTimeService timeService;
        private readonly WorldSimulator worldSimulator;
        private readonly RumorBoard rumorBoard;
        private readonly NpcManager npcManager;
        private PlayerController player;

        private readonly string savePath;
        private readonly int autoSaveEveryTicks;
        private int tickCounter;

        public SaveService(GameTimeService time, WorldSimulator world, RumorBoard rumors, NpcManager manager, int autoSaveTicks)
        {
            timeService = time;
            worldSimulator = world;
            rumorBoard = rumors;
            npcManager = manager;
            autoSaveEveryTicks = autoSaveTicks;
            savePath = Path.Combine(Application.persistentDataPath, "prototype_save.json");

            if (timeService != null && autoSaveEveryTicks > 0)
            {
                timeService.OnTick += HandleTick;
            }
        }

        public void SetPlayer(PlayerController playerController)
        {
            player = playerController;
        }

        public void Save()
        {
            SaveData data = new SaveData
            {
                player = new PlayerSave
                {
                    position = player != null ? player.transform.position : Vector3.zero,
                    maxHealth = player != null && player.Health != null ? player.Health.MaxHealth : 0f,
                    currentHealth = player != null && player.Health != null ? player.Health.CurrentHealth : 0f
                },
                time = timeService != null ? timeService.Now : new GameTimeSnapshot(1, 0, 0),
                world = worldSimulator != null ? worldSimulator.State : new WorldState(),
                npcs = npcManager != null ? npcManager.GetStates() : new List<NpcState>(),
                rumors = rumorBoard != null ? new List<RumorEvent>(rumorBoard.Rumors) : new List<RumorEvent>()
            };

            string json = JsonUtility.ToJson(data, true);
            File.WriteAllText(savePath, json);
            Debug.Log("Saved prototype data to: " + savePath);
        }

        public bool TryLoad()
        {
            if (!File.Exists(savePath))
            {
                return false;
            }

            string json = File.ReadAllText(savePath);
            SaveData data = JsonUtility.FromJson<SaveData>(json);
            if (data == null)
            {
                return false;
            }

            if (timeService != null)
            {
                timeService.SetTime(data.time);
            }

            if (worldSimulator != null)
            {
                worldSimulator.SetState(data.world);
            }

            if (rumorBoard != null)
            {
                rumorBoard.SetRumors(data.rumors);
            }

            if (npcManager != null)
            {
                npcManager.ApplyStates(data.npcs);
            }

            if (player != null)
            {
                if (data.player != null)
                {
                    player.SetPosition(data.player.position);
                    if (data.player.maxHealth > 0f)
                    {
                        float current = data.player.currentHealth > 0f ? data.player.currentHealth : data.player.maxHealth;
                        player.SetHealth(data.player.maxHealth, current);
                    }
                }
                else
                {
                    player.SetPosition(Vector3.zero);
                }
            }

            Debug.Log("Loaded prototype data from: " + savePath);
            return true;
        }

        private void HandleTick(GameTimeSnapshot snapshot)
        {
            if (autoSaveEveryTicks <= 0)
            {
                return;
            }

            tickCounter++;
            if (tickCounter >= autoSaveEveryTicks)
            {
                tickCounter = 0;
                Save();
            }
        }
    }
}
