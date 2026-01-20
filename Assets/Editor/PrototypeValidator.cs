using Game.Core;
using Game.NPC;
using Game.Player;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

namespace Game.Editor
{
    public static class PrototypeValidator
    {
        [MenuItem("Tools/Validate Prototype")]
        public static void Validate()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (!scene.IsValid())
            {
                Debug.LogError("No active scene to validate.");
                return;
            }

            if (!scene.path.EndsWith("Assets/Scenes/Main.unity"))
            {
                Debug.LogWarning("Active scene is not Assets/Scenes/Main.unity.");
            }

            string[] roots = { "_Boot", "_World", "_Actors", "_UI", "_Debug" };
            foreach (string root in roots)
            {
                if (GameObject.Find(root) == null)
                {
                    Debug.LogError("Missing root object: " + root);
                }
            }

            GameObject boot = GameObject.Find("_Boot");
            if (boot != null && boot.GetComponent<GameBootstrapper>() == null)
            {
                Debug.LogWarning("_Boot has no GameBootstrapper. Runtime auto-boot will add it.");
            }

            if (Camera.main == null)
            {
                Debug.LogWarning("No MainCamera found. Bootstrapper will create one at runtime.");
            }

            if (Object.FindAnyObjectByType<PlayerController>() == null)
            {
                Debug.LogWarning("No PlayerController in scene. Bootstrapper will spawn the player at runtime.");
            }

            if (Object.FindObjectsByType<NpcBrain>(FindObjectsSortMode.None).Length < 3)
            {
                Debug.LogWarning("Less than 3 NPCs found in scene. Bootstrapper will spawn NPCs at runtime.");
            }

            if (Object.FindAnyObjectByType<EventSystem>() == null)
            {
                Debug.LogWarning("No EventSystem found. Bootstrapper will create one at runtime.");
            }

            Debug.Log("Prototype validation complete.");
        }
    }
}
