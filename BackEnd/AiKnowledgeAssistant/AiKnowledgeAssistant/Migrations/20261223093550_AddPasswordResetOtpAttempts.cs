using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AiKnowledgeAssistant.Migrations
{
    /// <inheritdoc />
    public partial class AddPasswordResetOtpAttempts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "PasswordResetAttempts",
                table: "AspNetUsers",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PasswordResetAttempts",
                table: "AspNetUsers");
        }
    }
}
