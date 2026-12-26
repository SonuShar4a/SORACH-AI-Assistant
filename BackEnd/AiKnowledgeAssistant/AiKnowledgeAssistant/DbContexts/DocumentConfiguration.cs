using AiKnowledgeAssistant.Domains;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AiKnowledgeAssistant.DbContext
{
	public class DocumentConfiguration
	: IEntityTypeConfiguration<Document>
	{
		public void Configure(
			EntityTypeBuilder<Document> builder)
		{
			builder.ToTable("Documents");

			builder.HasKey(x => x.Id);

			builder.Property(x => x.Id)
				.ValueGeneratedNever();

			builder.Property(x => x.FileName)
				.HasMaxLength(500)
				.IsRequired();

			builder.Property(x => x.FileContent)
				.HasColumnType("varbinary(max)")
				.IsRequired();

			builder.Property(x => x.FileSize)
				.IsRequired();

			builder.Property(x => x.ContentType)
				.HasMaxLength(100)
				.IsRequired();

			builder.Property(x => x.PageCount);

			builder.Property(x => x.Status)
				.HasConversion<string>()
				.HasMaxLength(50)
				.IsRequired();

			builder.Property(x => x.ErrorMessage)
				.HasColumnType("nvarchar(max)");

			builder.Property(x => x.FileHash)
				.HasMaxLength(64)
				.IsUnicode(false);

			builder.Property(x => x.CreatedAt)
				.HasColumnType("datetime2")
				.IsRequired();

			builder.Property(x => x.UpdatedAt)
				.HasColumnType("datetime2");

			builder.Property(x => x.ProcessedAt)
				.HasColumnType("datetime2");

			builder.Property(x => x.UserId)
				.HasMaxLength(450);

			builder.HasOne(x => x.User)
				.WithMany()
				.HasForeignKey(x => x.UserId)
				.OnDelete(DeleteBehavior.Cascade);

			builder.HasIndex(x => new { x.UserId, x.FileHash })
				.IsUnique()
				.HasDatabaseName("UX_Documents_UserId_FileHash");

			builder.HasIndex(x => new { x.UserId, x.CreatedAt })
				.HasDatabaseName("IX_Documents_UserId_CreatedAt");

			builder.HasMany(x => x.Chunks)
				.WithOne(x => x.Document)
				.HasForeignKey(x => x.DocumentId)
				.OnDelete(DeleteBehavior.Cascade);
		}
	}
}
