using AiKnowledgeAssistant.DbContext;
using AiKnowledgeAssistant.Domains;
using AiKnowledgeAssistant.Exceptions;
using AiKnowledgeAssistant.Services.DocumentProcessingService;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;

namespace AiKnowledgeAssistant.Services.DocumentService
{
	public class DocumentService : IDocumentService
	{
		private readonly AppDbContext _dbContext;
		private readonly IDocumentProcessingQueue _documentProcessingQueue;

		public DocumentService(AppDbContext dbContext, IDocumentProcessingQueue documentProcessingQueue)
		{
			_dbContext = dbContext;
			_documentProcessingQueue = documentProcessingQueue;
		}

		public async Task<Document> UploadAsync(
			Stream fileStream,
			string fileName,
			string contentType,
			long fileSize,
			string? userId = null,
			CancellationToken cancellationToken = default)
		{
			if (fileStream == null)
			{
				throw new ArgumentNullException(nameof(fileStream));
			}

			if (fileStream.CanSeek)
			{
				fileStream.Position = 0;
			}

			// Sanitize filename to prevent directory traversal or control character injection
			var sanitizedFileName = Path.GetFileName(fileName);
			if (string.IsNullOrWhiteSpace(sanitizedFileName))
			{
				sanitizedFileName = "document.pdf";
			}

			var fileHash = await CalculateSha256Async(
				fileStream,
				cancellationToken);

			// Check duplicate document for this specific user (project only Id, never load FileContent)
			var duplicateQuery = _dbContext.Documents.AsNoTracking().AsQueryable();
			if (!string.IsNullOrWhiteSpace(userId))
			{
				duplicateQuery = duplicateQuery.Where(x => x.UserId == userId);
			}

			var existingDocumentId = await duplicateQuery
				.Where(x => x.FileHash == fileHash)
				.Select(x => (Guid?)x.Id)
				.FirstOrDefaultAsync(cancellationToken);

			if (existingDocumentId != null)
			{
				throw new DuplicateDocumentException(
					$"A document with the same content already exists in your account. " +
					$"DocumentId: {existingDocumentId.Value}");
			}

			if (fileStream.CanSeek)
			{
				fileStream.Position = 0;
			}

			await using var memoryStream = fileSize > 0 && fileSize <= int.MaxValue
				? new MemoryStream((int)fileSize)
				: new MemoryStream();

			await fileStream.CopyToAsync(
				memoryStream,
				cancellationToken);

			var document = new Document
			{
				Id = Guid.NewGuid(),

				FileName = sanitizedFileName,

				FileContent = memoryStream.ToArray(),

				FileSize = fileSize,

				ContentType = contentType,

				Status = DocumentStatus.Uploaded,

				FileHash = fileHash,

				UserId = userId,

				CreatedAt = DateTime.UtcNow
			};

			_dbContext.Documents.Add(document);

			await _dbContext.SaveChangesAsync(
				cancellationToken);

			return document;
		}


		public async Task RetryProcessingAsync(
			Guid documentId,
			string? userId = null,
			CancellationToken cancellationToken = default)
		{
			var query = _dbContext.Documents.AsNoTracking().AsQueryable();
			if (!string.IsNullOrWhiteSpace(userId))
			{
				query = query.Where(x => x.UserId == userId);
			}

			var status = await query
				.Where(x => x.Id == documentId)
				.Select(x => (DocumentStatus?)x.Status)
				.FirstOrDefaultAsync(cancellationToken);

			if (status is null)
			{
				throw new KeyNotFoundException(
					$"Document '{documentId}' was not found.");
			}

			if (status.Value != DocumentStatus.Failed)
			{
				throw new InvalidOperationException(
					"Only failed documents can be retried.");
			}

			await _documentProcessingQueue.EnqueueAsync(
				documentId,
				userId,
				cancellationToken);
		}

		public async Task ReprocessAsync(
			Guid documentId,
			string? userId = null,
			CancellationToken cancellationToken = default)
		{
			var query = _dbContext.Documents.AsNoTracking().AsQueryable();
			if (!string.IsNullOrWhiteSpace(userId))
			{
				query = query.Where(x => x.UserId == userId);
			}

			var status = await query
				.Where(x => x.Id == documentId)
				.Select(x => (DocumentStatus?)x.Status)
				.FirstOrDefaultAsync(cancellationToken);

			if (status is null)
			{
				throw new KeyNotFoundException(
					$"Document '{documentId}' was not found.");
			}

			if (status.Value != DocumentStatus.Ready)
			{
				throw new InvalidOperationException(
					"Only ready documents can be reprocessed.");
			}

			await _documentProcessingQueue.EnqueueAsync(
				documentId,
				userId,
				cancellationToken);
		}

		private static async Task<string> CalculateSha256Async(
			Stream stream,
			CancellationToken cancellationToken)
		{
			using var sha256 = SHA256.Create();

			var hash = await sha256.ComputeHashAsync(
				stream,
				cancellationToken);

			return Convert.ToHexString(hash);
		}
	}
}
