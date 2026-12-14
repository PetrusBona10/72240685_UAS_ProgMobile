using System.ComponentModel.DataAnnotations;

namespace AcademicApi.DTOs;

public class KonsultasiBatalkanDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Mahasiswa wajib dipilih.")]
    public int MahasiswaId { get; set; }
}
