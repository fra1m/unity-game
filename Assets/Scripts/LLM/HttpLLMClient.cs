using System;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine.Networking;

namespace Game.LLM
{
    public class HttpLLMClient : ILLMClient
    {
        private readonly LLMConfig config;

        public HttpLLMClient(LLMConfig llmConfig)
        {
            config = llmConfig;
        }

        public async Task<string> SendAsync(LLMRequest request, CancellationToken ct)
        {
            if (config == null || string.IsNullOrEmpty(config.endpointUrl))
            {
                return "LLM endpoint not configured.";
            }

            string apiKey = ResolveApiKey();
            if (string.IsNullOrEmpty(apiKey))
            {
                return "LLM apiKey missing.";
            }

            var payload = new LLMHttpPayload
            {
                model = config.model,
                system = request.systemPrompt,
                user = request.userPrompt,
                npcContext = request.npcContext,
                worldContext = request.worldContext
            };

            string json = UnityEngine.JsonUtility.ToJson(payload);
            using (var webRequest = new UnityWebRequest(config.endpointUrl, "POST"))
            {
                byte[] body = Encoding.UTF8.GetBytes(json);
                webRequest.uploadHandler = new UploadHandlerRaw(body);
                webRequest.downloadHandler = new DownloadHandlerBuffer();
                webRequest.SetRequestHeader("Content-Type", "application/json");
                webRequest.SetRequestHeader("Authorization", "Bearer " + apiKey);

                var operation = webRequest.SendWebRequest();
                while (!operation.isDone)
                {
                    if (ct.IsCancellationRequested)
                    {
                        webRequest.Abort();
                        return "LLM request cancelled.";
                    }

                    await Task.Yield();
                }

                if (webRequest.result != UnityWebRequest.Result.Success)
                {
                    return "LLM error: " + webRequest.error;
                }

                return webRequest.downloadHandler.text;
            }
        }

        private string ResolveApiKey()
        {
            if (config == null)
            {
                return string.Empty;
            }

            string envVar = string.IsNullOrEmpty(config.apiKeyEnvVar) ? "LLM_API_KEY" : config.apiKeyEnvVar;
            return Environment.GetEnvironmentVariable(envVar);
        }

        [Serializable]
        private class LLMHttpPayload
        {
            public string model;
            public string system;
            public string user;
            public string npcContext;
            public string worldContext;
        }
    }
}
