using AcademicApi.Constants;
using AcademicApi.Data;
using AcademicApi.DTOs;
using AcademicApi.Models;
using AcademicApi.Services;
using AcademicApi.Tests.Helpers;
using Microsoft.Extensions.Configuration;

namespace AcademicApi.Tests.Services;

public class UasBusinessRuleTests
{
    [Fact]
    public async Task ConsultationTransitionsAllowApprovedThenCompletedAndRejectFinalTransition()
    {
        var (context, connection) = TestDbFactory.CreateContext();
        using (connection)
        using (context)
        {
            var dosen = new Dosen { Nidn = "1000000001", NamaDosen = "Dosen Uji", Email = "dosen@test.local", Prodi = "Informatika" };
            context.Dosen.Add(dosen);
            await context.SaveChangesAsync();
            var mahasiswa = new Mahasiswa { Nim = "70000001", NamaMahasiswa = "Mahasiswa Uji", Email = "mhs@test.local", Angkatan = 2026, DosenId = dosen.DosenId };
            var jadwal = new JadwalKonsultasi
            {
                DosenId = dosen.DosenId,
                Tanggal = DateOnly.FromDateTime(AppTime.Now).AddDays(1),
                JamMulai = new TimeOnly(9, 0),
                JamSelesai = new TimeOnly(10, 0),
                Metode = MetodeKonsultasi.TatapMuka,
                Lokasi = "Ruang Uji",
                StatusJadwal = StatusJadwal.Dipesan,
            };
            context.Mahasiswa.Add(mahasiswa);
            context.JadwalKonsultasi.Add(jadwal);
            await context.SaveChangesAsync();
            var konsultasi = new Konsultasi
            {
                JadwalKonsultasiId = jadwal.JadwalKonsultasiId,
                MahasiswaId = mahasiswa.MahasiswaId,
                Topik = "Topik",
                Deskripsi = "Deskripsi",
                StatusKonsultasi = StatusKonsultasi.Diajukan,
            };
            context.Konsultasi.Add(konsultasi);
            await context.SaveChangesAsync();

            var service = CreateKonsultasiService(context);
            var approved = await service.SetujuiAsync(konsultasi.KonsultasiId, new KonsultasiSetujuiDto { DosenId = dosen.DosenId });
            Assert.True(approved.Success);
            Assert.Equal(StatusKonsultasi.Disetujui, approved.Data!.StatusKonsultasi);

            var completed = await service.SelesaikanAsync(konsultasi.KonsultasiId, new KonsultasiSelesaikanDto
            {
                DosenId = dosen.DosenId,
                CatatanDosen = "Lanjutkan revisi.",
            });
            Assert.True(completed.Success);
            Assert.Equal(StatusKonsultasi.Selesai, completed.Data!.StatusKonsultasi);
            Assert.Equal("Lanjutkan revisi.", completed.Data.CatatanDosen);

            var invalidTransition = await service.SetujuiAsync(konsultasi.KonsultasiId, new KonsultasiSetujuiDto { DosenId = dosen.DosenId });
            Assert.False(invalidTransition.Success);
            Assert.Equal(409, invalidTransition.StatusCode);
        }
    }

    [Fact]
    public async Task ScheduleCreationRejectsEndTimeBeforeStartAndAcceptsFuturePeriod()
    {
        var (context, connection) = TestDbFactory.CreateContext();
        using (connection)
        using (context)
        {
            var dosen = new Dosen { Nidn = "1000000002", NamaDosen = "Dosen Uji", Email = "dosen2@test.local", Prodi = "Informatika" };
            context.Dosen.Add(dosen);
            await context.SaveChangesAsync();
            var service = new JadwalKonsultasiService(new JadwalKonsultasiDAL(context));
            var tanggal = DateOnly.FromDateTime(AppTime.Now).AddDays(2);

            var invalid = await service.CreateAsync(new JadwalKonsultasiCreateDto
            {
                DosenId = dosen.DosenId,
                Tanggal = tanggal,
                JamMulai = new TimeOnly(11, 0),
                JamSelesai = new TimeOnly(10, 0),
                Metode = MetodeKonsultasi.Online,
                Lokasi = "Tautan",
            });
            Assert.False(invalid.Success);
            Assert.Equal(400, invalid.StatusCode);

            var valid = await service.CreateAsync(new JadwalKonsultasiCreateDto
            {
                DosenId = dosen.DosenId,
                Tanggal = tanggal,
                JamMulai = new TimeOnly(9, 0),
                JamSelesai = new TimeOnly(10, 0),
                Metode = MetodeKonsultasi.TatapMuka,
                Lokasi = "Ruang Uji",
            });
            Assert.True(valid.Success);
            Assert.Equal(StatusJadwal.Tersedia, valid.Data!.StatusJadwal);
        }
    }

    private static KonsultasiService CreateKonsultasiService(AcademicDbContext context)
    {
        var configuration = new ConfigurationBuilder().Build();
        return new KonsultasiService(new KonsultasiDAL(context), configuration);
    }
}
