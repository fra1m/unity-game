using System.Threading;
using System.Threading.Tasks;

namespace Game.LLM
{
    public interface ILLMClient
    {
        Task<string> SendAsync(LLMRequest request, CancellationToken ct);
    }
}
