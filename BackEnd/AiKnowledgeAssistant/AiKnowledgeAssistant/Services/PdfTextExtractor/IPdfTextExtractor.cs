using AiKnowledgeAssistant.Models;

namespace AiKnowledgeAssistant.Services.PdfTextExtractor
{
	public interface IPdfTextExtractor
	{
		Task<PdfExtractionResult> ExtractAsync(
			Stream pdfStream,
			CancellationToken cancellationToken = default);
	}
}
