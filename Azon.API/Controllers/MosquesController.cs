
using Azon.BLL.Interfaces;
using Azon.Shared.DTOs.MosqueDTOs;
using Azon.Shared.Responses;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Azon.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class MosquesController : ControllerBase
{
    private readonly IMosqueService _mosqueService;

    public MosquesController(IMosqueService mosqueService)
    {
        _mosqueService = mosqueService;
    }

    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var mosques = await _mosqueService.GetAllAsync();

        return Ok(ApiResponse<object>.Ok(
            mosques,
            "Masjidlar muvaffaqiyatli olindi."));
    }

    [AllowAnonymous]
    [HttpGet("{id:long}")]
    public async Task<IActionResult> GetById(long id)
    {
        var mosque = await _mosqueService.GetByIdAsync(id);

        if (mosque is null)
            return NotFound(ApiResponse<object>.Fail(
                "Masjid topilmadi."));

        return Ok(ApiResponse<object>.Ok(
            mosque,
            "Masjid muvaffaqiyatli olindi."));
    }

    [AllowAnonymous]
    [HttpGet("city/{cityId:long}")]
    public async Task<IActionResult> GetByCityId(long cityId)
    {
        var mosques = await _mosqueService.GetByCityIdAsync(cityId);

        return Ok(ApiResponse<object>.Ok(
            mosques,
            "Shahar masjidlari muvaffaqiyatli olindi."));
    }

    [Authorize(Roles = "Admin")]
    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] MosqueForCreateDto dto)
    {
        var mosque = await _mosqueService.CreateAsync(dto);

        return StatusCode(
            StatusCodes.Status201Created,
            ApiResponse<object>.Ok(
                mosque,
                "Masjid muvaffaqiyatli yaratildi."));
    }

    [Authorize(Roles = "Admin")]
    [HttpPut]
    public async Task<IActionResult> Update(
        [FromBody] MosqueForUpdateDto dto)
    {
        var mosque = await _mosqueService.UpdateAsync(dto);

        if (mosque is null)
            return NotFound(ApiResponse<object>.Fail(
                "Yangilanadigan masjid topilmadi."));

        return Ok(ApiResponse<object>.Ok(
            mosque,
            "Masjid muvaffaqiyatli yangilandi."));
    }

    [Authorize(Roles = "Admin")]
    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Delete(long id)
    {
        var deleted = await _mosqueService.DeleteAsync(id);

        if (!deleted)
            return NotFound(ApiResponse<object>.Fail(
                "O'chiriladigan masjid topilmadi."));

        return Ok(ApiResponse<object>.Ok(
            true,
            "Masjid muvaffaqiyatli o'chirildi."));
    }
}
