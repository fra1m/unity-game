using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Game.NPC;
using Game.Time;
using Game.World;
using UnityEngine;

namespace Game.LLM
{
    public class DialogueService
    {
        private readonly ILLMClient client;
        private readonly GameTimeService timeService;
        private readonly WorldSimulator worldSimulator;
        private readonly RumorBoard rumorBoard;
        private readonly Dictionary<string, string> lastResponses = new Dictionary<string, string>();
        private readonly System.Random rng;

        private float lastRequestTime;
        private float minIntervalSeconds = 1.2f;

        public DialogueService(ILLMClient llmClient, GameTimeService time, WorldSimulator world, RumorBoard rumors, int seed)
        {
            client = llmClient;
            timeService = time;
            worldSimulator = world;
            rumorBoard = rumors;
            rng = new System.Random(seed);
        }

        public async Task<string> SendToNpcAsync(NpcBrain npc, string userText, CancellationToken ct)
        {
            if (npc == null)
            {
                return "No one is here to answer.";
            }

            if (client == null)
            {
                return "Dialogue client not configured.";
            }

            if (UnityEngine.Time.unscaledTime - lastRequestTime < minIntervalSeconds)
            {
                return "Give me a moment.";
            }

            lastRequestTime = UnityEngine.Time.unscaledTime;

            NpcState state = npc.GetState();
            GameTimeSnapshot now = timeService != null ? timeService.Now : new GameTimeSnapshot(1, 0, 0);
            WorldState worldState = worldSimulator != null ? worldSimulator.State : new WorldState();

            NpcDialogueContextBuilder.BuildContext(state, worldState, rumorBoard, now, rng, out string npcContext, out string worldContext);

            var request = new LLMRequest
            {
                systemPrompt = $"You are {state.name}, a {state.role} aligned with {state.faction}. Speak briefly and stay in character.",
                userPrompt = userText,
                npcContext = npcContext,
                worldContext = worldContext
            };

            string response = await client.SendAsync(request, ct);
            lastResponses[state.id.value] = response;
            npc.Remember("Chatted about: " + userText, 0.3f);
            return response;
        }

        public string GetLastResponse(string npcId)
        {
            if (string.IsNullOrEmpty(npcId))
            {
                return string.Empty;
            }

            return lastResponses.TryGetValue(npcId, out string response) ? response : string.Empty;
        }
    }
}
