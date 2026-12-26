namespace AiKnowledgeAssistant.Services.EmbeddingService
{
	public interface IEmbeddingService
	{
		Task<float[]> GenerateAsync(
			string text,
			CancellationToken cancellationToken = default);

		Task<float[][]> GenerateBatchAsync(
			IReadOnlyList<string> texts,
			CancellationToken cancellationToken = default);
	}
}
