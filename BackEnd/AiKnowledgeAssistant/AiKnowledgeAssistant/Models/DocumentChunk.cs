namespace AiKnowledgeAssistant.Domains
{
	public class DocumentChunk
	{
		public Guid Id { get; set; }

		public Guid DocumentId { get; set; }

		public int ChunkIndex { get; set; }

		public int? StartPageNumber { get; set; }

		public int? EndPageNumber { get; set; }

		public string? SectionTitle { get; set; }

		public string ChunkText { get; set; } = null!;

		public string? VectorData { get; set; }

		public int? TokenCount { get; set; }

		public string? ChunkHash { get; set; }

		public DateTime CreatedAt { get; set; }

		public Document Document { get; set; } = null!;
	}
}
