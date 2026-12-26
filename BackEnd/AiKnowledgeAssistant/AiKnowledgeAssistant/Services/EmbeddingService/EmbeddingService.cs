using RagKit;

namespace AiKnowledgeAssistant.Services.EmbeddingService
{
	public sealed class BgeM3EmbeddingService : IEmbeddingService
	{
		private readonly IEmbedder _embedder;

		public BgeM3EmbeddingService(IEmbedder embedder)
		{
			_embedder = embedder;
		}

		public async Task<float[]> GenerateAsync(
			string text,
			CancellationToken cancellationToken = default)
		{
			if (string.IsNullOrWhiteSpace(text))
			{
				throw new ArgumentException(
					"Text cannot be empty.",
					nameof(text));
			}

			var embedding = await _embedder.EmbedAsync(
				text,
				cancellationToken);

			if (embedding.Length != 1024)
			{
				throw new InvalidOperationException(
					$"Expected BGE-M3 embedding dimension 1024, " +
					$"but received {embedding.Length}.");
			}

			return embedding;
		}

		public async Task<float[][]> GenerateBatchAsync(
			IReadOnlyList<string> texts,
			CancellationToken cancellationToken = default)
		{
			if (texts.Count == 0)
			{
				return Array.Empty<float[]>();
			}

			return await Task.WhenAll(
				texts.Select(t => GenerateAsync(t, cancellationToken)));
		}
	}
}