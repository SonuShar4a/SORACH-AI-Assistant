using AiKnowledgeAssistant.Models;
using UglyToad.PdfPig;

namespace AiKnowledgeAssistant.Services.PdfTextExtractor
{
	public class PdfPigTextExtractor : IPdfTextExtractor
	{
		public Task<PdfExtractionResult> ExtractAsync(
			Stream pdfStream,
			CancellationToken cancellationToken = default)
		{
			if (pdfStream == null)
			{
				throw new ArgumentNullException(nameof(pdfStream));
			}

			if (pdfStream.CanSeek)
			{
				pdfStream.Position = 0;
			}

			using var document =
				PdfDocument.Open(pdfStream);

			var pages = new List<PdfPageText>();

			foreach (var page in document.GetPages())
			{
				cancellationToken.ThrowIfCancellationRequested();

				var text = page.Text?.Trim() ?? string.Empty;

				pages.Add(new PdfPageText
				{
					PageNumber = page.Number,
					Text = text
				});
			}

			var result = new PdfExtractionResult
			{
				PageCount = pages.Count,
				Pages = pages
			};

			return Task.FromResult(result);
		}
	}
}
