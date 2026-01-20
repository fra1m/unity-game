using Game.LLM;
using Game.NPC;
using Game.Player;
using Game.Save;
using Game.Time;
using Game.UI;
using Game.World;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
#endif

namespace Game.Core
{
    public class GameBootstrapper : MonoBehaviour
    {
        [Header("Config")]
        [SerializeField] private GameTimeConfig timeConfig;
        [SerializeField] private LLMConfig llmConfig;
        [SerializeField] private int simulationSeed = 1337;
        [SerializeField] private int rumorCapacity = 8;
        [SerializeField] private int autoSaveEveryTicks = 6;
        [SerializeField] private bool autoLoadOnStart = true;

        [Header("Spawn")]
        [SerializeField] private Vector3 playerSpawn = new Vector3(0f, 0f, 0f);

        private Transform worldRoot;
        private Transform actorsRoot;
        private Transform uiRoot;
        private Transform debugRoot;

        private GameTimeService timeService;
        private WorldSimulator worldSimulator;
        private RumorBoard rumorBoard;
        private DialogueService dialogueService;
        private SaveService saveService;
        private NpcManager npcManager;
        private PlayerController player;
        private ChatUI chatUI;
        private RumorsUI rumorsUI;
        private DebugHUD debugHUD;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoBootstrap()
        {
            // Prototype convenience: auto-wire the bootstrapper so Main runs out of the box.
            GameObject boot = GameObject.Find("_Boot");
            if (boot == null)
            {
                boot = new GameObject("_Boot");
            }

            if (boot.GetComponent<GameBootstrapper>() == null)
            {
                boot.AddComponent<GameBootstrapper>();
            }
        }

        private void Awake()
        {
            if (gameObject.name != "_Boot")
            {
                gameObject.name = "_Boot";
            }

            EnsureRoots();
            SetupServices();
            BuildWorld();
            BuildActors();
            BuildCamera();
            BuildUI();
            BuildDebug();

            if (player != null && chatUI != null)
            {
                player.Initialize(npcManager, chatUI);
            }

            saveService.SetPlayer(player);

            if (autoLoadOnStart)
            {
                saveService.TryLoad();
            }
        }

        private void Update()
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return;
            }

            if (keyboard.f5Key.wasPressedThisFrame)
            {
                saveService.Save();
            }

