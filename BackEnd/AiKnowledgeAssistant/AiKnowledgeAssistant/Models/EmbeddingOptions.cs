namespace AiKnowledgeAssistant.Models
{

	public class EmbeddingResponse
	{
		public string Model { get; set; } = string.Empty;

		public List<float[]> Embeddings { get; set; } = new();
	}


	public sealed class EmbeddingTestRequest
	{
		public string Text { get; set; } = string.Empty;
	}

}
