# Aturan Kerja Proyek UAS

## Konteks
- Proyek ini adalah kelanjutan proyek UTS untuk **Sistem Perwalian Akademik Mobile**.
- Gunakan solution yang sudah ada, `AcademicSystem.slnx`, yang berisi `AcademicApi` dan `AcademicHybridApp`. Jangan membuat proyek baru.
- Frontend dilarang mengakses database secara langsung. Semua data harus diakses melalui REST API.
- Pertahankan migration lama; jangan menghapus atau menulis ulang migration yang sudah ada.

## Konvensi UTS
- Backend menggunakan `Data/DAL`, `DTOs`, dan `Controllers` dengan route `api/...`. Aturan bisnis berada di `Services`.
- Frontend menggunakan `Models` dan `Services`. Untuk setiap entitas, gunakan `I<X>Service` dan `<X>Service` dengan `HttpClient`; kembalikan `ServiceResult` dan tangani exception tanpa melemparkannya kembali.
- Tempatkan logika komponen Razor inline di blok `@code`.
- Akhiri nama method asynchronous dengan `Async`.
- Gunakan field `private readonly` dengan awalan underscore, misalnya `_service`.
- Pertahankan desain **Kampus Senja**. Jangan memakai CDN.

## Aturan UAS
- Status konsultasi: `Diajukan`, `Disetujui`, `Ditolak`, `Selesai`, `Dibatalkan`.
- Transisi yang diizinkan: `Diajukan` ke `Disetujui`, `Ditolak`, atau `Dibatalkan`; `Disetujui` ke `Selesai` atau `Dibatalkan`.
- `Selesai`, `Ditolak`, dan `Dibatalkan` adalah status final.
- Status jadwal: `Tersedia`, `Dipesan`, `Dibatalkan`.
- Semua perbandingan waktu menggunakan WIB (UTC+7).
- Gunakan HTTP `400` untuk validasi, `404` untuk data yang tidak ditemukan, `403` untuk pelanggaran kepemilikan (mahasiswa memilih jadwal dosen lain atau dosen memproses mahasiswa yang bukan bimbingannya), dan `409` untuk konflik atau transisi status tidak valid.
- Semua error API harus berupa JSON dengan bentuk `{ "message": "..." }`.
- Validasi wajib dilakukan di backend.

## Aturan offline
- Status offline ditentukan oleh hasil pemanggilan API, bukan hanya status `Connectivity` perangkat.
- Data lokal tidak pernah menggantikan server sebagai sumber kebenaran.
- Aksi yang membutuhkan data terbaru harus dinonaktifkan saat offline.
- Hanya draft pengajuan konsultasi dan pending check-in yang boleh disinkronkan.
- Item dengan `SyncStatus` `Synced` tidak pernah dikirim ulang.
- Semua akses SQLite lokal hanya melalui satu kelas `Services/Local/LocalDatabase`.

## Alur Kerja
- Setelah setiap langkah perubahan, build API, Windows, dan Android:
  - `dotnet build AcademicApi/AcademicApi.csproj`
  - `dotnet build AcademicHybridApp/AcademicHybridApp.csproj -f net10.0-windows10.0.19041.0`
  - `dotnet build AcademicHybridApp/AcademicHybridApp.csproj -f net10.0-android`
- Jaga skenario UTS `T01` sampai `T09` agar tetap berfungsi.
- Buat commit dengan pesan yang jelas dan sesuai perubahan.
- Jangan commit file `.db`, direktori `bin` atau `obj`, folder `_reference`, maupun secret.

## Repo Referensi
- Jika konvensi repo referensi `PizzaMobileApp` bertentangan dengan requirement proyek ini, requirement proyek ini yang berlaku.
- Jangan menyentuh folder `_reference`.
