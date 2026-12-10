using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace webproglamlamaproje.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddAsiTakipModule : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AsiKayitlari",
                columns: table => new
                {
                    AsiKaydiId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AsiAdi = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    UygulamaTarihi = table.Column<DateOnly>(type: "date", nullable: false),
                    SonrakiAsiTarihi = table.Column<DateOnly>(type: "date", nullable: true),
                    Aciklama = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    KayitTarihi = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EvcilHayvanId = table.Column<int>(type: "int", nullable: false),
                    VeterinerId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AsiKayitlari", x => x.AsiKaydiId);
                    table.ForeignKey(
                        name: "FK_AsiKayitlari_EvcilHayvanlar_EvcilHayvanId",
                        column: x => x.EvcilHayvanId,
                        principalTable: "EvcilHayvanlar",
                        principalColumn: "EvcilHayvanId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AsiKayitlari_Veterinerler_VeterinerId",
                        column: x => x.VeterinerId,
                        principalTable: "Veterinerler",
                        principalColumn: "VeterinerId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AsiKayitlari_EvcilHayvanId_UygulamaTarihi",
                table: "AsiKayitlari",
                columns: new[] { "EvcilHayvanId", "UygulamaTarihi" });

            migrationBuilder.CreateIndex(
                name: "IX_AsiKayitlari_SonrakiAsiTarihi",
                table: "AsiKayitlari",
                column: "SonrakiAsiTarihi");

            migrationBuilder.CreateIndex(
                name: "IX_AsiKayitlari_VeterinerId",
                table: "AsiKayitlari",
                column: "VeterinerId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AsiKayitlari");
        }
    }
}
