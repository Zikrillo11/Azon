
using Azon.BLL.Interfaces;
using Azon.Shared.DTOs.PrayerTimeDTOs;
using Azon.Shared.Responses;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Azon.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PrayerTimesController : ControllerBase
{
    private readonly IPrayerTimeService _prayerTimeService;

    public PrayerTimesController(IPrayerTimeService prayerTimeService)
    {
        _prayerTimeService = prayerTimeService;
    }

    [HttpGet("{id:long}")]
    [AllowAnonymous]
    public async Task<IActionResult> GetById(long id)
    {
        var result = await _prayerTimeService.GetByIdAsync(id);

        if (result is null)
            return NotFound(ApiResponse<object>.Fail(
                "Namoz vaqti topilmadi."));

        return Ok(ApiResponse<object>.Ok(
            result, "Namoz vaqti muvaffaqiyatli olindi."));
    }

    [HttpGet("city/{cityId:long}/date/{date}")]
    [AllowAnonymous]
    public async Task<IActionResult> GetByCityAndDate(
        long cityId,
        DateOnly date)
    {
        var result = await _prayerTimeService
            .GetByCityAndDateAsync(cityId, date);

        if (result is null)
            return NotFound(ApiResponse<object>.Fail(
                "Namoz vaqtlari topilmadi."));

        return Ok(ApiResponse<object>.Ok(
            result, "Namoz vaqtlari muvaffaqiyatli olindi."));
    }

    [HttpGet("city/{cityId:long}")]
    [AllowAnonymous]
    public async Task<IActionResult> GetByCityId(long cityId)
    {
        var result = await _prayerTimeService.GetByCityIdAsync(cityId);

        return Ok(ApiResponse<object>.Ok(
            result, "Shahar namoz vaqtlari muvaffaqiyatli olindi."));
    }

    [HttpGet("city/{cityId:long}/next")]
    [AllowAnonymous]
    public async Task<IActionResult> GetNextPrayer(long cityId)
    {
        var result = await _prayerTimeService.GetNextPrayerAsync(cityId);

        if (result is null)
            return NotFound(ApiResponse<object>.Fail(
                "Keyingi namozni aniqlash uchun ma'lumot topilmadi."));

        return Ok(ApiResponse<object>.Ok(
            result, "Keyingi namoz vaqti muvaffaqiyatli olindi."));
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create(
        [FromBody] PrayerTimeForCreateDto dto)
    {
        var result = await _prayerTimeService.CreateAsync(dto);

        return CreatedAtAction(
            nameof(GetById),
            new { id = result.Id },
            ApiResponse<object>.Ok(
                result, "Namoz vaqti muvaffaqiyatli yaratildi."));
    }

    [HttpPut]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Update(
        [FromBody] PrayerTimeForUpdateDto dto)
    {
        var result = await _prayerTimeService.UpdateAsync(dto);

        if (result is null)
            return NotFound(ApiResponse<object>.Fail(
                "Yangilanadigan namoz vaqti topilmadi."));

        return Ok(ApiResponse<object>.Ok(
            result, "Namoz vaqti muvaffaqiyatli yangilandi."));
    }

    [HttpDelete("{id:long}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(long id)
    {
        var deleted = await _prayerTimeService.DeleteAsync(id);

        if (!deleted)
            return NotFound(ApiResponse<object>.Fail(
                "O'chiriladigan namoz vaqti topilmadi."));

        return Ok(ApiResponse<object>.Ok(
            true, "Namoz vaqti muvaffaqiyatli o'chirildi."));
    }
}
