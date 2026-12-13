using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace webproglamlamaproje.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddAsiTakipIliskisi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "OncekiAsiKaydiId",
                table: "AsiKayitlari",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_AsiKayitlari_OncekiAsiKaydiId",
                table: "AsiKayitlari",
                column: "OncekiAsiKaydiId",
                unique: true,
                filter: "[OncekiAsiKaydiId] IS NOT NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_AsiKayitlari_AsiKayitlari_OncekiAsiKaydiId",
                table: "AsiKayitlari",
                column: "OncekiAsiKaydiId",
                principalTable: "AsiKayitlari",
                principalColumn: "AsiKaydiId",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AsiKayitlari_AsiKayitlari_OncekiAsiKaydiId",
                table: "AsiKayitlari");

            migrationBuilder.DropIndex(
                name: "IX_AsiKayitlari_OncekiAsiKaydiId",
                table: "AsiKayitlari");

            migrationBuilder.DropColumn(
                name: "OncekiAsiKaydiId",
                table: "AsiKayitlari");
        }
    }
}
