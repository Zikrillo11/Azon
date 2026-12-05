
using Azon.BLL.Interfaces;
using Azon.Shared.DTOs.PrayerTimeDTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Azon.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PrayerTimesController : ControllerBase
{
    private readonly IPrayerTimeService _prayerTimeService;

    public PrayerTimesController(
        IPrayerTimeService prayerTimeService)
    {
        _prayerTimeService = prayerTimeService;
    }

    // GET: api/PrayerTimes/5
    [HttpGet("{id:long}")]
    [AllowAnonymous]
    public async Task<IActionResult> GetById(long id)
    {
        var result = await _prayerTimeService.GetByIdAsync(id);

        if (result is null)
            return NotFound(new { message = "Namoz vaqti topilmadi." });

        return Ok(result);
    }

    // GET: api/PrayerTimes/city/1/date/2026-12-03
    [HttpGet("city/{cityId:long}/date/{date}")]
    [AllowAnonymous]
    public async Task<IActionResult> GetByCityAndDate(
        long cityId,
        DateOnly date)
    {
        var result = await _prayerTimeService
            .GetByCityAndDateAsync(cityId, date);

        if (result is null)
            return NotFound(new { message = "Namoz vaqtlari topilmadi." });

        return Ok(result);
    }

    // GET: api/PrayerTimes/city/1
    [HttpGet("city/{cityId:long}")]
    [AllowAnonymous]
    public async Task<IActionResult> GetByCityId(long cityId)
    {
        var result = await _prayerTimeService.GetByCityIdAsync(cityId);

        return Ok(result);
    }

    // GET: api/PrayerTimes/city/1/next
    [HttpGet("city/{cityId:long}/next")]
    [AllowAnonymous]
    public async Task<IActionResult> GetNextPrayer(long cityId)
    {
        var result = await _prayerTimeService.GetNextPrayerAsync(cityId);

        if (result is null)
            return NotFound(new
            {
                message = "Keyingi namozni aniqlash uchun ma'lumot topilmadi."
            });

        return Ok(result);
    }

    // POST: api/PrayerTimes
    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create(
        [FromBody] PrayerTimeForCreateDto dto)
    {
        var result = await _prayerTimeService.CreateAsync(dto);

        return CreatedAtAction(
            nameof(GetById),
            new { id = result.Id },
            result);
    }

    // PUT: api/PrayerTimes
    [HttpPut]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Update(
        [FromBody] PrayerTimeForUpdateDto dto)
    {
        var result = await _prayerTimeService.UpdateAsync(dto);

        if (result is null)
            return NotFound(new { message = "Namoz vaqti topilmadi." });

        return Ok(result);
    }

    // DELETE: api/PrayerTimes/5
    [HttpDelete("{id:long}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(long id)
    {
        var deleted = await _prayerTimeService.DeleteAsync(id);

        if (!deleted)
            return NotFound(new { message = "Namoz vaqti topilmadi." });

        return NoContent();
    }
}
