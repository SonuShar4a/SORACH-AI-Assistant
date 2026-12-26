namespace AiKnowledgeAssistant.Models
{
	public class ChunkOutput
	{
		public Guid DocumentId { get; init; }

		public int ChunkIndex { get; init; }

		public int? StartPageNumber { get; init; }

		public int? EndPageNumber { get; init; }

		public string? SectionTitle { get; init; }

		public string Text { get; init; } = string.Empty;

		public int TokenCount { get; init; }
	}
}
