using System.Collections.Generic;
using Game.World;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public class RumorsUI : MonoBehaviour
    {
        [SerializeField] private Text rumorsText;
        [SerializeField] private int maxLines = 6;

        private RumorBoard rumorBoard;

        public void SetUiReferences(Text text)
        {
            rumorsText = text;
        }

        public void Initialize(RumorBoard board)
        {
            rumorBoard = board;
            if (rumorBoard != null)
            {
                rumorBoard.OnRumorAdded += HandleRumor;
                Refresh();
            }
        }

        private void OnDestroy()
        {
            if (rumorBoard != null)
            {
                rumorBoard.OnRumorAdded -= HandleRumor;
            }
        }

        private void HandleRumor(RumorEvent rumor)
        {
            Refresh();
        }

        private void Refresh()
        {
            if (rumorBoard == null || rumorsText == null)
            {
                return;
            }

            List<string> lines = new List<string>();
            int start = Mathf.Max(0, rumorBoard.Rumors.Count - maxLines);
            for (int i = start; i < rumorBoard.Rumors.Count; i++)
            {
                lines.Add(rumorBoard.Rumors[i].text);
            }

            rumorsText.text = string.Join("\n", lines);
        }
    }
}
