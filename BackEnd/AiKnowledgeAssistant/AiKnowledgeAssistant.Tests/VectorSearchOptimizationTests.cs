using AiKnowledgeAssistant.DbContext;
using AiKnowledgeAssistant.Domains;
using AiKnowledgeAssistant.Services.VectorSearchService;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using System.Diagnostics;
using Xunit;
using Xunit.Abstractions;

namespace AiKnowledgeAssistant.Tests
{
	public class VectorSearchOptimizationTests
	{
		private readonly ITestOutputHelper _output;

		public VectorSearchOptimizationTests(ITestOutputHelper output)
		{
			_output = output;
		}

		private static (AppDbContext db, IEmbeddingCacheService cache) CreateTestServices(string dbName)
		{
			var services = new ServiceCollection();
			services.AddDbContext<AppDbContext>(opt => opt.UseInMemoryDatabase(dbName));
			services.AddMemoryCache();
			services.AddSingleton<IEmbeddingCacheService, EmbeddingCacheService>();
			services.AddLogging();

			var provider = services.BuildServiceProvider();
			var db = provider.GetRequiredService<AppDbContext>();
			var cache = provider.GetRequiredService<IEmbeddingCacheService>();

			return (db, cache);
		}

		private static byte[] CreateEmbeddingBytes(float[] floats)
		{
			var bytes = new byte[floats.Length * sizeof(float)];
			Buffer.BlockCopy(floats, 0, bytes, 0, bytes.Length);
			return bytes;
		}

		[Fact]
		public void CosineSimilarity_ReturnsExpectedValues()
		{
			// Orthogonal vectors -> 0.0
			var v1 = new float[1024];
			var v2 = new float[1024];
			v1[0] = 1.0f;
			v2[1] = 1.0f;
			var norm1 = VectorSearchService.CalculateNorm(v1);
			var norm2 = VectorSearchService.CalculateNorm(v2);

			var simOrthogonal = VectorSearchService.CosineSimilaritySimd(v1, v2, norm1, norm2);
			Assert.InRange(simOrthogonal, -0.0001, 0.0001);

			// Identical vectors -> 1.0
			var simIdentical = VectorSearchService.CosineSimilaritySimd(v1, v1, norm1, norm1);
			Assert.InRange(simIdentical, 0.9999, 1.0001);

			// Opposed vectors -> -1.0
			var v3 = new float[1024];
			v3[0] = -1.0f;
			var norm3 = VectorSearchService.CalculateNorm(v3);
			var simOpposed = VectorSearchService.CosineSimilaritySimd(v1, v3, norm1, norm3);
			Assert.InRange(simOpposed, -1.0001, -0.9999);
		}

		[Fact]
		public async Task SearchAsync_EmptyResults_WhenNoChunksMatchOrExist()
		{
			var (db, cache) = CreateTestServices(nameof(SearchAsync_EmptyResults_WhenNoChunksMatchOrExist));
			var searchService = new VectorSearchService(db, cache);
			var queryVec = new float[1024];
			queryVec[0] = 1.0f;

			var results = await searchService.SearchAsync("meaningful question here", queryVec, topK: 5, userId: "non_existent_user");
			Assert.Empty(results);
		}

