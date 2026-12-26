using AiKnowledgeAssistant.Services.VectorSearchService.DTOs;
using Microsoft.AspNetCore.Mvc;

namespace AiKnowledgeAssistant.Models
{
	public sealed class ChatMessage
	{
		public Guid Id { get; set; } = Guid.NewGuid();

		public Guid ConversationId { get; set; }

		public string Role { get; set; } = string.Empty;

		public string Content { get; set; } = string.Empty;

		public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

		public Conversation Conversation { get; set; } = null!;
	}

	public sealed class RagPreparationResult
	{
		public Conversation Conversation { get; set; } = null!;
		public List<RetrievedChunk> RelevantChunks { get; set; } = new();
		public ActionResult? ErrorResult { get; set; }
	}
}
