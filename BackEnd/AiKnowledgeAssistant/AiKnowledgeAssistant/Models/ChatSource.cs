namespace AiKnowledgeAssistant.Models
{
	public sealed class ChatSource
	{
		public Guid DocumentId { get; set; }

		public string FileName { get; set; } = string.Empty;

		public int? StartPageNumber { get; set; }

		public int? EndPageNumber { get; set; }
 
 		public string? SectionTitle { get; set; }
 
 		public string Text { get; set; } = string.Empty;
 
 		public double Similarity { get; set; }
	}
	public sealed class ChatResponse
	{
		public Guid ConversationId { get; set; }

		public string? Title { get; set; }

		public string Answer { get; set; } = string.Empty;

		public List<ChatSource> Sources { get; set; } = new();
	}

}
