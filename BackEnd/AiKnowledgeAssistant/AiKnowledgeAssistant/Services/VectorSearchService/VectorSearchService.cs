using AiKnowledgeAssistant.DbContext;
using AiKnowledgeAssistant.Services.VectorSearchService.DTOs;
using Microsoft.EntityFrameworkCore;
using System.Numerics;
using System.Numerics.Tensors;

namespace AiKnowledgeAssistant.Services.VectorSearchService
{
	public sealed class VectorSearchService : IVectorSearchService
	{
		private readonly AppDbContext _db;

		public VectorSearchService(AppDbContext db)
		{
			_db = db;
		}

		public async Task<IReadOnlyList<RetrievedChunk>> SearchAsync(
			string question,
			float[] queryEmbedding,
			int topK = 5,
			string? userId = null,
			string? contextualRetrievalInput = null,
			CancellationToken cancellationToken = default)
		{
			if (string.IsNullOrWhiteSpace(question))
			{
				throw new ArgumentException("Question cannot be empty.", nameof(question));
			}

			if (queryEmbedding is null || queryEmbedding.Length != 1024)
			{
				throw new ArgumentException("Query embedding must contain 1024 values.", nameof(queryEmbedding));
			}

			if (topK <= 0)
			{
				throw new ArgumentOutOfRangeException(nameof(topK), "topK must be greater than zero.");
			}

			// Pre-calculate query magnitude and query terms once
			var queryNorm = CalculateNorm(queryEmbedding);
			if (queryNorm == 0)
			{
				return Array.Empty<RetrievedChunk>();
			}

			// Extract terms strictly from the current question first so the user's primary intent is never starved
			var currentQuestionTerms = EmbeddingCacheService.ExtractTerms(question);

			// If contextual retrieval input was provided, extract additional terms to support follow-up context
			var combinedQueryTerms = new HashSet<string>(currentQuestionTerms, StringComparer.OrdinalIgnoreCase);
			if (!string.IsNullOrWhiteSpace(contextualRetrievalInput))
			{
				var contextTerms = EmbeddingCacheService.ExtractTerms(contextualRetrievalInput);
				foreach (var term in contextTerms)
				{
					combinedQueryTerms.Add(term);
				}
			}

			// Direct database query without holding in-memory server cache
			var baseQuery = _db.DocumentChunks
				.AsNoTracking()
				.Where(x => x.VectorData != null);

			if (!string.IsNullOrWhiteSpace(userId))
			{
				baseQuery = baseQuery.Where(x => x.Document.UserId == userId);
			}

			// Stage 1: Load all vector-indexed chunks for the user (no SQL keyword pre-filter gate)
			// so pure semantic search can match synonyms even when literal query words are absent.
			var rawChunks = await baseQuery
				.Select(x => new ChunkCandidate
				{
					Id = x.Id,
					DocumentId = x.DocumentId,
					ChunkIndex = x.ChunkIndex,
					StartPageNumber = x.StartPageNumber,
					EndPageNumber = x.EndPageNumber,
					SectionTitle = x.SectionTitle,
					ChunkText = x.ChunkText,
					VectorData = x.VectorData
				})
				.ToListAsync(cancellationToken);

			if (rawChunks.Count == 0)
			{
				return Array.Empty<RetrievedChunk>();
			}

			// Stage 2: Score every chunk on both Semantic (cosine similarity) and Keyword branches.
			const double MinSemanticScore = 0.20;
			const int RrfK = 60;

			var scored = new List<ScoredChunk>(rawChunks.Count);

			foreach (var chunk in rawChunks)
			{
				if (string.IsNullOrWhiteSpace(chunk.VectorData))
					continue;

				var chunkEmbedding = ParseVector(chunk.VectorData);
				if (chunkEmbedding == null || chunkEmbedding.Length != 1024)
					continue;

				var chunkNorm = CalculateNorm(chunkEmbedding);
				if (chunkNorm == 0)
					continue;

				var semanticScore = CosineSimilaritySimd(queryEmbedding, chunkEmbedding, queryNorm, chunkNorm);
				var chunkTerms = EmbeddingCacheService.ExtractTerms(chunk.ChunkText);
				var keywordScore = KeywordScoreFast(combinedQueryTerms, chunkTerms);

				// Keep chunks that are relevant either semantically or by keyword match
				if (semanticScore >= MinSemanticScore || keywordScore > 0)
				{
					scored.Add(new ScoredChunk
					{
						ChunkId = chunk.Id,
						DocumentId = chunk.DocumentId,
						ChunkIndex = chunk.ChunkIndex,
						StartPageNumber = chunk.StartPageNumber,
						EndPageNumber = chunk.EndPageNumber,
						SectionTitle = chunk.SectionTitle,
						Text = chunk.ChunkText,
						Similarity = semanticScore,
						KeywordScore = keywordScore,
						CombinedScore = 0
					});
				}
			}

			if (scored.Count == 0)
			{
				return Array.Empty<RetrievedChunk>();
			}

			// Stage 3: Reciprocal Rank Fusion (RRF) combining Semantic rank + Keyword rank
			var semanticRanks = scored
				.Where(x => x.Similarity >= MinSemanticScore)
				.OrderByDescending(x => x.Similarity)
				.Select((x, idx) => (x.ChunkId, Rank: idx + 1))
				.ToDictionary(x => x.ChunkId, x => x.Rank);

			var keywordRanks = scored
				.Where(x => x.KeywordScore > 0)
				.OrderByDescending(x => x.KeywordScore)
				.Select((x, idx) => (x.ChunkId, Rank: idx + 1))
				.ToDictionary(x => x.ChunkId, x => x.Rank);

			var rankedCandidates = scored
				.Select(item =>
				{
					var rrf = 0.0;
					if (semanticRanks.TryGetValue(item.ChunkId, out var sRank))
					{
						rrf += 1.0 / (RrfK + sRank);
					}
					if (keywordRanks.TryGetValue(item.ChunkId, out var kRank))
					{
						rrf += 1.0 / (RrfK + kRank);
					}
					return (Item: item, RrfScore: rrf);
				})
				.OrderByDescending(x => x.RrfScore)
				.ThenByDescending(x => x.Item.Similarity)
				.Take(topK)
				.Select(x => new RetrievedChunk
				{
					ChunkId = x.Item.ChunkId,
					DocumentId = x.Item.DocumentId,
					ChunkIndex = x.Item.ChunkIndex,
					StartPageNumber = x.Item.StartPageNumber,
					EndPageNumber = x.Item.EndPageNumber,
					SectionTitle = x.Item.SectionTitle,
					Text = x.Item.Text,
					Similarity = x.Item.Similarity
				})
				.ToList();

			return rankedCandidates;
		}

