namespace AiKnowledgeAssistant.Models
{
	public class ChunkInput
	{
		public Guid DocumentId { get; init; }

		public IReadOnlyList<PdfPageText> Pages { get; init; }
			= Array.Empty<PdfPageText>();
	}
}
