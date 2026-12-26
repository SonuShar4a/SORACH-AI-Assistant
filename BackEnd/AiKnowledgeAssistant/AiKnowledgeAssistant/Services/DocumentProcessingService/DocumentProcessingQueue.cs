using System.Threading.Channels;

namespace AiKnowledgeAssistant.Services.DocumentProcessingService
{
	public sealed record DocumentProcessingJob(
		Guid DocumentId,
		string? UserId = null);

	public interface IDocumentProcessingQueue
	{
		ValueTask EnqueueAsync(
			Guid documentId,
			string? userId = null,
			CancellationToken cancellationToken = default);

		ValueTask<DocumentProcessingJob> DequeueAsync(
			CancellationToken cancellationToken);
	}

	public sealed class DocumentProcessingQueue : IDocumentProcessingQueue
	{
		private readonly Channel<DocumentProcessingJob> _channel;

		public DocumentProcessingQueue()
		{
			var options = new UnboundedChannelOptions
			{
				SingleReader = true,
				SingleWriter = false
			};
			_channel = Channel.CreateUnbounded<DocumentProcessingJob>(options);
		}

		public ValueTask EnqueueAsync(
			Guid documentId,
			string? userId = null,
			CancellationToken cancellationToken = default)
		{
			var job = new DocumentProcessingJob(documentId, userId);
			return _channel.Writer.WriteAsync(job, cancellationToken);
		}

		public ValueTask<DocumentProcessingJob> DequeueAsync(
			CancellationToken cancellationToken)
		{
			return _channel.Reader.ReadAsync(cancellationToken);
		}
	}
}
