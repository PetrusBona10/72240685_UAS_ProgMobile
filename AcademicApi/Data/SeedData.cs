using AcademicApi.Constants;
using AcademicApi.Models;
using AcademicApi.Services;

namespace AcademicApi.Data
{
    public static class SeedData
    {
        public static void Initialize(AcademicDbContext db)
        {
            if (!db.Dosen.Any() && !db.Mahasiswa.Any())
            {
                var daftarDosen = new List<Dosen>
                {
                    new Dosen
                    {
                        Nidn = "0512345678",
                        NamaDosen = "Dr. Budi Santoso, M.Kom.",
                        Email = "budi.santoso@ukdw.ac.id",
                        Prodi = "Informatika",
                    },
                    new Dosen
                    {
                        Nidn = "0623456789",
                        NamaDosen = "Rina Wijaya, S.Kom., M.Cs.",
                        Email = "rina.wijaya@ukdw.ac.id",
                        Prodi = "Sistem Informasi",
                    },
                    new Dosen
                    {
                        Nidn = "0734567890",
                        NamaDosen = "Agus Prasetyo, S.T., M.T.",
                        Email = "agus.prasetyo@ukdw.ac.id",
                        Prodi = "Teknik Informatika",
                    },
                };

                db.Dosen.AddRange(daftarDosen);
                db.SaveChanges();

                var daftarMahasiswa = new List<Mahasiswa>
                {
                    new Mahasiswa
                    {
                        Nim = "71210001",
                        NamaMahasiswa = "Andi Saputra",
                        Email = "andi.saputra@student.ukdw.ac.id",
                        Angkatan = 2021,
                        DosenId = daftarDosen[0].DosenId,
                    },
                    new Mahasiswa
                    {
                        Nim = "71210002",
                        NamaMahasiswa = "Siti Nurhaliza",
                        Email = "siti.nurhaliza@student.ukdw.ac.id",
                        Angkatan = 2021,
                        DosenId = daftarDosen[0].DosenId,
                    },
                    new Mahasiswa
                    {
                        Nim = "71220015",
                        NamaMahasiswa = "Rizky Pratama",
                        Email = "rizky.pratama@student.ukdw.ac.id",
                        Angkatan = 2022,
                        DosenId = daftarDosen[1].DosenId,
                    },
                    new Mahasiswa
                    {
                        Nim = "71230022",
                        NamaMahasiswa = "Maria Natalia",
                        Email = "maria.natalia@student.ukdw.ac.id",
                        Angkatan = 2023,
                        DosenId = daftarDosen[2].DosenId,
                    },
                    new Mahasiswa
                    {
                        Nim = "71240008",
                        NamaMahasiswa = "Fajar Nugroho",
                        Email = "fajar.nugroho@student.ukdw.ac.id",
                        Angkatan = 2024,
                        DosenId = daftarDosen[1].DosenId,
                    },
                };

                db.Mahasiswa.AddRange(daftarMahasiswa);
                db.SaveChanges();
            }

            if (db.JadwalKonsultasi.Any())
            {
                return;
            }

            var dosen = db.Dosen.OrderBy(item => item.DosenId).ToList();
            var mahasiswa = db.Mahasiswa.OrderBy(item => item.MahasiswaId).ToList();
            if (dosen.Count == 0 || mahasiswa.Count == 0)
            {
                return;
            }

            var hariIni = DateOnly.FromDateTime(AppTime.Now);
            var jadwal = new List<JadwalKonsultasi>();
            for (var index = 0; index < dosen.Count; index++)
            {
                var dosenItem = dosen[index];
                jadwal.Add(new JadwalKonsultasi
                {
                    DosenId = dosenItem.DosenId,
                    Tanggal = hariIni.AddDays(2 + index),
                    JamMulai = new TimeOnly(9, 0),
                    JamSelesai = new TimeOnly(10, 0),
                    Metode = MetodeKonsultasi.TatapMuka,
                    Lokasi = "Ruang Dosen",
                    Keterangan = "Konsultasi tatap muka",
                    StatusJadwal = StatusJadwal.Tersedia,
                });
                jadwal.Add(new JadwalKonsultasi
                {
                    DosenId = dosenItem.DosenId,
                    Tanggal = hariIni.AddDays(4 + index),
                    JamMulai = new TimeOnly(13, 0),
                    JamSelesai = new TimeOnly(14, 0),
                    Metode = MetodeKonsultasi.Online,
                    Lokasi = "Tautan dikirim setelah disetujui",
                    Keterangan = "Konsultasi daring",
                    StatusJadwal = StatusJadwal.Tersedia,
                });
            }

            var jadwalDiajukan = new JadwalKonsultasi
            {
                DosenId = mahasiswa[0].DosenId,
                Tanggal = hariIni.AddDays(-3),
                JamMulai = new TimeOnly(9, 0),
                JamSelesai = new TimeOnly(10, 0),
                Metode = MetodeKonsultasi.TatapMuka,
                Lokasi = "Ruang Dosen",
                StatusJadwal = StatusJadwal.Dipesan,
            };
            var jadwalDisetujui = new JadwalKonsultasi
            {
                DosenId = mahasiswa[Math.Min(1, mahasiswa.Count - 1)].DosenId,
                Tanggal = hariIni.AddDays(-2),
                JamMulai = new TimeOnly(10, 0),
                JamSelesai = new TimeOnly(11, 0),
                Metode = MetodeKonsultasi.TatapMuka,
                Lokasi = "Ruang Dosen",
                StatusJadwal = StatusJadwal.Dipesan,
            };
            var jadwalSelesai = new JadwalKonsultasi
            {
                DosenId = mahasiswa[Math.Min(2, mahasiswa.Count - 1)].DosenId,
                Tanggal = hariIni.AddDays(-1),
                JamMulai = new TimeOnly(11, 0),
                JamSelesai = new TimeOnly(12, 0),
                Metode = MetodeKonsultasi.TatapMuka,
                Lokasi = "Ruang Dosen",
                StatusJadwal = StatusJadwal.Dipesan,
            };
            jadwal.AddRange([jadwalDiajukan, jadwalDisetujui, jadwalSelesai]);
            db.JadwalKonsultasi.AddRange(jadwal);
            db.SaveChanges();

            var waktuCheckInWib = jadwalSelesai.Tanggal.ToDateTime(jadwalSelesai.JamMulai.AddMinutes(5));
            db.Konsultasi.AddRange(
                new Konsultasi
                {
                    JadwalKonsultasiId = jadwalDiajukan.JadwalKonsultasiId,
                    MahasiswaId = mahasiswa[0].MahasiswaId,
                    Topik = "Rencana penelitian",
                    Deskripsi = "Membahas ruang lingkup penelitian.",
                    TanggalPengajuan = AppTime.Now,
                    StatusKonsultasi = StatusKonsultasi.Diajukan,
                },
                new Konsultasi
                {
                    JadwalKonsultasiId = jadwalDisetujui.JadwalKonsultasiId,
                    MahasiswaId = mahasiswa[Math.Min(1, mahasiswa.Count - 1)].MahasiswaId,
                    Topik = "Metodologi penelitian",
                    Deskripsi = "Konsultasi metodologi.",
                    TanggalPengajuan = AppTime.Now,
                    StatusKonsultasi = StatusKonsultasi.Disetujui,
                },
                new Konsultasi
                {
                    JadwalKonsultasiId = jadwalSelesai.JadwalKonsultasiId,
                    MahasiswaId = mahasiswa[Math.Min(2, mahasiswa.Count - 1)].MahasiswaId,
                    Topik = "Evaluasi hasil",
                    Deskripsi = "Meninjau hasil penelitian.",
                    TanggalPengajuan = AppTime.Now,
                    StatusKonsultasi = StatusKonsultasi.Selesai,
                    CatatanDosen = "Perbaiki analisis dan lanjutkan penulisan.",
                    WaktuCheckIn = DateTime.SpecifyKind(waktuCheckInWib.AddHours(-7), DateTimeKind.Utc),
                    LatitudeCheckIn = -7.797068,
                    LongitudeCheckIn = 110.370529,
                    AkurasiLokasi = 12.5,
                });
            db.SaveChanges();
        }
    }
}
