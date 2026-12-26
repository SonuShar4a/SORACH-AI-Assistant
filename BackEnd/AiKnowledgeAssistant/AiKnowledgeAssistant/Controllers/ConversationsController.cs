using AiKnowledgeAssistant.DbContext;
using AiKnowledgeAssistant.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace AiKnowledgeAssistant.Controllers
{
	[ApiController]
	[Route("api/conversations")]
	[Authorize]
	public sealed class ConversationsController : ControllerBase
	{
		private readonly AppDbContext _dbContext;

		public ConversationsController(AppDbContext dbContext)
		{
			_dbContext = dbContext;
		}

		private string? GetCurrentUserId() =>
			User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");

		// GET: api/conversations?page=1&pageSize=20
		[HttpGet]
		public async Task<IActionResult> GetConversations(
			[FromQuery] int page = 1,
			[FromQuery] int pageSize = 20,
			CancellationToken cancellationToken = default)
		{
			var userId = GetCurrentUserId();
			if (string.IsNullOrWhiteSpace(userId))
			{
				return Unauthorized(new { message = "User identity not found in token." });
			}

			page = Math.Max(1, page);
			pageSize = Math.Clamp(pageSize, 1, 100);

			var totalCount = await _dbContext.Conversations
				.AsNoTracking()
				.Where(c => c.UserId == userId)
				.CountAsync(cancellationToken);

			var rawConversations = await _dbContext.Conversations
				.AsNoTracking()
				.Where(c => c.UserId == userId)
				.OrderByDescending(c => c.UpdatedAt)
				.Skip((page - 1) * pageSize)
				.Take(pageSize)
				.Select(c => new
				{
					c.Id,
					c.Title,
					c.CreatedAt,
					c.UpdatedAt,
					MessageCount = c.Messages.Count(),
					FirstUserMessage = c.Messages
						.Where(m => m.Role == "user")
						.OrderBy(m => m.CreatedAt)
						.Select(m => m.Content)
						.FirstOrDefault()
				})
				.ToListAsync(cancellationToken);

			var conversations = rawConversations.Select(c => new
			{
				c.Id,
				Title = !string.IsNullOrWhiteSpace(c.Title)
					? c.Title
					: ConversationTitleHelper.GenerateTitle(c.FirstUserMessage),
				c.CreatedAt,
				c.UpdatedAt,
				c.MessageCount
			});

			return Ok(new
			{
				page,
				pageSize,
				totalCount,
				totalPages = (int)Math.Ceiling((double)totalCount / pageSize),
				conversations
			});
		}


		// GET: api/conversations/{id}/messages
		[HttpGet("{id:guid}/messages")]
		public async Task<IActionResult> GetConversationMessages(
			Guid id,
			CancellationToken cancellationToken)
		{
			var userId = GetCurrentUserId();
			if (string.IsNullOrWhiteSpace(userId))
			{
				return Unauthorized(new { message = "User identity not found in token." });
			}

			var conversation = await _dbContext.Conversations
				.AsNoTracking()
				.FirstOrDefaultAsync(c => c.Id == id && c.UserId == userId, cancellationToken);

			if (conversation is null)
			{
				return NotFound(new
				{
					message = "Conversation not found."
				});
			}

			var messages = await _dbContext.ChatMessages
				.AsNoTracking()
				.Where(m => m.ConversationId == id)
				.OrderBy(m => m.CreatedAt)
				.ThenBy(m => m.Id)
				.Select(m => new
				{
					m.Id,
					m.Role,
					m.Content,
					m.CreatedAt
				})
				.ToListAsync(cancellationToken);

			var firstUserMsg = messages.FirstOrDefault(m => m.Role == "user")?.Content;
			var title = !string.IsNullOrWhiteSpace(conversation.Title)
				? conversation.Title
				: ConversationTitleHelper.GenerateTitle(firstUserMsg);

			return Ok(new
			{
				conversationId = id,
				title,
				messages
			});
		}


		// DELETE: api/conversations/{id}
		[HttpDelete("{id:guid}")]
		public async Task<IActionResult> DeleteConversation(
			Guid id,
			CancellationToken cancellationToken)
		{
			var userId = GetCurrentUserId();
			if (string.IsNullOrWhiteSpace(userId))
			{
				return Unauthorized(new { message = "User identity not found in token." });
			}

			var conversation = await _dbContext.Conversations
				.Include(c => c.Messages)
				.FirstOrDefaultAsync(
					c => c.Id == id && c.UserId == userId,
					cancellationToken);

			if (conversation is null)
			{
				return NotFound(new
				{
					message = "Conversation not found."
				});
			}

			_dbContext.ChatMessages.RemoveRange(conversation.Messages);
			_dbContext.Conversations.Remove(conversation);

			await _dbContext.SaveChangesAsync(cancellationToken);

			return Ok(new
			{
				message = "Conversation deleted successfully.",
				id
			});
		}

	}
}