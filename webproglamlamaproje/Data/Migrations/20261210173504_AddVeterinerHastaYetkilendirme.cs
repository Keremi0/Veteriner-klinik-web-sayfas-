using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace webproglamlamaproje.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddVeterinerHastaYetkilendirme : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "VeterinerHastalari",
                columns: table => new
                {
                    VeterinerId = table.Column<int>(type: "int", nullable: false),
                    EvcilHayvanId = table.Column<int>(type: "int", nullable: false),
                    YetkiTarihi = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VeterinerHastalari", x => new { x.VeterinerId, x.EvcilHayvanId });
                    table.ForeignKey(
                        name: "FK_VeterinerHastalari_EvcilHayvanlar_EvcilHayvanId",
                        column: x => x.EvcilHayvanId,
                        principalTable: "EvcilHayvanlar",
                        principalColumn: "EvcilHayvanId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_VeterinerHastalari_Veterinerler_VeterinerId",
                        column: x => x.VeterinerId,
                        principalTable: "Veterinerler",
                        principalColumn: "VeterinerId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_VeterinerHastalari_EvcilHayvanId",
                table: "VeterinerHastalari",
                column: "EvcilHayvanId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "VeterinerHastalari");
        }
    }
}
