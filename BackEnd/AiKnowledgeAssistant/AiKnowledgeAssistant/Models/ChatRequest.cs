namespace AiKnowledgeAssistant.Models
{
	public sealed class ChatRequest
	{
		public string Question { get; set; } = string.Empty;

		public int TopK { get; set; } = 3;

		public Guid? ConversationId { get; set; }
	}
}
