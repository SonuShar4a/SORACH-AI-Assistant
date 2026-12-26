using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AiKnowledgeAssistant.Migrations
{
    /// <inheritdoc />
    public partial class ImproveChunkPageMetadata : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "PageNumber",
                table: "DocumentChunks",
                newName: "StartPageNumber");

            migrationBuilder.AddColumn<string>(
                name: "ChunkHash",
                table: "DocumentChunks",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "EndPageNumber",
                table: "DocumentChunks",
                type: "int",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ChunkHash",
                table: "DocumentChunks");

            migrationBuilder.DropColumn(
                name: "EndPageNumber",
                table: "DocumentChunks");

            migrationBuilder.RenameColumn(
                name: "StartPageNumber",
                table: "DocumentChunks",
                newName: "PageNumber");
        }
    }
}
