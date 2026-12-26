using AiKnowledgeAssistant.DbContext;
using AiKnowledgeAssistant.Exceptions;
using AiKnowledgeAssistant.Services.DocumentService;
using AiKnowledgeAssistant.Services.DocumentService.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace AiKnowledgeAssistant.Controllers
{

	[ApiController]
	[Route("api/documents")]
	[Authorize]
	public class DocumentsController : ControllerBase
	{
		private readonly IDocumentService _documentService;
		private readonly AppDbContext _dbContext;

		public DocumentsController(
			IDocumentService documentService,
			AppDbContext dbContext)
		{
			_documentService = documentService;
			_dbContext = dbContext;
		}

		private string? GetCurrentUserId() =>
			User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");

		[HttpPost]
		[RequestSizeLimit(50 * 1024 * 1024)]
		public async Task<IActionResult> Upload(
			[FromForm] UploadDocumentRequest request,
			CancellationToken cancellationToken)
		{
			var userId = GetCurrentUserId();
			if (string.IsNullOrWhiteSpace(userId))
			{
				return Unauthorized(new { message = "User identity not found in token." });
			}

			if (request.File == null)
			{
				return BadRequest(new
				{
					message = "A PDF file is required."
				});
			}

			if (request.File.Length == 0)
			{
				return BadRequest(new
				{
					message = "The uploaded file is empty."
				});
			}

			var extension =
				Path.GetExtension(
					request.File.FileName);

			if (!string.Equals(
					extension,
					".pdf",
					StringComparison.OrdinalIgnoreCase))
			{
				return BadRequest(new
				{
					message = "Only PDF files are supported."
				});
			}

			try
			{
				await using var stream =
					request.File.OpenReadStream();

				// Validate PDF magic bytes (%PDF) to prevent extension-spoofing attacks
				var magic = new byte[4];
				var read = await stream.ReadAsync(magic.AsMemory(0, 4));
				if (read < 4 || magic[0] != 0x25 || magic[1] != 0x50 || magic[2] != 0x44 || magic[3] != 0x46)
				{
					return BadRequest(new { message = "The uploaded file does not appear to be a valid PDF." });
				}
				stream.Seek(0, SeekOrigin.Begin);

				var document =
					await _documentService.UploadAsync(
						stream,
						request.File.FileName,
						request.File.ContentType,
						request.File.Length,
						userId,
						cancellationToken);

				return Created(
					$"/api/documents/{document.Id}",
					new
					{
						id = document.Id,
						fileName = document.FileName,
						fileSize = document.FileSize,
						status = document.Status.ToString(),
						createdAt = document.CreatedAt
					});
			}
			catch (DuplicateDocumentException ex)
			{
				return Conflict(new
				{
					message = ex.Message
				});
			}
		}


		[HttpGet]
		public async Task<IActionResult> GetDocuments(
			[FromQuery] int? page = null,
			[FromQuery] int? pageSize = null,
			CancellationToken cancellationToken = default)
		{
			var userId = GetCurrentUserId();
			if (string.IsNullOrWhiteSpace(userId))
			{
				return Unauthorized(new { message = "User identity not found in token." });
			}

			var baseQuery = _dbContext.Documents
				.AsNoTracking()
				.Where(d => d.UserId == userId);

			// Selective metadata projection – never materializes FileContent varbinary bytes
			var selectQuery = baseQuery
				.OrderByDescending(d => d.CreatedAt)
				.Select(d => new
				{
					d.Id,
					d.FileName,
					d.FileSize,
					d.ContentType,
					d.PageCount,
					Status = d.Status.ToString(),
					d.ErrorMessage,
					d.CreatedAt,
					d.UpdatedAt,
					d.ProcessedAt
				});

			if (page.HasValue || pageSize.HasValue)
			{
				int p = Math.Max(1, page ?? 1);
				int ps = Math.Clamp(pageSize ?? 20, 1, 100);

				var totalCount = await baseQuery.CountAsync(cancellationToken);
				var items = await selectQuery
					.Skip((p - 1) * ps)
					.Take(ps)
					.ToListAsync(cancellationToken);

				return Ok(new
				{
					page = p,
					pageSize = ps,
					totalCount,
					totalPages = (int)Math.Ceiling((double)totalCount / ps),
					documents = items
				});
			}

			var documents = await selectQuery.ToListAsync(cancellationToken);
			return Ok(documents);
		}


		[HttpGet("{id:guid}")]
		public async Task<IActionResult> GetDocumentById(
			Guid id,
			CancellationToken cancellationToken)
		{
			var userId = GetCurrentUserId();
			if (string.IsNullOrWhiteSpace(userId))
			{
				return Unauthorized(new { message = "User identity not found in token." });
			}

			// Metadata projection – never loads FileContent
			var document = await _dbContext.Documents
				.AsNoTracking()
				.Where(d => d.Id == id && d.UserId == userId)
				.Select(d => new
				{
					d.Id,
					d.FileName,
					d.FileSize,
					d.ContentType,
					d.PageCount,
					Status = d.Status.ToString(),
					d.ErrorMessage,
					d.CreatedAt,
					d.UpdatedAt,
					d.ProcessedAt
				})
				.FirstOrDefaultAsync(cancellationToken);

			if (document is null)
			{
				return NotFound(new
				{
					message = "Document not found."
				});
			}

			return Ok(document);
		}

		/// <summary>
		/// Authorized PDF download endpoint. Loads FileContent only for authorized user requests.
		/// </summary>
		[HttpGet("{id:guid}/download")]
		public async Task<IActionResult> Download(
			Guid id,
			CancellationToken cancellationToken)
		{
			var userId = GetCurrentUserId();
			if (string.IsNullOrWhiteSpace(userId))
			{
				return Unauthorized(new { message = "User identity not found in token." });
			}

			var docInfo = await _dbContext.Documents
				.AsNoTracking()
				.Where(d => d.Id == id && d.UserId == userId)
				.Select(d => new
				{
					d.FileName,
					d.ContentType,
					d.FileContent
				})
				.FirstOrDefaultAsync(cancellationToken);

			if (docInfo is null)
			{
				return NotFound(new { message = "Document not found." });
			}

			return File(docInfo.FileContent, docInfo.ContentType ?? "application/pdf", docInfo.FileName);
		}


		[HttpDelete("{id:guid}")]
		public async Task<IActionResult> DeleteDocument(
			Guid id,
			CancellationToken cancellationToken)
		{
			var userId = GetCurrentUserId();
			if (string.IsNullOrWhiteSpace(userId))
			{
				return Unauthorized(new { message = "User identity not found in token." });
			}

			// Verify ownership with AsNoTracking (never materializes FileContent bytes)
			var exists = await _dbContext.Documents
				.AsNoTracking()
				.AnyAsync(d => d.Id == id && d.UserId == userId, cancellationToken);

			if (!exists)
			{
				return NotFound(new
				{
					message = "Document not found."
				});
			}

			// Execute targeted key-based delete without pulling large binary FileContent into EF Core memory
			var stub = new AiKnowledgeAssistant.Domains.Document { Id = id };
			_dbContext.Documents.Attach(stub);
			_dbContext.Documents.Remove(stub);

			await _dbContext.SaveChangesAsync(cancellationToken);

			return Ok(new
			{
				message = "Document deleted successfully.",
				id = id
			});
		}


		// POST: api/documents/{id}/retry
		[HttpPost("{id:guid}/retry")]
		public async Task<IActionResult> RetryProcessing(
			Guid id,
			CancellationToken cancellationToken)
		{
			var userId = GetCurrentUserId();
			if (string.IsNullOrWhiteSpace(userId))
			{
				return Unauthorized(new { message = "User identity not found in token." });
			}

			try
			{
				await _documentService.RetryProcessingAsync(
					id,
					userId,
					cancellationToken);

				return Ok(new
				{
					message = "Document processed successfully.",
					id
				});
			}
			catch (KeyNotFoundException)
			{
				return NotFound(new
				{
					message = "Document not found.",
					id
				});
			}
			catch (InvalidOperationException ex)
			{
				return BadRequest(new
				{
					message = ex.Message,
					id
				});
			}
		}


		// POST: api/documents/{id}/reprocess
		[HttpPost("{id:guid}/reprocess")]
		public async Task<IActionResult> ReprocessDocument(
			Guid id,
			CancellationToken cancellationToken)
		{
			var userId = GetCurrentUserId();
			if (string.IsNullOrWhiteSpace(userId))
			{
				return Unauthorized(new { message = "User identity not found in token." });
			}

			try
			{
				await _documentService.ReprocessAsync(
					id,
					userId,
					cancellationToken);

				return Ok(new
				{
					message = "Document reprocessed successfully.",
					id
				});
			}
			catch (KeyNotFoundException)
			{
				return NotFound(new
				{
					message = "Document not found.",
					id
				});
			}
			catch (InvalidOperationException ex)
			{
				return BadRequest(new
				{
					message = ex.Message,
					id
				});
			}
		}

	}
}