using AiKnowledgeAssistant.Models;
using System.Text.RegularExpressions;

namespace AiKnowledgeAssistant.Services.ChunkingService
{
	public class ChunkingService : IChunkingService
	{
		private readonly ChunkingOptions _options;

		public ChunkingService(ChunkingOptions options)
		{
			_options = options;
		}

		public IReadOnlyList<ChunkOutput> Chunk(ChunkInput input)
		{
			var results = new List<ChunkOutput>();

			var paragraphs = BuildParagraphs(input.Pages);

			var currentParagraphs = new List<PageParagraph>();
			var currentTokenCount = 0;

			var chunkIndex = 0;

			foreach (var paragraph in paragraphs)
			{
				var paragraphTokens = EstimateTokens(paragraph.Text);

				if (paragraphTokens > _options.MaxTokens)
				{
					FlushCurrentChunk(
						results,
						input.DocumentId,
						ref chunkIndex,
						currentParagraphs);

					currentParagraphs.Clear();
					currentTokenCount = 0;

					var splitParagraphs =
						SplitLargeParagraph(paragraph);

					foreach (var part in splitParagraphs)
					{
						results.Add(
							CreateChunk(
								input.DocumentId,
								chunkIndex++,
								new[] { part }));
					}

					continue;
				}

				if (currentTokenCount + paragraphTokens >
					_options.MaxTokens &&
					currentParagraphs.Count > 0)
				{
					FlushCurrentChunk(
						results,
						input.DocumentId,
						ref chunkIndex,
						currentParagraphs);

					currentParagraphs =
						CreateOverlap(currentParagraphs);

					currentTokenCount =
						currentParagraphs.Sum(
							x => EstimateTokens(x.Text));
				}

				currentParagraphs.Add(paragraph);
				currentTokenCount += paragraphTokens;
			}

			FlushCurrentChunk(
				results,
				input.DocumentId,
				ref chunkIndex,
				currentParagraphs);

			return results;
		}

		private List<PageParagraph> BuildParagraphs(
			IReadOnlyList<PdfPageText> pages)
		{
			var result = new List<PageParagraph>();

			foreach (var page in pages)
			{
				var normalized = NormalizeText(page.Text);

				if (string.IsNullOrWhiteSpace(normalized))
					continue;

				var paragraphs = Regex.Split(
					normalized,
					@"\r?\n\s*\r?\n")
					.Select(x => x.Trim())
					.Where(x => !string.IsNullOrWhiteSpace(x));

				foreach (var paragraph in paragraphs)
				{
					result.Add(new PageParagraph
					{
						PageNumber = page.PageNumber,
						Text = paragraph
					});
				}
			}

			return result;
		}

		private void FlushCurrentChunk(
			List<ChunkOutput> results,
			Guid documentId,
			ref int chunkIndex,
			List<PageParagraph> paragraphs)
		{
			if (paragraphs.Count == 0)
				return;

			results.Add(
				CreateChunk(
					documentId,
					chunkIndex++,
					paragraphs));
		}

		private ChunkOutput CreateChunk(
			Guid documentId,
			int chunkIndex,
			IEnumerable<PageParagraph> paragraphs)
		{
			var list = paragraphs.ToList();

			var text = string.Join(
				Environment.NewLine + Environment.NewLine,
				list.Select(x => x.Text));

			return new ChunkOutput
			{
				DocumentId = documentId,
				ChunkIndex = chunkIndex,

				StartPageNumber = list.Min(x => x.PageNumber),

				EndPageNumber = list.Max(x => x.PageNumber),

				Text = text,

				TokenCount = EstimateTokens(text)
			};
		}

		private List<PageParagraph> CreateOverlap(
			List<PageParagraph> paragraphs)
		{
			var result = new List<PageParagraph>();

			var tokenCount = 0;

			for (var i = paragraphs.Count - 1; i >= 0; i--)
			{
				var tokens = EstimateTokens(paragraphs[i].Text);

				if (tokenCount + tokens >
					_options.OverlapTokens)
				{
					break;
				}

				result.Insert(0, paragraphs[i]);
				tokenCount += tokens;
			}

			return result;
		}

		private IEnumerable<PageParagraph> SplitLargeParagraph(
			PageParagraph paragraph)
		{
			var sentences = Regex.Split(
				paragraph.Text,
				@"(?<=[.!?।])\s+")
				.Where(x => !string.IsNullOrWhiteSpace(x));

			var current = new List<string>();
			var currentTokens = 0;

			foreach (var sentence in sentences)
			{
				var tokens = EstimateTokens(sentence);

				if (currentTokens + tokens >
					_options.MaxTokens &&
					current.Count > 0)
				{
					yield return new PageParagraph
					{
						PageNumber = paragraph.PageNumber,
						Text = string.Join(" ", current)
					};

					current.Clear();
					currentTokens = 0;
				}

				current.Add(sentence.Trim());
				currentTokens += tokens;
			}

			if (current.Count > 0)
			{
				yield return new PageParagraph
				{
					PageNumber = paragraph.PageNumber,
					Text = string.Join(" ", current)
				};
			}
		}

		private static string NormalizeText(string text)
		{
			return Regex.Replace(
				text ?? string.Empty,
				@"[ \t]+",
				" ")
				.Trim();
		}

		private static int EstimateTokens(string text)
		{
			return Math.Max(
				1,
				(int)Math.Ceiling(text.Length / 4.0));
		}

		private class PageParagraph
		{
			public int PageNumber { get; init; }

			public string Text { get; init; } = string.Empty;
		}
	}
}