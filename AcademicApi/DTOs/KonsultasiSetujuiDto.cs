using System.ComponentModel.DataAnnotations;

namespace AcademicApi.DTOs;

public class KonsultasiSetujuiDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Dosen wajib dipilih.")]
    public int DosenId { get; set; }
}
