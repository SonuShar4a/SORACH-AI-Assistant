namespace AiKnowledgeAssistant.Models
{
	public class ChunkingOptions
	{
		public int MaxTokens { get; set; } = 700;

		public int OverlapTokens { get; set; } = 100;

		public int MinimumTokens { get; set; } = 50;
	}
}
