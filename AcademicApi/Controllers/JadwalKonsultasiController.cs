using AcademicApi.DTOs;
using AcademicApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace AcademicApi.Controllers;

[ApiController]
[Route("api/jadwal-konsultasi")]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
public class JadwalKonsultasiController : ControllerBase
{
    private readonly IJadwalKonsultasiService _jadwalService;

    public JadwalKonsultasiController(IJadwalKonsultasiService jadwalService)
    {
        _jadwalService = jadwalService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<JadwalKonsultasiDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAllAsync()
    {
        var result = await _jadwalService.GetAllAsync();
        return Ok(result.Data);
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(JadwalKonsultasiDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetByIdAsync(int id)
    {
        var result = await _jadwalService.GetByIdAsync(id);
        return result.Success ? Ok(result.Data) : Error(result.StatusCode, result.Message!);
    }

    [HttpGet("/api/dosen/{dosenId:int}/jadwal-konsultasi")]
    [ProducesResponseType(typeof(IEnumerable<JadwalKonsultasiDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetByDosenAsync(int dosenId)
    {
        var result = await _jadwalService.GetByDosenAsync(dosenId);
        return result.Success ? Ok(result.Data) : Error(result.StatusCode, result.Message!);
    }

    [HttpGet("/api/dosen/{dosenId:int}/jadwal-konsultasi/tersedia")]
    [ProducesResponseType(typeof(IEnumerable<JadwalKonsultasiDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetAvailableByDosenAsync(int dosenId)
    {
        var result = await _jadwalService.GetAvailableByDosenAsync(dosenId);
        return result.Success ? Ok(result.Data) : Error(result.StatusCode, result.Message!);
    }

    [HttpPost]
    [ProducesResponseType(typeof(JadwalKonsultasiDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CreateAsync(JadwalKonsultasiCreateDto dto)
    {
        var result = await _jadwalService.CreateAsync(dto);
        if (!result.Success)
        {
            return Error(result.StatusCode, result.Message!);
        }

        return Created(
            $"/api/jadwal-konsultasi/{result.Data!.JadwalKonsultasiId}",
            result.Data);
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateAsync(int id, JadwalKonsultasiUpdateDto dto)
    {
        var result = await _jadwalService.UpdateAsync(id, dto);
        return result.Success ? NoContent() : Error(result.StatusCode, result.Message!);
    }

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DeleteAsync(int id)
    {
        var result = await _jadwalService.DeleteAsync(id);
        return result.Success ? NoContent() : Error(result.StatusCode, result.Message!);
    }

    private IActionResult Error(int statusCode, string message)
    {
        return StatusCode(statusCode, new { message });
    }
}
