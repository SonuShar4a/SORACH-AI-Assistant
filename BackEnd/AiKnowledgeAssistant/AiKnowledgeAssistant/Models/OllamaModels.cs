using System.Text.Json.Serialization;

namespace AiKnowledgeAssistant.Models
{
	public sealed class OllamaChatRequest
	{
		public string Model { get; set; } = string.Empty;

		public List<OllamaChatMessage> Messages { get; set; } = new();

		public bool Stream { get; set; }

		[JsonPropertyName("keep_alive")]
		public object? KeepAlive { get; set; }

		public OllamaOptions? Options { get; set; }
	}

	public sealed class OllamaChatMessage
	{
		public string Role { get; set; } = string.Empty;

		public string Content { get; set; } = string.Empty;
	}

	public sealed class OllamaOptions
	{
		public double Temperature { get; set; }

		public int NumPredict { get; set; }

		public int NumCtx { get; set; } = 4096;

		public int NumThread { get; set; } = 12;

		public double RepeatPenalty { get; set; } = 1.15;
	}

	public sealed class OllamaChatResponse
	{
		public string? Model { get; set; }

		public OllamaChatMessage? Message { get; set; }

		public bool Done { get; set; }
	}

	public sealed class OllamaStreamChatChunk
	{
		public OllamaChatMessage? Message { get; set; }

		public bool Done { get; set; }
	}
}
