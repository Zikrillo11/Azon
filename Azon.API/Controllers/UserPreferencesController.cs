
using Azon.BLL.Interfaces;
using Azon.Shared.DTOs.UserPreferenceDTOs;
using Azon.Shared.Responses;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Azon.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class UserPreferencesController : ControllerBase
{
    private readonly IUserPreferenceService _service;

    public UserPreferencesController(
        IUserPreferenceService userPreferenceService)
    {
        _service = userPreferenceService;
    }

    private bool IsAdmin => User.IsInRole("Admin");

    private long CurrentUserId =>
        long.TryParse(
            User.FindFirstValue(ClaimTypes.NameIdentifier),
            out var userId) ? userId : 0;

    [Authorize(Roles = "Admin")]
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var preferences = await _service.GetAllAsync();

        return Ok(ApiResponse<object>.Ok(
            preferences, "Barcha sozlamalar olindi."));
    }

    [HttpGet("{id:long}")]
    public async Task<IActionResult> GetById(long id)
    {
        var preference = await _service.GetByIdAsync(id);

        if (preference is null)
            return NotFound(ApiResponse<object>.Fail(
                "Sozlama topilmadi."));

        if (!IsAdmin && preference.UserId != CurrentUserId)
            return Forbid();

        return Ok(ApiResponse<object>.Ok(
            preference, "Sozlama olindi."));
    }

    [HttpGet("user/{userId:long}")]
    public async Task<IActionResult> GetByUserId(long userId)
    {
        if (!IsAdmin && userId != CurrentUserId)
            return Forbid();

        var preference = await _service.GetByUserIdAsync(userId);

        if (preference is null)
            return NotFound(ApiResponse<object>.Fail(
                "Foydalanuvchi sozlamasi topilmadi."));

        return Ok(ApiResponse<object>.Ok(
            preference, "Foydalanuvchi sozlamasi olindi."));
    }

    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] UserPreferenceForCreateDto dto)
    {
        if (!IsAdmin)
            dto.UserId = CurrentUserId;

        if (dto.UserId <= 0)
            return Unauthorized(ApiResponse<object>.Fail(
                "Foydalanuvchi identifikatori noto‘g‘ri."));

        var preference = await _service.CreateAsync(dto);

        return StatusCode(
            StatusCodes.Status201Created,
            ApiResponse<object>.Ok(
                preference, "Sozlama yaratildi."));
    }

    [HttpPut]
    public async Task<IActionResult> Update(
        [FromBody] UserPreferenceForUpdateDto dto)
    {
        var existing = await _service.GetByIdAsync(dto.Id);

        if (existing is null)
            return NotFound(ApiResponse<object>.Fail(
                "Yangilanadigan sozlama topilmadi."));

        if (!IsAdmin && existing.UserId != CurrentUserId)
            return Forbid();

        var preference = await _service.UpdateAsync(dto);

        if (preference is null)
            return NotFound(ApiResponse<object>.Fail(
                "Sozlama yangilanmadi."));

        return Ok(ApiResponse<object>.Ok(
            preference, "Sozlama yangilandi."));
    }

    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Delete(long id)
    {
        var existing = await _service.GetByIdAsync(id);

        if (existing is null)
            return NotFound(ApiResponse<object>.Fail(
                "Sozlama topilmadi."));

        if (!IsAdmin && existing.UserId != CurrentUserId)
            return Forbid();

        var deleted = await _service.DeleteAsync(id);

        if (!deleted)
            return NotFound(ApiResponse<object>.Fail(
                "Sozlama o‘chirilmadi."));

        return Ok(ApiResponse<object>.Ok(
            true, "Sozlama o‘chirildi."));
    }
}
