namespace AiKnowledgeAssistant.Models
{
	public sealed class Conversation
	{
		public Guid Id { get; set; } = Guid.NewGuid();

		public string? Title { get; set; }

		public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

		public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

		public string? UserId { get; set; }
		public AppUser? User { get; set; }

		public ICollection<ChatMessage> Messages { get; set; }
			= new List<ChatMessage>();
	}
}
