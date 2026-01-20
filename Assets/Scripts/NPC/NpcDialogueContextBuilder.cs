using System.Text;
using Game.Time;
using Game.World;

namespace Game.NPC
{
    public static class NpcDialogueContextBuilder
    {
        public static void BuildContext(NpcState npcState, WorldState worldState, RumorBoard rumorBoard, GameTimeSnapshot now, System.Random rng, out string npcContext, out string worldContext)
        {
            StringBuilder npcBuilder = new StringBuilder();
            npcBuilder.AppendLine($"Name: {npcState.name}");
            npcBuilder.AppendLine($"Role: {npcState.role}");
            npcBuilder.AppendLine($"Faction: {npcState.faction}");
            npcBuilder.AppendLine("Traits:");
            npcBuilder.AppendLine($"- Bravery {npcState.traits.bravery:0.00}");
            npcBuilder.AppendLine($"- Greed {npcState.traits.greed:0.00}");
            npcBuilder.AppendLine($"- Empathy {npcState.traits.empathy:0.00}");
            npcBuilder.AppendLine($"- Aggression {npcState.traits.aggression:0.00}");
            npcBuilder.AppendLine("Relationship to player:");
            npcBuilder.AppendLine($"- Trust {npcState.relationshipToPlayer.trust:0.00}");
            npcBuilder.AppendLine($"- Fear {npcState.relationshipToPlayer.fear:0.00}");
            npcBuilder.AppendLine($"- Respect {npcState.relationshipToPlayer.respect:0.00}");
            npcBuilder.AppendLine($"- Affection {npcState.relationshipToPlayer.affection:0.00}");

            if (npcState.memoryList != null && npcState.memoryList.Count > 0)
            {
                int nowMinutes = ((now.Day - 1) * 1440) + (now.Hour * 60) + now.Minute;
                npcBuilder.AppendLine("Memories:");
                int start = System.Math.Max(0, npcState.memoryList.Count - 3);
                for (int i = start; i < npcState.memoryList.Count; i++)
                {
                    var memory = npcState.memoryList[i];
                    npcBuilder.AppendLine("- " + memory.GetRecallText(nowMinutes, rng));
                }
            }

            npcContext = npcBuilder.ToString();

            StringBuilder worldBuilder = new StringBuilder();
            worldBuilder.AppendLine($"Time: {now}");
            worldBuilder.AppendLine($"Good power: {worldState.goodPower:0.00}");
            worldBuilder.AppendLine($"Evil power: {worldState.evilPower:0.00}");
            worldBuilder.AppendLine($"Tension: {worldState.tension:0.00}");
            worldBuilder.AppendLine($"Last event: {worldState.lastEvent}");

            if (rumorBoard != null && rumorBoard.Rumors.Count > 0)
            {
                worldBuilder.AppendLine("Recent rumors:");
                int start = System.Math.Max(0, rumorBoard.Rumors.Count - 3);
                for (int i = start; i < rumorBoard.Rumors.Count; i++)
                {
                    var rumor = rumorBoard.Rumors[i];
                    worldBuilder.AppendLine($"- {rumor.text}");
                }
            }

            worldContext = worldBuilder.ToString();
        }
    }
}
