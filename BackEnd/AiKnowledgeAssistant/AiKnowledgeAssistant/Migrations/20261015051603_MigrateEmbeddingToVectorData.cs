using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AiKnowledgeAssistant.Migrations
{
    /// <inheritdoc />
    public partial class MigrateEmbeddingToVectorData : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
                IF COL_LENGTH('DocumentChunks', 'Embedding') IS NOT NULL
                BEGIN
                    ALTER TABLE DocumentChunks DROP COLUMN Embedding;
                END

                IF COL_LENGTH('DocumentChunks', 'VectorData') IS NULL
                BEGIN
                    ALTER TABLE DocumentChunks ADD VectorData vector(1024) NULL;
                END
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "VectorData",
                table: "DocumentChunks");

            migrationBuilder.AddColumn<byte[]>(
                name: "Embedding",
                table: "DocumentChunks",
                type: "varbinary(max)",
                nullable: true);
        }
    }
}
