using RagKit;
using RagKit.Onnx;

namespace AiKnowledgeAssistant.Services.EmbeddingService
{
	public class EmbedderFactory
	{
		public static async Task<EmbedderConfig> CreateConfigAsync()
		{
			OnnxEmbedding.Enable();

			return await OnnxEmbedding.UseBgeM3DefaultModelAsync();
		}
	}
}
