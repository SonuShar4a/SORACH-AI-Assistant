using AiKnowledgeAssistant.Services.EmbeddingService;
using AiKnowledgeAssistant.Services.VectorSearchService;
using AiKnowledgeAssistant.Services.VectorSearchService.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace AiKnowledgeAssistant.Controllers
{
	[ApiController]
	[Route("api/search")]
	[Authorize]
	public class VectorSearchController : ControllerBase
	{
		private readonly IEmbeddingService _embeddingService;
		private readonly IVectorSearchService _vectorSearchService;

		public VectorSearchController(
			IEmbeddingService embeddingService,
			IVectorSearchService vectorSearchService)
		{
			_embeddingService = embeddingService;
			_vectorSearchService = vectorSearchService;
		}

		[HttpPost]
		public async Task<IActionResult> Search(
			[FromBody] VectorSearchRequest request,
			CancellationToken cancellationToken)
		{
			var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
			if (string.IsNullOrWhiteSpace(userId))
			{
				return Unauthorized(new { Error = "User identity not found in token." });
			}

			if (!IsMeaningfulQuestion(request.Question))
			{
				return BadRequest(new
				{
					Error = "Please enter a meaningful question."
				});
			}

			var queryEmbedding =
				await _embeddingService.GenerateAsync(
					request.Question,
					cancellationToken);

			var results =
				await _vectorSearchService.SearchAsync(
					request.Question,
					queryEmbedding,
					request.TopK,
					userId,
					cancellationToken: cancellationToken);

			return Ok(new
			{
				Question = request.Question,
				Results = results
			});
		}

		private static bool IsMeaningfulQuestion(string question)
		{
			var normalized = question.Trim();

			if (string.IsNullOrWhiteSpace(normalized))
			{
				return false;
			}

			var meaningfulCharacters =
				normalized.Count(char.IsLetterOrDigit);

			return meaningfulCharacters >= 3;
		}
	}
}
