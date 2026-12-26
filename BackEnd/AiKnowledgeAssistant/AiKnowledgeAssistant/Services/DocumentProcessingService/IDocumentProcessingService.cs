namespace AiKnowledgeAssistant.Services.DocumentProcessingService
{
	public interface IDocumentProcessingService
	{
		Task ProcessAsync(
			Guid documentId,
			string? userId = null,
			CancellationToken cancellationToken = default);
	}
}
