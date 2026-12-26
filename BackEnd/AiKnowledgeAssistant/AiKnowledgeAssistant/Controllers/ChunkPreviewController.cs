using AiKnowledgeAssistant.DbContext;
using AiKnowledgeAssistant.Models;
using AiKnowledgeAssistant.Services.ChunkingService;
using AiKnowledgeAssistant.Services.PdfTextExtractor;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace AiKnowledgeAssistant.Controllers
{
	[ApiController]
	[Route("api/documents")]
	[Authorize]
	public class ChunkPreviewController : ControllerBase
	{
		private readonly AppDbContext _dbContext;
		private readonly IPdfTextExtractor _pdfTextExtractor;
		private readonly IChunkingService _chunkingService;

		public ChunkPreviewController(
			AppDbContext dbContext,
			IPdfTextExtractor pdfTextExtractor,
			IChunkingService chunkingService)
		{
			_dbContext = dbContext;
			_pdfTextExtractor = pdfTextExtractor;
			_chunkingService = chunkingService;
		}

		[HttpGet("{id:guid}/chunks/preview")]
		public async Task<IActionResult> Preview(
			Guid id,
			CancellationToken cancellationToken)
		{
			var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
			if (string.IsNullOrWhiteSpace(userId))
			{
				return Unauthorized(new { message = "User identity not found in token." });
			}

			var document =
				await _dbContext.Documents
					.AsNoTracking()
					.FirstOrDefaultAsync(
						x => x.Id == id && x.UserId == userId,
						cancellationToken);

			if (document == null)
			{
				return NotFound(new
				{
					message = "Document not found."
				});
			}

			await using var stream =
				new MemoryStream(document.FileContent);

			var extraction =
				await _pdfTextExtractor.ExtractAsync(
					stream,
					cancellationToken);

			var input = new ChunkInput
			{
				DocumentId = document.Id,
				Pages = extraction.Pages
			};

			var chunks =
				_chunkingService.Chunk(input);

			return Ok(new
			{
				documentId = document.Id,
				documentName = document.FileName,
				pageCount = extraction.PageCount,
				chunkCount = chunks.Count,
				chunks
			});
		}
	}
}