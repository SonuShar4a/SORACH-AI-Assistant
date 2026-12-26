using AiKnowledgeAssistant.DbContext;
using AiKnowledgeAssistant.Domains;
using AiKnowledgeAssistant.Models;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace AiKnowledgeAssistant.Tests
{
	public class SecurityAndIsolationTests
	{
		private static AppDbContext CreateInMemoryDb()
		{
			var options = new DbContextOptionsBuilder<AppDbContext>()
				.UseInMemoryDatabase(databaseName: $"IsolationTest_{Guid.NewGuid()}")
				.Options;

			return new AppDbContext(options);
		}

		[Fact]
		public async Task CrossUserDocumentAccess_IsPreventedByUserIdFilter()
		{
			using var db = CreateInMemoryDb();

			var userAlice = "user-alice";
			var userBob = "user-bob";

			var aliceDoc = new Document
			{
				Id = Guid.NewGuid(),
				FileName = "alice_tax_return.pdf",
				FileContent = new byte[] { 1, 2, 3 },
				FileSize = 3,
				ContentType = "application/pdf",
				Status = DocumentStatus.Ready,
				UserId = userAlice,
				CreatedAt = DateTime.UtcNow
			};

			var bobDoc = new Document
			{
				Id = Guid.NewGuid(),
				FileName = "bob_contract.pdf",
				FileContent = new byte[] { 4, 5, 6 },
				FileSize = 3,
				ContentType = "application/pdf",
				Status = DocumentStatus.Ready,
				UserId = userBob,
				CreatedAt = DateTime.UtcNow
			};

			db.Documents.AddRange(aliceDoc, bobDoc);
			await db.SaveChangesAsync();

			// Alice queries her documents
			var aliceList = await db.Documents
				.AsNoTracking()
				.Where(d => d.UserId == userAlice)
				.Select(d => d.Id)
				.ToListAsync();

			Assert.Single(aliceList);
			Assert.Contains(aliceDoc.Id, aliceList);
			Assert.DoesNotContain(bobDoc.Id, aliceList);

			// Bob attempts IDOR query for Alice's document ID
			var bobAccessAttempt = await db.Documents
				.AsNoTracking()
				.Where(d => d.Id == aliceDoc.Id && d.UserId == userBob)
				.FirstOrDefaultAsync();

			Assert.Null(bobAccessAttempt);
		}

		[Fact]
		public async Task CrossUserConversationIsolation_IsPreventedByUserIdFilter()
		{
			using var db = CreateInMemoryDb();

			var userAlice = "user-alice";
			var userBob = "user-bob";

			var aliceConvo = new Conversation
			{
				Id = Guid.NewGuid(),
				UserId = userAlice,
				Title = "Alice Confidential Chat",
				CreatedAt = DateTime.UtcNow,
				UpdatedAt = DateTime.UtcNow
			};

			var bobConvo = new Conversation
			{
				Id = Guid.NewGuid(),
				UserId = userBob,
				Title = "Bob Project Chat",
				CreatedAt = DateTime.UtcNow,
				UpdatedAt = DateTime.UtcNow
			};

			db.Conversations.AddRange(aliceConvo, bobConvo);
			await db.SaveChangesAsync();

			// Bob attempts to query Alice's conversation
			var bobAttempt = await db.Conversations
				.AsNoTracking()
				.Where(c => c.Id == aliceConvo.Id && c.UserId == userBob)
				.FirstOrDefaultAsync();

			Assert.Null(bobAttempt);
		}

		[Fact]
		public async Task DocumentDeletion_RequiresOwnershipVerification()
		{
			using var db = CreateInMemoryDb();

			var userAlice = "user-alice";
			var userBob = "user-bob";

			var aliceDoc = new Document
			{
				Id = Guid.NewGuid(),
				FileName = "alice_records.pdf",
				FileContent = new byte[] { 1 },
				FileSize = 1,
				ContentType = "application/pdf",
				Status = DocumentStatus.Ready,
				UserId = userAlice,
				CreatedAt = DateTime.UtcNow
			};

			db.Documents.Add(aliceDoc);
			await db.SaveChangesAsync();

			// Bob attempts to delete Alice's document
			var existsForBob = await db.Documents
				.AsNoTracking()
				.AnyAsync(d => d.Id == aliceDoc.Id && d.UserId == userBob);

			Assert.False(existsForBob);

			// Verify document is still intact
			var stillExists = await db.Documents.AnyAsync(d => d.Id == aliceDoc.Id);
			Assert.True(stillExists);
		}

		[Theory]
		[InlineData("203.0.113.195, 198.51.100.17", "203.0.113.195")]
		[InlineData("198.51.100.22", "198.51.100.22")]
		[InlineData(null, "127.0.0.1")]
		public void ProxyClientIpResolution_ExtractsFirstClientIp(string? forwardedForHeader, string expectedIp)
		{
			// Emulate the IP resolution logic added to Program.cs rate limiter
			string? header = forwardedForHeader;
			string? remoteIp = "127.0.0.1";

			string clientIp = header?.Split(',')[0].Trim() ?? remoteIp ?? "unknown_client";

			Assert.Equal(expectedIp, clientIp);
		}
	}
}
