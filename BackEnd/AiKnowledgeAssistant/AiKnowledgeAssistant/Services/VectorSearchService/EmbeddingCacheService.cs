using AiKnowledgeAssistant.DbContext;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using System.Text.RegularExpressions;

namespace AiKnowledgeAssistant.Services.VectorSearchService
{
	public sealed class EmbeddingCacheService : IEmbeddingCacheService
	{
		private readonly IServiceProvider _serviceProvider;
		private readonly IMemoryCache _cache;
		private readonly ILogger<EmbeddingCacheService> _logger;

		public EmbeddingCacheService(
			IServiceProvider serviceProvider,
			IMemoryCache cache,
			ILogger<EmbeddingCacheService> logger)
		{
			_serviceProvider = serviceProvider;
			_cache = cache;
			_logger = logger;
		}

		public async Task<IReadOnlyList<CachedChunkVector>> GetUserVectorsAsync(string? userId, CancellationToken cancellationToken = default)
		{
			var cacheKey = $"embedding_vectors_user_{userId ?? "global"}";

			if (_cache.TryGetValue(cacheKey, out IReadOnlyList<CachedChunkVector>? cached) && cached != null)
			{
				return cached;
			}

			using var scope = _serviceProvider.CreateScope();
			var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

			var query = db.DocumentChunks
				.AsNoTracking()
				.Where(x => x.VectorData != null);

			if (!string.IsNullOrWhiteSpace(userId))
			{
				query = query.Where(x => x.Document.UserId == userId);
			}

			// Project only required fields – never load PDF Document.FileContent bytes
			var rawChunks = await query
				.Select(x => new
				{
					x.Id,
					x.DocumentId,
					UserId = x.Document.UserId,
					x.ChunkIndex,
					x.StartPageNumber,
					x.EndPageNumber,
					x.SectionTitle,
					x.ChunkText,
					x.VectorData
				})
				.ToListAsync(cancellationToken);

			var resultList = new List<CachedChunkVector>(rawChunks.Count);

			foreach (var chunk in rawChunks)
			{
				if (string.IsNullOrWhiteSpace(chunk.VectorData))
					continue;

				var floatArray = ParseVector(chunk.VectorData);
				if (floatArray == null || floatArray.Length != 1024)
					continue;

				var norm = CalculateNorm(floatArray);
				var terms = ExtractTerms(chunk.ChunkText);

				resultList.Add(new CachedChunkVector
				{
					Id = chunk.Id,
					DocumentId = chunk.DocumentId,
					UserId = chunk.UserId,
					ChunkIndex = chunk.ChunkIndex,
					StartPageNumber = chunk.StartPageNumber,
					EndPageNumber = chunk.EndPageNumber,
					SectionTitle = chunk.SectionTitle,
					ChunkText = chunk.ChunkText,
					Embedding = floatArray,
					Norm = norm,
					CachedTerms = terms
				});
			}

			var cacheOptions = new MemoryCacheEntryOptions
			{
				// Keep active chunks in cache for 30 minutes; slide by 10 minutes on access
				SlidingExpiration = TimeSpan.FromMinutes(10),
				AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(30)
			};

			_cache.Set(cacheKey, (IReadOnlyList<CachedChunkVector>)resultList, cacheOptions);
			_logger.LogInformation("Cached {Count} chunk vectors for user {UserId}", resultList.Count, userId ?? "global");

			return resultList;
		}

		public void InvalidateUser(string? userId)
		{
			var cacheKey = $"embedding_vectors_user_{userId ?? "global"}";
			_cache.Remove(cacheKey);
			_logger.LogInformation("Invalidated chunk vectors cache for user {UserId}", userId ?? "global");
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

		private static double CalculateNorm(float[] vector)
		{
			double sum = 0;
			for (var i = 0; i < vector.Length; i++)
			{
				sum += (double)vector[i] * vector[i];
			}
			return Math.Sqrt(sum);
		}

		public static HashSet<string> ExtractTerms(string text)
		{
			var stopWords = StopWordsHolder.StopWords;
			var words = Regex.Matches(text.ToLowerInvariant(), @"[\p{L}\p{N}]+")
				.Select(x => x.Value)
				.Where(x => x.Length >= 3 && !stopWords.Contains(x));

			var terms = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			foreach (var w in words)
			{
				terms.Add(w);
				var stem = Stem(w);
				if (!string.Equals(stem, w, StringComparison.OrdinalIgnoreCase))
				{
					terms.Add(stem);
				}
			}

			return terms;
		}

		private static string Stem(string word)
		{
			if (string.IsNullOrWhiteSpace(word) || word.Length <= 3) return word;
			if (word.EndsWith("ies", StringComparison.OrdinalIgnoreCase) && word.Length > 4)
				return word.Substring(0, word.Length - 3) + "y";
			if (word.EndsWith("es", StringComparison.OrdinalIgnoreCase) && word.Length > 3)
				return word.Substring(0, word.Length - 2);
			if (word.EndsWith("s", StringComparison.OrdinalIgnoreCase) && !word.EndsWith("ss", StringComparison.OrdinalIgnoreCase) && word.Length > 3)
				return word.Substring(0, word.Length - 1);
			if (word.EndsWith("ing", StringComparison.OrdinalIgnoreCase) && word.Length > 5)
				return word.Substring(0, word.Length - 3);
			if (word.EndsWith("ed", StringComparison.OrdinalIgnoreCase) && word.Length > 4)
				return word.Substring(0, word.Length - 2);
			return word;
		}

		private static class StopWordsHolder
		{
			public static readonly HashSet<string> StopWords = new(StringComparer.OrdinalIgnoreCase)
			{
				"what", "is", "the", "a", "an", "of", "for", "to", "and", "or",
				"in", "on", "with", "can", "are", "how", "much", "does", "do",
				"i", "we", "you", "it", "this", "that"
			};
		}
	}
}
