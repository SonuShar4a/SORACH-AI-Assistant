using AiKnowledgeAssistant.Models;

namespace AiKnowledgeAssistant.Services.ChunkingService
{
	public interface IChunkingService
	{
		IReadOnlyList<ChunkOutput> Chunk(
			ChunkInput input);
	}
}
