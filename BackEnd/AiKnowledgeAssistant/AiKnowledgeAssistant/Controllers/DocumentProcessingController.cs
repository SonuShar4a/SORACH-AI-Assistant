using AiKnowledgeAssistant.Services.DocumentProcessingService;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace AiKnowledgeAssistant.Controllers
{
	[ApiController]
	[Route("api/document-processing")]
	[Authorize]
	public class DocumentProcessingController : ControllerBase
	{
		private readonly IDocumentProcessingQueue _processingQueue;

		public DocumentProcessingController(
			IDocumentProcessingQueue processingQueue)
		{
			_processingQueue = processingQueue;
		}

		[HttpPost("{documentId:guid}")]
		public async Task<IActionResult> Process(
			Guid documentId,
			CancellationToken cancellationToken)
		{
			var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
			if (string.IsNullOrWhiteSpace(userId))
			{
				return Unauthorized(new { message = "User identity not found in token." });
			}

			await _processingQueue.EnqueueAsync(
				documentId,
				userId,
				cancellationToken);

			return Accepted(new
			{
				DocumentId = documentId,
				Status = "Queued"
			});
		}
	}
}
