using System.Threading;
using System.Threading.Tasks;

namespace Game.LLM
{
    public class MockLLMClient : ILLMClient
    {
        private readonly System.Random rng;

        private readonly string[] replyStarters =
        {
            "Hmm.",
            "I see.",
            "Let me think.",
            "Well...",
            "Listen."
        };

        private readonly string[] replyBody =
        {
            "The town feels uneasy these days.",
            "People whisper about the war shifting.",
            "I keep my eyes open and my coin purse closer.",
            "If you want answers, ask the right people.",
            "Not everyone here is who they seem."
        };

        public MockLLMClient(int seed)
        {
            rng = new System.Random(seed);
        }

        public Task<string> SendAsync(LLMRequest request, CancellationToken ct)
        {
            string starter = replyStarters[rng.Next(0, replyStarters.Length)];
            string body = replyBody[rng.Next(0, replyBody.Length)];
            string response = $"{starter} {body}";
            return Task.FromResult(response);
        }
    }
}
