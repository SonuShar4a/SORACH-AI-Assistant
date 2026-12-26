using AiKnowledgeAssistant.Domains;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AiKnowledgeAssistant.DbContext
{

	public class DocumentChunkConfiguration
		: IEntityTypeConfiguration<DocumentChunk>
	{
		public void Configure(
			EntityTypeBuilder<DocumentChunk> builder)
		{
			builder.ToTable("DocumentChunks");

			builder.HasKey(x => x.Id);

			builder.Property(x => x.Id)
				.ValueGeneratedNever();

			builder.Property(x => x.DocumentId)
				.IsRequired();

			builder.Property(x => x.ChunkIndex)
				.IsRequired();

			builder.Property(x => x.StartPageNumber);

			builder.Property(x => x.EndPageNumber);

			builder.Property(x => x.SectionTitle)
				.HasMaxLength(500);

			builder.Property(x => x.ChunkText)
				.HasColumnType("nvarchar(max)");

			builder.Property(x => x.VectorData)
				.HasColumnType("nvarchar(max)");

			builder.Property(x => x.ChunkHash)
				.HasMaxLength(64);

			builder.Property(x => x.TokenCount);

			builder.Property(x => x.CreatedAt)
				.HasColumnType("datetime2")
				.IsRequired();

			builder.HasIndex(x => x.DocumentId)
				.HasDatabaseName("IX_DocumentChunks_DocumentId");

			builder.HasIndex(x =>
				new
				{
					x.DocumentId,
					x.ChunkIndex
				})
				.IsUnique()
			.HasDatabaseName(
				"UX_DocumentChunks_DocumentId_ChunkIndex");
		}
	}
}
