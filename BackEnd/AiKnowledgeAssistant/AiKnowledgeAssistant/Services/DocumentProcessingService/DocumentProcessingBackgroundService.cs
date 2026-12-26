using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace AiKnowledgeAssistant.Services.DocumentProcessingService
{
	public sealed class DocumentProcessingBackgroundService : BackgroundService
	{
		private const int MaxRetries = 3;
		private static readonly TimeSpan InitialRetryDelay = TimeSpan.FromSeconds(2);

		private readonly IDocumentProcessingQueue _queue;
		private readonly IServiceScopeFactory _scopeFactory;
		private readonly ILogger<DocumentProcessingBackgroundService> _logger;

		public DocumentProcessingBackgroundService(
			IDocumentProcessingQueue queue,
			IServiceScopeFactory scopeFactory,
			ILogger<DocumentProcessingBackgroundService> logger)
		{
			_queue = queue;
			_scopeFactory = scopeFactory;
			_logger = logger;
		}

		protected override async Task ExecuteAsync(CancellationToken stoppingToken)
		{
			_logger.LogInformation("DocumentProcessingBackgroundService started.");

			while (!stoppingToken.IsCancellationRequested)
			{
				DocumentProcessingJob job;
				try
				{
					job = await _queue.DequeueAsync(stoppingToken);
				}
				catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
				{
					break;
				}

				await ProcessWithRetryAsync(job, stoppingToken);
			}

			_logger.LogInformation("DocumentProcessingBackgroundService stopped.");
		}

		private async Task ProcessWithRetryAsync(
			DocumentProcessingJob job,
			CancellationToken stoppingToken)
		{
			for (var attempt = 1; attempt <= MaxRetries; attempt++)
			{
				try
				{
					using var scope = _scopeFactory.CreateScope();
					var processingService = scope.ServiceProvider
						.GetRequiredService<IDocumentProcessingService>();

					await processingService.ProcessAsync(
						job.DocumentId,
						job.UserId,
						stoppingToken);

					_logger.LogInformation(
						"Successfully processed document {DocumentId} on attempt {Attempt}.",
						job.DocumentId,
						attempt);

					return;
				}
				catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
				{
					_logger.LogInformation(
						"Processing cancelled for document {DocumentId} due to shutdown.",
						job.DocumentId);
					return;
				}
				catch (KeyNotFoundException ex)
				{
					_logger.LogWarning(
						ex,
						"Document {DocumentId} not found; skipping retries.",
						job.DocumentId);
					return;
				}
				catch (Exception ex) when (attempt < MaxRetries)
				{
					var delay = TimeSpan.FromTicks(
						InitialRetryDelay.Ticks * (1L << (attempt - 1)));

					_logger.LogWarning(
						ex,
						"Error processing document {DocumentId} on attempt {Attempt}/{MaxRetries}. Retrying in {DelaySeconds}s.",
						job.DocumentId,
						attempt,
						MaxRetries,
						delay.TotalSeconds);

					try
					{
						await Task.Delay(delay, stoppingToken);
					}
					catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
					{
						return;
					}
				}
				catch (Exception ex)
				{
					_logger.LogError(
						ex,
						"Failed to process document {DocumentId} after {MaxRetries} attempts.",
						job.DocumentId,
						MaxRetries);
				}
			}
		}
	}
}
