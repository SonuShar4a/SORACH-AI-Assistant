namespace AiKnowledgeAssistant.Services.VectorSearchService.DTOs
{
	public sealed class RetrievedChunk
	{
		public Guid ChunkId { get; init; }

		public Guid DocumentId { get; init; }

		public int ChunkIndex { get; init; }

		public int? StartPageNumber { get; init; }

		public int? EndPageNumber { get; init; }

		public string? SectionTitle { get; init; }

		public string Text { get; init; } = string.Empty;

		public double Similarity { get; init; }
	}

	public sealed class VectorSearchRequest
	{
		public string Question { get; set; } = string.Empty;

		public int TopK { get; set; } = 5;
	}

	public sealed class ScoredChunk
	{
		public Guid ChunkId { get; init; }

		public Guid DocumentId { get; init; }

		public int ChunkIndex { get; init; }

		public int? StartPageNumber { get; init; }

		public int? EndPageNumber { get; init; }

		public string? SectionTitle { get; init; }

		public string Text { get; init; } = string.Empty;

		public double Similarity { get; init; }

		public double KeywordScore { get; init; }

		public double CombinedScore { get; init; }
	}
}
