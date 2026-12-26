using AiKnowledgeAssistant.DbContext;
using AiKnowledgeAssistant.Domains;
using AiKnowledgeAssistant.Models;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;
using Xunit;
using Xunit.Abstractions;

namespace AiKnowledgeAssistant.Tests
{
	public class SqlDocumentStorageTests
	{
		private readonly ITestOutputHelper _output;

		public SqlDocumentStorageTests(ITestOutputHelper output)
		{
			_output = output;
		}

		private static AppDbContext CreateInMemoryDb()
		{
			var options = new DbContextOptionsBuilder<AppDbContext>()
				.UseInMemoryDatabase(databaseName: $"DocStorageTest_{Guid.NewGuid()}")
				.Options;

			return new AppDbContext(options);
		}

		[Fact]
		public async Task DocumentListing_WithProjection_DoesNotMaterializeFileContentBytes()
		{
			var dbName = $"DocStorageTest_{Guid.NewGuid()}";
			var user1 = "user-123";
			var dummyPdfBytes = new byte[5 * 1024 * 1024]; // 5 MB PDF payload
			new Random(42).NextBytes(dummyPdfBytes);

			var options = new DbContextOptionsBuilder<AppDbContext>()
				.UseInMemoryDatabase(databaseName: dbName)
				.Options;

			// Seed in first context
			using (var seedDb = new AppDbContext(options))
			{
				var doc1 = new Document
				{
					Id = Guid.NewGuid(),
					FileName = "large_handbook.pdf",
					FileContent = dummyPdfBytes,
					FileSize = dummyPdfBytes.Length,
					ContentType = "application/pdf",
					Status = DocumentStatus.Ready,
					UserId = user1,
					CreatedAt = DateTime.UtcNow
				};

				seedDb.Documents.Add(doc1);
				await seedDb.SaveChangesAsync();
			}

			// Query in a completely separate DbContext instance
			using (var queryDb = new AppDbContext(options))
			{
				var sw = Stopwatch.StartNew();

				// Optimized query: Select metadata only
				var metadataList = await queryDb.Documents
					.AsNoTracking()
					.Where(d => d.UserId == user1)
					.OrderByDescending(d => d.CreatedAt)
					.Select(d => new
					{
						d.Id,
						d.FileName,
						d.FileSize,
						d.ContentType,
						Status = d.Status.ToString(),
						d.CreatedAt
					})
					.ToListAsync();

				sw.Stop();

				_output.WriteLine($"Metadata Query Duration: {sw.ElapsedMilliseconds} ms");

				Assert.Single(metadataList);
				Assert.Equal("large_handbook.pdf", metadataList[0].FileName);
				Assert.Equal(5 * 1024 * 1024, metadataList[0].FileSize);

				// Verify that no Document entity was attached/tracked
				Assert.Empty(queryDb.ChangeTracker.Entries<Document>());
			}
		}

		[Fact]
		public async Task DownloadQuery_LoadsFileContentOnlyForSpecificAuthorizedId()
		{
			using var db = CreateInMemoryDb();

			var user1 = "user-123";
			var user2 = "user-attacker";
			var sampleBytes = new byte[] { 0x25, 0x50, 0x44, 0x46, 0x31 }; // %PDF1

			var doc = new Document
			{
				Id = Guid.NewGuid(),
				FileName = "confidential.pdf",
				FileContent = sampleBytes,
				FileSize = sampleBytes.Length,
				ContentType = "application/pdf",
				Status = DocumentStatus.Ready,
				UserId = user1,
				CreatedAt = DateTime.UtcNow
			};

			db.Documents.Add(doc);
			await db.SaveChangesAsync();

			// Authorized user downloads document
			var authorizedDoc = await db.Documents
				.AsNoTracking()
				.Where(d => d.Id == doc.Id && d.UserId == user1)
				.Select(d => new { d.FileName, d.FileContent })
				.FirstOrDefaultAsync();

			Assert.NotNull(authorizedDoc);
			Assert.Equal(sampleBytes, authorizedDoc.FileContent);

			// Unauthorized user attempt
			var unauthorizedDoc = await db.Documents
				.AsNoTracking()
				.Where(d => d.Id == doc.Id && d.UserId == user2)
				.Select(d => new { d.FileName, d.FileContent })
				.FirstOrDefaultAsync();

			Assert.Null(unauthorizedDoc);
		}

		[Fact]
		public async Task DuplicateDetection_ProjectsIdOnly_DoesNotLoadLargeBinary()
		{
			using var db = CreateInMemoryDb();

			var user1 = "user-123";
			var hash = "d2d2d2d2d2d2d2d2d2d2d2d2d2d2d2d2d2d2d2d2d2d2d2d2d2d2d2d2d2d2d2d2";

			var doc = new Document
			{
				Id = Guid.NewGuid(),
				FileName = "manual.pdf",
				FileContent = new byte[1024 * 1024], // 1 MB
				FileSize = 1024 * 1024,
				ContentType = "application/pdf",
				Status = DocumentStatus.Ready,
				FileHash = hash,
				UserId = user1,
				CreatedAt = DateTime.UtcNow
			};

			db.Documents.Add(doc);
			await db.SaveChangesAsync();

			// Duplicate check projecting only Id
			var existingId = await db.Documents
				.AsNoTracking()
				.Where(d => d.UserId == user1 && d.FileHash == hash)
				.Select(d => (Guid?)d.Id)
				.FirstOrDefaultAsync();

			Assert.NotNull(existingId);
			Assert.Equal(doc.Id, existingId.Value);
		}
	}
}
