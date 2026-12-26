namespace AiKnowledgeAssistant.Models
{
	public class PdfExtractionResult
	{
		public int PageCount { get; init; }

		public IReadOnlyList<PdfPageText> Pages { get; init; }
			= Array.Empty<PdfPageText>();
	}
}
