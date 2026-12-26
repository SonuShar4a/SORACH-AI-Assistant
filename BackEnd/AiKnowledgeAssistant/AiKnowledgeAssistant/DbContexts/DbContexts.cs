using AiKnowledgeAssistant.Domains;
using AiKnowledgeAssistant.Models;
using Microsoft.EntityFrameworkCore;
using EFDbContext = Microsoft.EntityFrameworkCore.DbContext;

namespace AiKnowledgeAssistant.DbContext;

/// <summary>
/// Application DbContext containing only the actively used tables:
/// AspNetUsers, Documents, DocumentChunks, Conversations, and ChatMessages.
/// </summary>
public class AppDbContext : EFDbContext
{
	public AppDbContext(
		DbContextOptions<AppDbContext> options)
		: base(options)
	{
	}

	public DbSet<AppUser> Users => Set<AppUser>();
	public DbSet<Document> Documents => Set<Document>();
	public DbSet<Conversation> Conversations => Set<Conversation>();

	public DbSet<ChatMessage> ChatMessages => Set<ChatMessage>();
	public DbSet<DocumentChunk> DocumentChunks => Set<DocumentChunk>();

	protected override void OnModelCreating(ModelBuilder modelBuilder)
	{
		base.OnModelCreating(modelBuilder);

		modelBuilder.ApplyConfigurationsFromAssembly(
			typeof(AppDbContext).Assembly);

		modelBuilder.Entity<AppUser>(entity =>
		{
			entity.ToTable("AspNetUsers");
			entity.HasKey(x => x.Id);
			entity.HasIndex(x => x.NormalizedUserName).IsUnique();
			entity.HasIndex(x => x.NormalizedEmail);
			entity.Property(x => x.PasswordResetTokenHash)
				.HasMaxLength(64);
			entity.Property(x => x.ConcurrencyStamp)
				.IsConcurrencyToken();
		});


		modelBuilder.Entity<Conversation>(entity =>
		{
			entity.HasKey(x => x.Id);

			entity.Property(x => x.Title)
				.HasMaxLength(200);

			entity.Property(x => x.UserId)
				.HasMaxLength(450);

			entity.Property(x => x.CreatedAt).IsRequired();
			entity.Property(x => x.UpdatedAt).IsRequired();

			entity.HasOne(x => x.User)
				.WithMany()
				.HasForeignKey(x => x.UserId)
				.OnDelete(DeleteBehavior.Cascade);

			entity.HasIndex(x => new { x.UserId, x.UpdatedAt });
		});


		modelBuilder.Entity<ChatMessage>(entity =>
		{
			entity.HasKey(x => x.Id);

			entity.Property(x => x.Role)
				.HasMaxLength(20)
				.IsRequired();

			entity.Property(x => x.Content)
				.IsRequired();

			entity.Property(x => x.CreatedAt).IsRequired();

			entity.HasOne(x => x.Conversation)
				.WithMany(x => x.Messages)
				.HasForeignKey(x => x.ConversationId)
				.OnDelete(DeleteBehavior.Cascade);

			entity.HasIndex(x => new { x.ConversationId, x.CreatedAt });
		});

		// Global UTC value converter for all DateTime / DateTime? properties
		foreach (var entityType in modelBuilder.Model.GetEntityTypes())
		{
			foreach (var property in entityType.GetProperties())
			{
				if (property.ClrType == typeof(DateTime))
				{
					property.SetValueConverter(new Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter<DateTime, DateTime>(
						v => v.Kind == DateTimeKind.Utc ? v : DateTime.SpecifyKind(v, DateTimeKind.Utc),
						v => DateTime.SpecifyKind(v, DateTimeKind.Utc)));
				}
				else if (property.ClrType == typeof(DateTime?))
				{
					property.SetValueConverter(new Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter<DateTime?, DateTime?>(
						v => !v.HasValue ? v : (v.Value.Kind == DateTimeKind.Utc ? v : DateTime.SpecifyKind(v.Value, DateTimeKind.Utc)),
						v => !v.HasValue ? v : DateTime.SpecifyKind(v.Value, DateTimeKind.Utc)));
				}
			}
		}
	}

}