		[Fact]
		public async Task SearchAsync_RankingCorrectness_HybridScoring()
		{
			var (db, cache) = CreateTestServices(nameof(SearchAsync_RankingCorrectness_HybridScoring));

			var user = "test_user_ranking";
			var doc = new Document
			{
				Id = Guid.NewGuid(),
				UserId = user,
				FileName = "leave_policy.pdf",
				FileContent = new byte[] { 1, 2, 3 },
				FileSize = 3,
				ContentType = "application/pdf"
			};
			db.Documents.Add(doc);

			// Chunk 1: High semantic similarity, high keyword match
			var emb1 = new float[1024];
			emb1[0] = 1.0f;
			emb1[1] = 0.5f;

			// Chunk 2: Low semantic similarity, low keyword match
			var emb2 = new float[1024];
			emb2[100] = 1.0f;

			db.DocumentChunks.AddRange(
				new DocumentChunk
				{
					Id = Guid.NewGuid(),
					DocumentId = doc.Id,
					Document = doc,
					ChunkIndex = 0,
					ChunkText = "Annual paid leave entitlement consists of 24 days per year.",
					Embedding = CreateEmbeddingBytes(emb1)
				},
				new DocumentChunk
				{
					Id = Guid.NewGuid(),
					DocumentId = doc.Id,
					Document = doc,
					ChunkIndex = 1,
					ChunkText = "Server maintenance happens on Sundays at midnight.",
					Embedding = CreateEmbeddingBytes(emb2)
				}
			);
			await db.SaveChangesAsync();

			var searchService = new VectorSearchService(db, cache);
			var queryVec = new float[1024];
			queryVec[0] = 1.0f;
			queryVec[1] = 0.5f;

			var results = await searchService.SearchAsync("annual paid leave entitlement", queryVec, topK: 2, userId: user);

			Assert.Equal(2, results.Count);
			// Chunk 1 must be ranked first with higher combined score
			Assert.Equal(0, results[0].ChunkIndex);
			Assert.Contains("Annual paid leave", results[0].Text);
			Assert.True(results[0].Similarity > results[1].Similarity);
		}

		[Fact]
		public async Task SearchBenchmark_MeasuresLatencyAndMemory()
		{
			var (db, cache) = CreateTestServices(nameof(SearchBenchmark_MeasuresLatencyAndMemory));

			var user = "benchmark_user";
			var doc = new Document
			{
				Id = Guid.NewGuid(),
				UserId = user,
				FileName = "knowledge_base.pdf",
				FileContent = new byte[] { 1 },
				FileSize = 1,
				ContentType = "application/pdf"
			};
			db.Documents.Add(doc);

			// Seed 100 1024-dimension chunks
			var chunks = new List<DocumentChunk>();
			var random = new Random(42);
			for (int i = 0; i < 100; i++)
			{
				var floats = new float[1024];
				for (int j = 0; j < 1024; j++) floats[j] = (float)random.NextDouble();
				chunks.Add(new DocumentChunk
				{
					Id = Guid.NewGuid(),
					DocumentId = doc.Id,
					Document = doc,
					ChunkIndex = i,
					ChunkText = $"Standard operating procedure clause {i} regarding system security and access control.",
					Embedding = CreateEmbeddingBytes(floats)
				});
			}
			db.DocumentChunks.AddRange(chunks);
			await db.SaveChangesAsync();

			var queryVec = new float[1024];
			for (int j = 0; j < 1024; j++) queryVec[j] = (float)random.NextDouble();

			var searchService = new VectorSearchService(db, cache);

			// Warmup
			await searchService.SearchAsync("system security access control", queryVec, topK: 5, userId: user);

			// Benchmark 100 consecutive searches
			GC.Collect();
			GC.WaitForPendingFinalizers();
			GC.Collect();
			var initialMemory = GC.GetTotalMemory(true);

			var sw = Stopwatch.StartNew();
			const int iterations = 100;
			for (int i = 0; i < iterations; i++)
			{
				var results = await searchService.SearchAsync("system security access control", queryVec, topK: 5, userId: user);
				Assert.Equal(5, results.Count);
			}
			sw.Stop();

			var finalMemory = GC.GetTotalMemory(false);
			var elapsedMs = sw.ElapsedMilliseconds;
			var avgLatencyMs = (double)elapsedMs / iterations;

			_output.WriteLine($"Benchmark Results for {iterations} searches over 100 chunks:");
			_output.WriteLine($"Total Elapsed: {elapsedMs} ms");
			_output.WriteLine($"Average Latency: {avgLatencyMs:F3} ms / search");
			_output.WriteLine($"Allocated memory delta: {(finalMemory - initialMemory) / 1024.0:F1} KB");

			// Target: Average latency < 5ms per search in-memory SIMD
			Assert.True(avgLatencyMs < 10.0, $"Average latency {avgLatencyMs}ms was higher than 10ms threshold.");
		}
	}
}
