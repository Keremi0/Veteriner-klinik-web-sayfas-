using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace webproglamlamaproje.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddRandevuModule : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Randevular",
                columns: table => new
                {
                    RandevuId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EvcilHayvanId = table.Column<int>(type: "int", nullable: false),
                    VeterinerId = table.Column<int>(type: "int", nullable: false),
                    KlinikId = table.Column<int>(type: "int", nullable: false),
                    HizmetId = table.Column<int>(type: "int", nullable: false),
                    HizmetAdi = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    BaslangicTarihi = table.Column<DateTime>(type: "datetime2", nullable: false),
                    BitisTarihi = table.Column<DateTime>(type: "datetime2", nullable: false),
                    SureDakika = table.Column<int>(type: "int", nullable: false),
                    Ucret = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Durum = table.Column<int>(type: "int", nullable: false),
                    Aciklama = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    MuayeneNotu = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    IslemNedeni = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    KayitTarihi = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DurumDegisiklikTarihi = table.Column<DateTime>(type: "datetime2", nullable: true),
                    TamamlanmaTarihi = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Randevular", x => x.RandevuId);
                    table.CheckConstraint("CK_Randevu_Durum", "[Durum] IN (0, 1, 2, 3, 4)");
                    table.CheckConstraint("CK_Randevu_MuayeneNotu", "[MuayeneNotu] IS NULL OR [Durum] = 4");
                    table.CheckConstraint("CK_Randevu_Sure", "[SureDakika] BETWEEN 1 AND 1440");
                    table.CheckConstraint("CK_Randevu_SureUyumu", "DATEADD(MINUTE, [SureDakika], [BaslangicTarihi]) = [BitisTarihi]");
                    table.CheckConstraint("CK_Randevu_Tamamlanma", "([Durum] = 4 AND [TamamlanmaTarihi] IS NOT NULL) OR ([Durum] <> 4 AND [TamamlanmaTarihi] IS NULL)");
                    table.CheckConstraint("CK_Randevu_Tarih", "[BitisTarihi] > [BaslangicTarihi]");
                    table.CheckConstraint("CK_Randevu_Ucret", "[Ucret] >= 0");
                    table.ForeignKey(
                        name: "FK_Randevular_EvcilHayvanlar_EvcilHayvanId",
                        column: x => x.EvcilHayvanId,
                        principalTable: "EvcilHayvanlar",
                        principalColumn: "EvcilHayvanId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Randevular_Hizmetler_HizmetId",
                        column: x => x.HizmetId,
                        principalTable: "Hizmetler",
                        principalColumn: "HizmetId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Randevular_Klinikler_KlinikId",
                        column: x => x.KlinikId,
                        principalTable: "Klinikler",
                        principalColumn: "KlinikId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Randevular_Veterinerler_VeterinerId",
                        column: x => x.VeterinerId,
                        principalTable: "Veterinerler",
                        principalColumn: "VeterinerId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Randevular_Durum_BaslangicTarihi",
                table: "Randevular",
                columns: new[] { "Durum", "BaslangicTarihi" });

            migrationBuilder.CreateIndex(
                name: "IX_Randevular_EvcilHayvanId_BaslangicTarihi_BitisTarihi",
                table: "Randevular",
                columns: new[] { "EvcilHayvanId", "BaslangicTarihi", "BitisTarihi" });

            migrationBuilder.CreateIndex(
                name: "IX_Randevular_HizmetId",
                table: "Randevular",
                column: "HizmetId");

            migrationBuilder.CreateIndex(
                name: "IX_Randevular_KlinikId",
                table: "Randevular",
                column: "KlinikId");

            migrationBuilder.CreateIndex(
                name: "IX_Randevular_VeterinerId_BaslangicTarihi_BitisTarihi",
                table: "Randevular",
                columns: new[] { "VeterinerId", "BaslangicTarihi", "BitisTarihi" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Randevular");
        }
    }
}
