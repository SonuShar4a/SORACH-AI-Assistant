using AiKnowledgeAssistant.DbContext;
using AiKnowledgeAssistant.Domains;
using AiKnowledgeAssistant.Models;
using AiKnowledgeAssistant.Services.ChunkingService;
using AiKnowledgeAssistant.Services.EmbeddingService;
using AiKnowledgeAssistant.Services.PdfTextExtractor;
using Microsoft.EntityFrameworkCore;

namespace AiKnowledgeAssistant.Services.DocumentProcessingService
{
	public sealed class DocumentProcessingService : IDocumentProcessingService
	{
		private readonly AppDbContext _db;
		private readonly IPdfTextExtractor _pdfTextExtractor;
		private readonly IChunkingService _chunkingService;
		private readonly IEmbeddingService _embeddingService;

		public DocumentProcessingService(
			AppDbContext db,
			IPdfTextExtractor pdfTextExtractor,
			IChunkingService chunkingService,
			IEmbeddingService embeddingService)
		{
			_db = db;
			_pdfTextExtractor = pdfTextExtractor;
			_chunkingService = chunkingService;
			_embeddingService = embeddingService;
		}

		public async Task ProcessAsync(
			Guid documentId,
			string? userId = null,
			CancellationToken cancellationToken = default)
		{
			var query = _db.Documents.AsQueryable();
			if (!string.IsNullOrWhiteSpace(userId))
			{
				query = query.Where(x => x.UserId == userId);
			}

			var document = await query
				.FirstOrDefaultAsync(
					x => x.Id == documentId,
					cancellationToken);

			if (document is null)
			{
				throw new KeyNotFoundException(
					$"Document '{documentId}' was not found.");
			}

			try
			{
				// ----------------------------------------
				// 1. Mark document as processing
				// ----------------------------------------

				document.Status = DocumentStatus.Processing;
				document.ErrorMessage = null;
				document.UpdatedAt = DateTime.UtcNow;

				await _db.SaveChangesAsync(cancellationToken);


				// ----------------------------------------
				// 2. Extract PDF text
				// ----------------------------------------

				await using var pdfStream =
					new MemoryStream(document.FileContent, writable: false);

				var extractionResult =
					await _pdfTextExtractor.ExtractAsync(
						pdfStream,
						cancellationToken);

				document.PageCount =
					extractionResult.PageCount;


				// ----------------------------------------
				// 3. Create chunks
				// ----------------------------------------

				var chunkInput = new ChunkInput
				{
					DocumentId = document.Id,
					Pages = extractionResult.Pages
				};

				var chunks =
					_chunkingService.Chunk(chunkInput);

				if (chunks.Count == 0)
				{
					throw new InvalidOperationException(
						"No text chunks could be created from the PDF.");
				}


				// ----------------------------------------
				// 4. Remove existing chunks
				// ----------------------------------------

				var existingChunks =
					await _db.DocumentChunks
						.Where(x => x.DocumentId == document.Id)
						.ToListAsync(cancellationToken);

				if (existingChunks.Count > 0)
				{
					_db.DocumentChunks.RemoveRange(existingChunks);

					await _db.SaveChangesAsync(cancellationToken);
				}


				// ----------------------------------------
				// 5. Generate embeddings in batches
				// ----------------------------------------

				const int embeddingBatchSize = 24;
				var entities =
					new List<DocumentChunk>(chunks.Count);

				foreach (var batch in chunks.Chunk(embeddingBatchSize))
				{
					cancellationToken.ThrowIfCancellationRequested();

					var embeddings =
						await _embeddingService.GenerateBatchAsync(
							batch.Select(c => c.Text).ToArray(),
							cancellationToken);

					for (var i = 0; i < batch.Length; i++)
					{
						var chunk = batch[i];
						var embedding = embeddings[i];

						if (embedding.Length != 1024)
						{
							throw new InvalidOperationException(
								$"Expected a 1024-dimensional embedding " +
								$"but received {embedding.Length}.");
						}

						var vectorData = FormatVector(embedding);

						entities.Add(new DocumentChunk
						{
							Id = Guid.NewGuid(),
							DocumentId = document.Id,
							ChunkIndex = chunk.ChunkIndex,
							StartPageNumber = chunk.StartPageNumber,
							EndPageNumber = chunk.EndPageNumber,
							SectionTitle = chunk.SectionTitle,
							ChunkText = chunk.Text,
							TokenCount = chunk.TokenCount,
							VectorData = vectorData,
							CreatedAt = DateTime.UtcNow
						});
					}
				}


				// ----------------------------------------
				// 6. Save chunks + embeddings
				// ----------------------------------------

				_db.DocumentChunks.AddRange(entities);

				document.Status =
					DocumentStatus.Ready;

				document.ProcessedAt =
					DateTime.UtcNow;

				document.UpdatedAt =
					DateTime.UtcNow;

				document.ErrorMessage = null;

				await _db.SaveChangesAsync(
					cancellationToken);
			}
			catch (OperationCanceledException)
			{
				throw;
			}
			catch (Exception ex)
			{
				// Detach any tracked chunks that failed insertion to prevent secondary DbUpdateException
				_db.ChangeTracker.Clear();

				var docToUpdate = await _db.Documents.FirstOrDefaultAsync(x => x.Id == documentId, CancellationToken.None);
				if (docToUpdate != null)
				{
					docToUpdate.Status = DocumentStatus.Failed;
					docToUpdate.ErrorMessage = ex.Message;
					docToUpdate.UpdatedAt = DateTime.UtcNow;
					await _db.SaveChangesAsync(CancellationToken.None);
				}

				throw;
			}
		}

		private static string FormatVector(float[] values)
		{
			var sb = new System.Text.StringBuilder("[", values.Length * 12);
			for (int i = 0; i < values.Length; i++)
			{
				if (i > 0) sb.Append(',');
				sb.Append(values[i].ToString("R", System.Globalization.CultureInfo.InvariantCulture));
			}
			sb.Append(']');
			return sb.ToString();
		}
	}
}
