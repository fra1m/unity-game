using UnityEngine;

namespace Game.LLM
{
    [CreateAssetMenu(menuName = "Game/LLM/LLMConfig")]
    public class LLMConfig : ScriptableObject
    {
        public string endpointUrl;
        public string apiKeyEnvVar = "LLM_API_KEY";
        public string model = "";
        public bool preferHttpClient = false;
    }
}
