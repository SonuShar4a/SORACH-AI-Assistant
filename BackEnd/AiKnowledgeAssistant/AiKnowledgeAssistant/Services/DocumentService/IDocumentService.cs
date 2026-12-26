using AiKnowledgeAssistant.Domains;

namespace AiKnowledgeAssistant.Services.DocumentService
{
	public interface IDocumentService
	{
		Task<Document> UploadAsync(
			Stream fileStream,
			string fileName,
			string contentType,
			long fileSize,
			string? userId = null,
			CancellationToken cancellationToken = default);

		Task RetryProcessingAsync(
			Guid documentId,
			string? userId = null,
			CancellationToken cancellationToken = default);

		Task ReprocessAsync(
			Guid documentId,
			string? userId = null,
			CancellationToken cancellationToken = default);
	}
}
