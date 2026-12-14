using AcademicApi.Models;
using Microsoft.EntityFrameworkCore;

namespace AcademicApi.Data
{
    public class AcademicDbContext : DbContext
    {
        public AcademicDbContext(DbContextOptions<AcademicDbContext> options)
            : base(options)
        {
        }

        public DbSet<Dosen> Dosen { get; set; }

        public DbSet<Mahasiswa> Mahasiswa { get; set; }

        public DbSet<JadwalKonsultasi> JadwalKonsultasi { get; set; }

        public DbSet<Konsultasi> Konsultasi { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Dosen>()
                .HasIndex(d => d.Nidn)
                .IsUnique();

            modelBuilder.Entity<Mahasiswa>()
                .HasIndex(m => m.Nim)
                .IsUnique();

            modelBuilder.Entity<Mahasiswa>()
                .HasOne(m => m.Dosen)
                .WithMany(d => d.Mahasiswa)
                .HasForeignKey(m => m.DosenId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<JadwalKonsultasi>()
                .HasOne(j => j.Dosen)
                .WithMany(d => d.JadwalKonsultasi)
                .HasForeignKey(j => j.DosenId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<JadwalKonsultasi>()
                .HasIndex(j => new { j.DosenId, j.Tanggal });

            modelBuilder.Entity<JadwalKonsultasi>()
                .HasIndex(j => j.Tanggal);

            modelBuilder.Entity<Konsultasi>()
                .HasOne(k => k.JadwalKonsultasi)
                .WithOne(j => j.Konsultasi)
                .HasForeignKey<Konsultasi>(k => k.JadwalKonsultasiId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Konsultasi>()
                .HasOne(k => k.Mahasiswa)
                .WithMany(m => m.Konsultasi)
                .HasForeignKey(k => k.MahasiswaId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Konsultasi>()
                .HasIndex(k => new { k.MahasiswaId, k.JadwalKonsultasiId })
                .IsUnique();

            modelBuilder.Entity<Konsultasi>()
                .HasIndex(k => k.JadwalKonsultasiId)
                .IsUnique()
                .HasFilter("\"StatusKonsultasi\" IN ('Diajukan', 'Disetujui', 'Selesai')");
        }
    }
}
