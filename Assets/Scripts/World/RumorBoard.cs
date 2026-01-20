using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.World
{
    public class RumorBoard : MonoBehaviour
    {
        public event Action<RumorEvent> OnRumorAdded;

        [SerializeField] private int capacity = 8;

        private readonly List<RumorEvent> rumors = new List<RumorEvent>();

        public IReadOnlyList<RumorEvent> Rumors => rumors;

        public void Initialize(int maxRumors)
        {
            capacity = Mathf.Max(1, maxRumors);
        }

        public void AddRumor(RumorEvent rumor)
        {
            if (rumor == null)
            {
                return;
            }

            rumors.Add(rumor);
            if (rumors.Count > capacity)
            {
                rumors.RemoveAt(0);
            }

            OnRumorAdded?.Invoke(rumor);
        }

        public void SetRumors(List<RumorEvent> list)
        {
            rumors.Clear();
            if (list != null)
            {
                rumors.AddRange(list);
                if (rumors.Count > capacity)
                {
                    rumors.RemoveRange(0, rumors.Count - capacity);
                }
            }

            OnRumorAdded?.Invoke(rumors.Count > 0 ? rumors[rumors.Count - 1] : null);
        }
    }
}
