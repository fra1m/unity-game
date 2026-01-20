using System.Collections.Generic;
using UnityEngine;

namespace Game.NPC
{
    public class NpcManager : MonoBehaviour
    {
        private readonly List<NpcBrain> npcs = new List<NpcBrain>();

        public IReadOnlyList<NpcBrain> Npcs => npcs;

        public void Register(NpcBrain npc)
        {
            if (npc == null || npcs.Contains(npc))
            {
                return;
            }

            npcs.Add(npc);
        }

        public void Unregister(NpcBrain npc)
        {
            if (npc == null)
            {
                return;
            }

            npcs.Remove(npc);
        }

        public NpcBrain GetNearest(Vector3 position, float maxDistance)
        {
            NpcBrain nearest = null;
            float bestDistance = maxDistance;

            foreach (NpcBrain npc in npcs)
            {
                float distance = Vector3.Distance(position, npc.transform.position);
                if (distance <= bestDistance)
                {
                    bestDistance = distance;
                    nearest = npc;
                }
            }

            return nearest;
        }

        public List<NpcState> GetStates()
        {
            List<NpcState> states = new List<NpcState>();
            foreach (NpcBrain npc in npcs)
            {
                if (npc != null)
                {
                    states.Add(npc.GetState());
                }
            }

            return states;
        }

        public void ApplyStates(List<NpcState> states)
        {
            if (states == null)
            {
                return;
            }

            Dictionary<string, NpcBrain> byId = new Dictionary<string, NpcBrain>();
            foreach (NpcBrain npc in npcs)
            {
                NpcState state = npc != null ? npc.GetState() : null;
                if (state != null && !string.IsNullOrEmpty(state.id.value))
                {
                    byId[state.id.value] = npc;
                }
            }

            foreach (NpcState state in states)
            {
                if (state == null || string.IsNullOrEmpty(state.id.value))
                {
                    NpcBrain fallback = npcs.Find(npc => npc != null && npc.gameObject.name == state?.name);
                    if (fallback != null && state != null)
                    {
                        fallback.ApplyState(state);
                    }
                    continue;
                }

                if (byId.TryGetValue(state.id.value, out NpcBrain npc))
                {
                    npc.ApplyState(state);
                }
            }
        }
    }
}