		public static double CosineSimilaritySimd(
			ReadOnlySpan<float> vectorA,
			ReadOnlySpan<float> vectorB,
			double magnitudeA,
			double magnitudeB)
		{
			if (vectorA.Length != vectorB.Length || magnitudeA == 0 || magnitudeB == 0)
			{
				return 0;
			}

			// Use hardware-accelerated TensorPrimitives.Dot if available, falling back to Vector<float>
			float dot;
			if (Vector.IsHardwareAccelerated)
			{
				dot = TensorPrimitives.Dot(vectorA, vectorB);
			}
			else
			{
				dot = 0f;
				for (var i = 0; i < vectorA.Length; i++)
				{
					dot += vectorA[i] * vectorB[i];
				}
			}

			return (double)dot / (magnitudeA * magnitudeB);
		}

		public static double CalculateNorm(ReadOnlySpan<float> vector)
		{
			if (Vector.IsHardwareAccelerated)
			{
				var dot = TensorPrimitives.Dot(vector, vector);
				return Math.Sqrt(dot);
			}

			double sum = 0;
			for (var i = 0; i < vector.Length; i++)
			{
				sum += (double)vector[i] * vector[i];
			}
			return Math.Sqrt(sum);
		}

		private static double KeywordScoreFast(
			HashSet<string> queryTerms,
			HashSet<string> documentTerms)
		{
			if (queryTerms.Count == 0)
			{
				return 0;
			}

			var matches = 0;
			foreach (var term in queryTerms)
			{
				if (documentTerms.Contains(term))
				{
					matches++;
				}
			}

			return (double)matches / queryTerms.Count;
		}

		private static float[]? ParseVector(string vectorStr)
		{
			if (string.IsNullOrWhiteSpace(vectorStr)) return null;

			var span = vectorStr.AsSpan().Trim();
			if (span.StartsWith("[") && span.EndsWith("]"))
			{
				span = span.Slice(1, span.Length - 2);
			}

			var parts = span.ToString().Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
			if (parts.Length != 1024) return null;

			var floats = new float[1024];
			for (int i = 0; i < parts.Length; i++)
			{
				if (!float.TryParse(parts[i], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out floats[i]))
				{
					return null;
				}
			}

			return floats;
		}
	}

	internal sealed class ChunkCandidate
	{
		public Guid Id { get; set; }
		public Guid DocumentId { get; set; }
		public int ChunkIndex { get; set; }
		public int? StartPageNumber { get; set; }
		public int? EndPageNumber { get; set; }
		public string? SectionTitle { get; set; }
		public string ChunkText { get; set; } = string.Empty;
		public string? VectorData { get; set; }
	}
}
