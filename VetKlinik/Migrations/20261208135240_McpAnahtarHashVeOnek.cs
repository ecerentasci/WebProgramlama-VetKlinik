using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VetKlinik.Migrations
{
    /// <inheritdoc />
    public partial class McpAnahtarHashVeOnek : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Onek",
                table: "McpErisimAnahtarlari",
                type: "TEXT",
                maxLength: 12,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "IX_McpErisimAnahtarlari_Hash",
                table: "McpErisimAnahtarlari",
                column: "Hash",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_McpErisimAnahtarlari_Hash",
                table: "McpErisimAnahtarlari");

            migrationBuilder.DropColumn(
                name: "Onek",
                table: "McpErisimAnahtarlari");
        }
    }
}