            if (keyboard.f9Key.wasPressedThisFrame)
            {
                saveService.TryLoad();
            }
#endif
        }

        private void EnsureRoots()
        {
            worldRoot = GetOrCreateRoot("_World");
            actorsRoot = GetOrCreateRoot("_Actors");
            uiRoot = GetOrCreateRoot("_UI");
            debugRoot = GetOrCreateRoot("_Debug");
        }

        private Transform GetOrCreateRoot(string name)
        {
            GameObject existing = GameObject.Find(name);
            if (existing != null)
            {
                return existing.transform;
            }

            GameObject root = new GameObject(name);
            return root.transform;
        }

        private void SetupServices()
        {
            if (timeConfig == null)
            {
                timeConfig = Resources.Load<GameTimeConfig>("GameTimeConfig");
            }

            if (timeConfig == null)
            {
                timeConfig = ScriptableObject.CreateInstance<GameTimeConfig>();
            }

            timeService = worldRoot.GetComponent<GameTimeService>();
            if (timeService == null)
            {
                timeService = worldRoot.gameObject.AddComponent<GameTimeService>();
            }
            timeService.Initialize(timeConfig);

            rumorBoard = worldRoot.GetComponent<RumorBoard>();
            if (rumorBoard == null)
            {
                rumorBoard = worldRoot.gameObject.AddComponent<RumorBoard>();
            }
            rumorBoard.Initialize(rumorCapacity);

            worldSimulator = worldRoot.GetComponent<WorldSimulator>();
            if (worldSimulator == null)
            {
                worldSimulator = worldRoot.gameObject.AddComponent<WorldSimulator>();
            }
            worldSimulator.Initialize(timeService, rumorBoard, simulationSeed);

            ILLMClient llmClient = CreateLlmClient();
            dialogueService = new DialogueService(llmClient, timeService, worldSimulator, rumorBoard, simulationSeed);

            npcManager = actorsRoot.GetComponent<NpcManager>();
            if (npcManager == null)
            {
                npcManager = actorsRoot.gameObject.AddComponent<NpcManager>();
            }
            saveService = new SaveService(timeService, worldSimulator, rumorBoard, npcManager, autoSaveEveryTicks);
        }

        private ILLMClient CreateLlmClient()
        {
            if (llmConfig == null)
            {
                llmConfig = Resources.Load<LLMConfig>("LLMConfig");
            }

            if (llmConfig != null && llmConfig.preferHttpClient)
            {
                return new HttpLLMClient(llmConfig);
            }

            return new MockLLMClient(simulationSeed);
        }

        private void BuildWorld()
        {
            Transform groundTransform = worldRoot.Find("Ground");
            if (groundTransform == null)
            {
                GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
                ground.name = "Ground";
                ground.transform.SetParent(worldRoot);
                ground.transform.position = Vector3.zero;
                ground.transform.localScale = new Vector3(5f, 1f, 5f);
            }

            Transform corner = worldRoot.Find("CityCorner");
            if (corner == null)
            {
                GameObject cornerObject = new GameObject("CityCorner");
                cornerObject.transform.SetParent(worldRoot);
                corner = cornerObject.transform;

                CreateBuilding(corner, new Vector3(3f, 0.5f, 2f), new Vector3(2f, 1f, 2f));
                CreateBuilding(corner, new Vector3(-3f, 0.5f, 1f), new Vector3(1.5f, 1f, 1.5f));
                CreateBuilding(corner, new Vector3(1f, 0.5f, -3f), new Vector3(1.2f, 1f, 2.2f));
            }
        }

        private void CreateBuilding(Transform parent, Vector3 position, Vector3 scale)
        {
            GameObject building = GameObject.CreatePrimitive(PrimitiveType.Cube);
            building.name = "Building";
            building.transform.SetParent(parent);
            building.transform.position = position;
            building.transform.localScale = scale;
        }

        private void BuildActors()
        {
            bool createdPlayer = false;
            player = Object.FindAnyObjectByType<PlayerController>();
            if (player == null)
            {
                player = CreatePlayer(playerSpawn);
                createdPlayer = true;
            }

            player.transform.SetParent(actorsRoot);
            player.SetSpawnPoint(createdPlayer ? playerSpawn : player.transform.position);

            NpcBrain[] existingNpcs = Object.FindObjectsByType<NpcBrain>(FindObjectsSortMode.None);
            foreach (NpcBrain npc in existingNpcs)
            {
                npc.SetManager(npcManager);
                npc.SetPlayer(player.transform);
                npc.SetTimeService(timeService);
            }

            if (!HasNpc(existingNpcs, "Guard"))
            {
                CreateNpc("Guard", NpcRole.Guard, Faction.Good, new Vector3(2f, 0f, 2f), new NpcTraits(0.8f, 0.2f, 0.4f, 0.6f));
            }

            if (!HasNpc(existingNpcs, "Merchant"))
            {
                CreateNpc("Merchant", NpcRole.Merchant, Faction.Neutral, new Vector3(-2f, 0f, 1f), new NpcTraits(0.4f, 0.8f, 0.5f, 0.2f));
            }

            if (!HasNpc(existingNpcs, "Cultist"))
            {
                CreateNpc("Cultist", NpcRole.Cultist, Faction.Evil, new Vector3(1f, 0f, -2f), new NpcTraits(0.6f, 0.3f, 0.2f, 0.8f));
            }
        }

        private bool HasNpc(NpcBrain[] existing, string name)
        {
            foreach (NpcBrain npc in existing)
            {
                if (npc != null && npc.gameObject.name == name)
                {
                    return true;
                }
            }

            return false;
        }

        private PlayerController CreatePlayer(Vector3 position)
        {
            GameObject playerObject = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            playerObject.name = "Player";
            playerObject.tag = "Player";
            playerObject.transform.position = position;

            playerObject.AddComponent<Rigidbody>();
            PlayerController controller = playerObject.AddComponent<PlayerController>();
            return controller;
        }

        private void CreateNpc(string name, NpcRole role, Faction faction, Vector3 position, NpcTraits traits)
        {
            GameObject npcObject = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            npcObject.name = name;
            npcObject.transform.position = position;
            npcObject.transform.SetParent(actorsRoot);

            NpcBrain brain = npcObject.AddComponent<NpcBrain>();
            brain.InitializeDefinition(name, role, faction, traits, RelationshipState.Neutral(), simulationSeed);
            brain.SetManager(npcManager);
            brain.SetPlayer(player.transform);
            brain.SetTimeService(timeService);
        }

        private void BuildCamera()
        {
            Camera camera = Camera.main;
            if (camera == null)
            {
                GameObject cameraObject = new GameObject("Main Camera");
                cameraObject.tag = "MainCamera";
                camera = cameraObject.AddComponent<Camera>();
            }

            TopDownTiltFollow follow = camera.GetComponent<TopDownTiltFollow>();
            if (follow == null)
            {
                follow = camera.gameObject.AddComponent<TopDownTiltFollow>();
            }

            follow.SetTarget(player.transform);
            camera.transform.position = player.transform.position + new Vector3(0f, 10f, -6f);
        }

        private void BuildUI()
        {
            EnsureEventSystem();

            chatUI = Object.FindAnyObjectByType<ChatUI>();
            rumorsUI = Object.FindAnyObjectByType<RumorsUI>();
            if (chatUI != null && rumorsUI != null)
            {
                chatUI.Initialize(dialogueService);
                rumorsUI.Initialize(rumorBoard);
                return;
            }

            Canvas canvas = EnsureCanvas();

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            RectTransform chatPanel = CreatePanel(canvas.transform, "ChatPanel", new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(480f, 240f));
            chatPanel.anchoredPosition = new Vector2(20f, 20f);

            Text npcNameText = CreateText(chatPanel, "NpcName", "Talking to: (none)", font, 14, TextAnchor.UpperLeft);
            SetRect(npcNameText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(8f, -8f), new Vector2(-8f, -28f));

            Text historyText = CreateText(chatPanel, "History", string.Empty, font, 13, TextAnchor.UpperLeft);
            historyText.horizontalOverflow = HorizontalWrapMode.Wrap;
            historyText.verticalOverflow = VerticalWrapMode.Overflow;
            SetRect(historyText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(8f, -32f), new Vector2(-8f, -120f));

            InputField inputField = CreateInputField(chatPanel, font);
            SetRect(inputField.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(8f, 8f), new Vector2(-90f, 36f));

            Button sendButton = CreateButton(chatPanel, "Send", font);
            SetRect(sendButton.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-80f, 8f), new Vector2(-8f, 36f));

            chatUI = chatPanel.gameObject.AddComponent<ChatUI>();
            chatUI.SetUiReferences(historyText, npcNameText, inputField, sendButton);
            chatUI.Initialize(dialogueService);

            RectTransform rumorsPanel = CreatePanel(canvas.transform, "RumorsPanel", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(320f, 200f));
            rumorsPanel.anchoredPosition = new Vector2(-20f, -20f);

            Text rumorsText = CreateText(rumorsPanel, "Rumors", "Rumors:\n", font, 13, TextAnchor.UpperLeft);
            rumorsText.horizontalOverflow = HorizontalWrapMode.Wrap;
            rumorsText.verticalOverflow = VerticalWrapMode.Overflow;
            SetRect(rumorsText.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(8f, 8f), new Vector2(-8f, -8f));

            rumorsUI = rumorsPanel.gameObject.AddComponent<RumorsUI>();
            rumorsUI.SetUiReferences(rumorsText);
            rumorsUI.Initialize(rumorBoard);
        }

        private void BuildDebug()
        {
            debugHUD = debugRoot.gameObject.AddComponent<DebugHUD>();
            debugHUD.Initialize(timeService, worldSimulator, rumorBoard, player);
        }

        private void EnsureEventSystem()
        {
            EventSystem[] existingEventSystems = Object.FindObjectsByType<EventSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            EventSystem eventSystem = existingEventSystems.Length > 0 ? existingEventSystems[0] : null;

            if (eventSystem == null)
            {
                GameObject eventSystemObject = new GameObject("EventSystem");
                eventSystemObject.transform.SetParent(uiRoot);
                eventSystem = eventSystemObject.AddComponent<EventSystem>();
            }

            StandaloneInputModule[] legacyModules = eventSystem.GetComponents<StandaloneInputModule>();
            for (int i = 0; i < legacyModules.Length; i++)
            {
                Destroy(legacyModules[i]);
            }

#if ENABLE_INPUT_SYSTEM
            if (eventSystem.GetComponent<InputSystemUIInputModule>() == null)
            {
                eventSystem.gameObject.AddComponent<InputSystemUIInputModule>();
            }
#else
            Debug.LogError("Input System package is required for UI input. Install it and enable it in Project Settings > Player > Active Input Handling.");
#endif
        }

        private Canvas EnsureCanvas()
        {
            Canvas canvas = uiRoot.GetComponentInChildren<Canvas>();
            if (canvas != null)
            {
                return canvas;
            }

            GameObject canvasObject = new GameObject("Canvas");
            canvasObject.transform.SetParent(uiRoot);
            canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);

            canvasObject.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        private RectTransform CreatePanel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 size)
        {
            GameObject panelObject = new GameObject(name, typeof(RectTransform), typeof(Image));
            panelObject.transform.SetParent(parent, false);
            Image image = panelObject.GetComponent<Image>();
            image.color = new Color(0f, 0f, 0f, 0.6f);

            RectTransform rect = panelObject.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.sizeDelta = size;
            return rect;
        }

        private Text CreateText(Transform parent, string name, string text, Font font, int size, TextAnchor anchor)
        {
            GameObject textObject = new GameObject(name, typeof(RectTransform), typeof(Text));
            textObject.transform.SetParent(parent, false);
            Text uiText = textObject.GetComponent<Text>();
            uiText.font = font;
            uiText.text = text;
            uiText.fontSize = size;
            uiText.alignment = anchor;
            uiText.color = Color.white;
            return uiText;
        }

        private InputField CreateInputField(Transform parent, Font font)
        {
            GameObject inputObject = new GameObject("InputField", typeof(RectTransform), typeof(Image), typeof(InputField));
            inputObject.transform.SetParent(parent, false);
            Image image = inputObject.GetComponent<Image>();
            image.color = new Color(0.1f, 0.1f, 0.1f, 0.9f);

            InputField inputField = inputObject.GetComponent<InputField>();

            Text text = CreateText(inputObject.transform, "Text", string.Empty, font, 13, TextAnchor.MiddleLeft);
            text.supportRichText = false;
            text.color = Color.white;
            SetRect(text.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(8f, 6f), new Vector2(-8f, -6f));

            Text placeholder = CreateText(inputObject.transform, "Placeholder", "Say something...", font, 13, TextAnchor.MiddleLeft);
            placeholder.color = new Color(1f, 1f, 1f, 0.4f);
            SetRect(placeholder.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(8f, 6f), new Vector2(-8f, -6f));

            inputField.textComponent = text;
            inputField.placeholder = placeholder;
            return inputField;
        }

        private Button CreateButton(Transform parent, string label, Font font)
        {
            GameObject buttonObject = new GameObject("SendButton", typeof(RectTransform), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(parent, false);
            Image image = buttonObject.GetComponent<Image>();
            image.color = new Color(0.2f, 0.2f, 0.2f, 0.9f);

            Button button = buttonObject.GetComponent<Button>();

            Text text = CreateText(buttonObject.transform, "Text", label, font, 13, TextAnchor.MiddleCenter);
            SetRect(text.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0f, 0f), new Vector2(0f, 0f));

            return button;
        }

        private void SetRect(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
        }

    }
}
