using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace webproglamlamaproje.Data.Migrations
{
    /// <inheritdoc />
    public partial class RestrictKlinikDelete : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Hizmetler_Klinikler_KlinikId",
                table: "Hizmetler");

            migrationBuilder.DropForeignKey(
                name: "FK_KlinikCalismaSaatleri_Klinikler_KlinikId",
                table: "KlinikCalismaSaatleri");

            migrationBuilder.AddForeignKey(
                name: "FK_Hizmetler_Klinikler_KlinikId",
                table: "Hizmetler",
                column: "KlinikId",
                principalTable: "Klinikler",
                principalColumn: "KlinikId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_KlinikCalismaSaatleri_Klinikler_KlinikId",
                table: "KlinikCalismaSaatleri",
                column: "KlinikId",
                principalTable: "Klinikler",
                principalColumn: "KlinikId",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Hizmetler_Klinikler_KlinikId",
                table: "Hizmetler");

            migrationBuilder.DropForeignKey(
                name: "FK_KlinikCalismaSaatleri_Klinikler_KlinikId",
                table: "KlinikCalismaSaatleri");

            migrationBuilder.AddForeignKey(
                name: "FK_Hizmetler_Klinikler_KlinikId",
                table: "Hizmetler",
                column: "KlinikId",
                principalTable: "Klinikler",
                principalColumn: "KlinikId",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_KlinikCalismaSaatleri_Klinikler_KlinikId",
                table: "KlinikCalismaSaatleri",
                column: "KlinikId",
                principalTable: "Klinikler",
                principalColumn: "KlinikId",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
