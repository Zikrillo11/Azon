
using Azon.BLL.Interfaces;
using Azon.Shared.DTOs.CityDTOs;
using Azon.Shared.Responses;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Azon.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CitiesController : ControllerBase
{
    private readonly ICityService _cityService;

    public CitiesController(ICityService cityService)
    {
        _cityService = cityService;
    }

    [AllowAnonymous]
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll()
    {
        var cities = await _cityService.GetAllAsync();

        return Ok(ApiResponse<object>.Ok(
            cities,
            "Shaharlar muvaffaqiyatli olindi."));
    }

    [AllowAnonymous]
    [HttpGet("active")]
    public async Task<IActionResult> GetActiveCities()
    {
        var cities = await _cityService.GetActiveCitiesAsync();

        return Ok(ApiResponse<object>.Ok(
            cities,
            "Faol shaharlar muvaffaqiyatli olindi."));
    }

    [AllowAnonymous]
    [HttpGet("{id:long}")]
    public async Task<IActionResult> GetById(long id)
    {
        var city = await _cityService.GetByIdAsync(id);

        if (city is null)
            return NotFound(ApiResponse<object>.Fail(
                "Shahar topilmadi."));

        return Ok(ApiResponse<object>.Ok(
            city,
            "Shahar muvaffaqiyatli olindi."));
    }

    [Authorize(Roles = "Admin")]
    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] CityForCreateDto dto)
    {
        var city = await _cityService.CreateAsync(dto);

        return StatusCode(
            StatusCodes.Status201Created,
            ApiResponse<object>.Ok(
                city,
                "Shahar muvaffaqiyatli yaratildi."));
    }

    [Authorize(Roles = "Admin")]
    [HttpPut]
    public async Task<IActionResult> Update(
        [FromBody] CityForUpdateDto dto)
    {
        var city = await _cityService.UpdateAsync(dto);

        if (city is null)
            return NotFound(ApiResponse<object>.Fail(
                "Yangilanadigan shahar topilmadi."));

        return Ok(ApiResponse<object>.Ok(
            city,
            "Shahar muvaffaqiyatli yangilandi."));
    }

    [Authorize(Roles = "Admin")]
    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Delete(long id)
    {
        var deleted = await _cityService.DeleteAsync(id);

        if (!deleted)
            return NotFound(ApiResponse<object>.Fail(
                "O'chiriladigan shahar topilmadi."));

        return Ok(ApiResponse<object>.Ok(
            true,
            "Shahar muvaffaqiyatli o'chirildi."));
    }
}
