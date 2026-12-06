using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VetKlinik.Migrations
{
    /// <inheritdoc />
    public partial class MuayeneNotuAlanAdlari : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Tesisler",
                table: "MuayeneNotlari",
                newName: "Teshis");

            migrationBuilder.RenameColumn(
                name: "ReçeteVeÖneri",
                table: "MuayeneNotlari",
                newName: "ReceteVeOneri");

            migrationBuilder.RenameColumn(
                name: "Bulguveya",
                table: "MuayeneNotlari",
                newName: "Bulgular");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Teshis",
                table: "MuayeneNotlari",
                newName: "Tesisler");

            migrationBuilder.RenameColumn(
                name: "ReceteVeOneri",
                table: "MuayeneNotlari",
                newName: "ReçeteVeÖneri");

            migrationBuilder.RenameColumn(
                name: "Bulgular",
                table: "MuayeneNotlari",
                newName: "Bulguveya");
        }
    }
}
