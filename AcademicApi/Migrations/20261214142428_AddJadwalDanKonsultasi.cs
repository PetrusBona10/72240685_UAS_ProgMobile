using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AcademicApi.Migrations
{
    /// <inheritdoc />
    public partial class AddJadwalDanKonsultasi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "JadwalKonsultasi",
                columns: table => new
                {
                    JadwalKonsultasiId = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    DosenId = table.Column<int>(type: "INTEGER", nullable: false),
                    Tanggal = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    JamMulai = table.Column<TimeOnly>(type: "TEXT", nullable: false),
                    JamSelesai = table.Column<TimeOnly>(type: "TEXT", nullable: false),
                    Metode = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    Lokasi = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    Keterangan = table.Column<string>(type: "TEXT", maxLength: 300, nullable: true),
                    StatusJadwal = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_JadwalKonsultasi", x => x.JadwalKonsultasiId);
                    table.ForeignKey(
                        name: "FK_JadwalKonsultasi_Dosen_DosenId",
                        column: x => x.DosenId,
                        principalTable: "Dosen",
                        principalColumn: "DosenId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Konsultasi",
                columns: table => new
                {
                    KonsultasiId = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    JadwalKonsultasiId = table.Column<int>(type: "INTEGER", nullable: false),
                    MahasiswaId = table.Column<int>(type: "INTEGER", nullable: false),
                    Topik = table.Column<string>(type: "TEXT", maxLength: 150, nullable: false),
                    Deskripsi = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: false),
                    TanggalPengajuan = table.Column<DateTime>(type: "TEXT", nullable: false),
                    StatusKonsultasi = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    AlasanPenolakan = table.Column<string>(type: "TEXT", nullable: true),
                    CatatanDosen = table.Column<string>(type: "TEXT", nullable: true),
                    WaktuCheckIn = table.Column<DateTime>(type: "TEXT", nullable: true),
                    LatitudeCheckIn = table.Column<double>(type: "REAL", nullable: true),
                    LongitudeCheckIn = table.Column<double>(type: "REAL", nullable: true),
                    AkurasiLokasi = table.Column<double>(type: "REAL", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Konsultasi", x => x.KonsultasiId);
                    table.ForeignKey(
                        name: "FK_Konsultasi_JadwalKonsultasi_JadwalKonsultasiId",
                        column: x => x.JadwalKonsultasiId,
                        principalTable: "JadwalKonsultasi",
                        principalColumn: "JadwalKonsultasiId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Konsultasi_Mahasiswa_MahasiswaId",
                        column: x => x.MahasiswaId,
                        principalTable: "Mahasiswa",
                        principalColumn: "MahasiswaId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_JadwalKonsultasi_DosenId_Tanggal",
                table: "JadwalKonsultasi",
                columns: new[] { "DosenId", "Tanggal" });

            migrationBuilder.CreateIndex(
                name: "IX_JadwalKonsultasi_Tanggal",
                table: "JadwalKonsultasi",
                column: "Tanggal");

            migrationBuilder.CreateIndex(
                name: "IX_Konsultasi_JadwalKonsultasiId",
                table: "Konsultasi",
                column: "JadwalKonsultasiId",
                unique: true,
                filter: "\"StatusKonsultasi\" IN ('Diajukan', 'Disetujui', 'Selesai')");

            migrationBuilder.CreateIndex(
                name: "IX_Konsultasi_MahasiswaId_JadwalKonsultasiId",
                table: "Konsultasi",
                columns: new[] { "MahasiswaId", "JadwalKonsultasiId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Konsultasi");

            migrationBuilder.DropTable(
                name: "JadwalKonsultasi");
        }
    }
}
