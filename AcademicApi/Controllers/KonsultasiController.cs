using AcademicApi.DTOs;
using AcademicApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace AcademicApi.Controllers;

[ApiController]
[Route("api/konsultasi")]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
public class KonsultasiController : ControllerBase
{
    private readonly IKonsultasiService _konsultasiService;

    public KonsultasiController(IKonsultasiService konsultasiService)
    {
        _konsultasiService = konsultasiService;
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(KonsultasiDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetByIdAsync(int id)
    {
        var result = await _konsultasiService.GetByIdAsync(id);
        return result.Success ? Ok(result.Data) : Error(result.StatusCode, result.Message!);
    }

    [HttpGet("/api/mahasiswa/{mahasiswaId:int}/konsultasi")]
    [ProducesResponseType(typeof(IEnumerable<KonsultasiDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetByMahasiswaAsync(int mahasiswaId)
    {
        var result = await _konsultasiService.GetByMahasiswaAsync(mahasiswaId);
        return result.Success ? Ok(result.Data) : Error(result.StatusCode, result.Message!);
    }

    [HttpGet("/api/dosen/{dosenId:int}/konsultasi")]
    [ProducesResponseType(typeof(IEnumerable<KonsultasiDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetByDosenAsync(int dosenId)
    {
        var result = await _konsultasiService.GetByDosenAsync(dosenId);
        return result.Success ? Ok(result.Data) : Error(result.StatusCode, result.Message!);
    }

    [HttpPost]
    [ProducesResponseType(typeof(KonsultasiDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateAsync(KonsultasiCreateDto dto)
    {
        var result = await _konsultasiService.CreateAsync(dto);
        if (!result.Success)
        {
            return Error(result.StatusCode, result.Message!);
        }

        return Created($"/api/konsultasi/{result.Data!.KonsultasiId}", result.Data);
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateAsync(int id, KonsultasiUpdateDto dto)
    {
        var result = await _konsultasiService.UpdateAsync(id, dto);
        return result.Success ? NoContent() : Error(result.StatusCode, result.Message!);
    }

    [HttpPut("{id:int}/setujui")]
    [ProducesResponseType(typeof(KonsultasiDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> SetujuiAsync(int id, KonsultasiSetujuiDto dto)
    {
        var result = await _konsultasiService.SetujuiAsync(id, dto);
        return result.Success ? Ok(result.Data) : Error(result.StatusCode, result.Message!);
    }

    [HttpPut("{id:int}/tolak")]
    [ProducesResponseType(typeof(KonsultasiDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> TolakAsync(int id, KonsultasiTolakDto dto)
    {
        var result = await _konsultasiService.TolakAsync(id, dto);
        return result.Success ? Ok(result.Data) : Error(result.StatusCode, result.Message!);
    }

    [HttpPut("{id:int}/selesaikan")]
    [ProducesResponseType(typeof(KonsultasiDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> SelesaikanAsync(int id, KonsultasiSelesaikanDto dto)
    {
        var result = await _konsultasiService.SelesaikanAsync(id, dto);
        return result.Success ? Ok(result.Data) : Error(result.StatusCode, result.Message!);
    }

    [HttpPut("{id:int}/batalkan")]
    [ProducesResponseType(typeof(KonsultasiDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> BatalkanAsync(int id, KonsultasiBatalkanDto dto)
    {
        var result = await _konsultasiService.BatalkanAsync(id, dto);
        return result.Success ? Ok(result.Data) : Error(result.StatusCode, result.Message!);
    }

    [HttpPost("{id:int}/check-in")]
    [ProducesResponseType(typeof(KonsultasiDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CheckInAsync(int id, KonsultasiCheckInDto dto)
    {
        var result = await _konsultasiService.CheckInAsync(id, dto);
        return result.Success ? Ok(result.Data) : Error(result.StatusCode, result.Message!);
    }

    private IActionResult Error(int statusCode, string message)
    {
        return StatusCode(statusCode, new { message });
    }
}
