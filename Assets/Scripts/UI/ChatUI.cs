using System.Collections.Generic;
using System.Threading;
using Game.LLM;
using Game.NPC;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Game.UI
{
    public class ChatUI : MonoBehaviour
    {
        [SerializeField] private Text historyText;
        [SerializeField] private Text npcNameText;
        [SerializeField] private InputField inputField;
        [SerializeField] private Button sendButton;

        private DialogueService dialogueService;
        private NpcBrain activeNpc;
        private readonly List<string> history = new List<string>();
        private bool isSending;

        private void Awake()
        {
            BindControls();
        }

        public void Initialize(DialogueService service)
        {
            dialogueService = service;
        }

        public void SetUiReferences(Text history, Text npcName, InputField input, Button send)
        {
            historyText = history;
            npcNameText = npcName;
            inputField = input;
            sendButton = send;
            BindControls();
            UpdateNpcName();
        }

        public void SetActiveNpc(NpcBrain npc)
        {
            activeNpc = npc;
            UpdateNpcName();
        }

        public void OpenDialogue(NpcBrain npc)
        {
            SetActiveNpc(npc);
            if (inputField != null)
            {
                inputField.ActivateInputField();
                inputField.Select();
            }
        }

        private void HandleEndEdit(string text)
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return;
            }

            if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame)
            {
                SendCurrentInput();
            }
#endif
        }

        private async void SendCurrentInput()
        {
            if (isSending || inputField == null)
            {
                return;
            }

            string text = inputField.text;
            if (string.IsNullOrWhiteSpace(text))
            {
                return;
            }

            inputField.text = string.Empty;
            inputField.ActivateInputField();

            AppendLine($"You: {text}");

            if (activeNpc == null)
            {
                AppendLine("No NPC nearby. Press E to talk to the closest one.");
                return;
            }

            if (dialogueService == null)
            {
                AppendLine("Dialogue service not ready.");
                return;
            }

            isSending = true;
            string reply = await dialogueService.SendToNpcAsync(activeNpc, text, CancellationToken.None);
            isSending = false;

            AppendLine($"{activeNpc.DisplayName}: {reply}");
        }

        private void AppendLine(string line)
        {
            history.Add(line);
            if (history.Count > 30)
            {
                history.RemoveAt(0);
            }

            if (historyText != null)
            {
                historyText.text = string.Join("\n", history);
            }
        }

        private void UpdateNpcName()
        {
            if (npcNameText == null)
            {
                return;
            }

            npcNameText.text = activeNpc != null ? $"Talking to: {activeNpc.DisplayName}" : "Talking to: (none)";
        }

        private void BindControls()
        {
            if (sendButton != null)
            {
                sendButton.onClick.RemoveListener(SendCurrentInput);
                sendButton.onClick.AddListener(SendCurrentInput);
            }

            if (inputField != null)
            {
                inputField.onEndEdit.RemoveListener(HandleEndEdit);
                inputField.onEndEdit.AddListener(HandleEndEdit);
            }
        }
    }
}
