namespace AiKnowledgeAssistant.Services.VectorSearchService
{
	public interface IEmbeddingCacheService
	{
		Task<IReadOnlyList<CachedChunkVector>> GetUserVectorsAsync(string? userId, CancellationToken cancellationToken = default);
		void InvalidateUser(string? userId);
	}

	public sealed class CachedChunkVector
	{
		public Guid Id { get; init; }
		public Guid DocumentId { get; init; }
		public string? UserId { get; init; }
		public int ChunkIndex { get; init; }
		public int? StartPageNumber { get; init; }
		public int? EndPageNumber { get; init; }
		public string? SectionTitle { get; init; }
		public string ChunkText { get; init; } = string.Empty;
		public float[] Embedding { get; init; } = Array.Empty<float>();
		public double Norm { get; init; }
		public HashSet<string> CachedTerms { get; init; } = new(StringComparer.OrdinalIgnoreCase);
	}
}
