using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace webproglamlamaproje.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddRandevuAsiEntegrasyonu : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "RandevuId",
                table: "AsiKayitlari",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_AsiKayitlari_RandevuId",
                table: "AsiKayitlari",
                column: "RandevuId",
                unique: true,
                filter: "[RandevuId] IS NOT NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_AsiKayitlari_Randevular_RandevuId",
                table: "AsiKayitlari",
                column: "RandevuId",
                principalTable: "Randevular",
                principalColumn: "RandevuId",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AsiKayitlari_Randevular_RandevuId",
                table: "AsiKayitlari");

            migrationBuilder.DropIndex(
                name: "IX_AsiKayitlari_RandevuId",
                table: "AsiKayitlari");

            migrationBuilder.DropColumn(
                name: "RandevuId",
                table: "AsiKayitlari");
        }
    }
}
