using AiKnowledgeAssistant.Services.VectorSearchService.DTOs;

namespace AiKnowledgeAssistant.Services.VectorSearchService
{
	public interface IVectorSearchService
	{
		Task<IReadOnlyList<RetrievedChunk>> SearchAsync(
			string question,
			float[] queryEmbedding,
			int topK = 5,
			string? userId = null,
			string? contextualRetrievalInput = null,
			CancellationToken cancellationToken = default);
	}
}
