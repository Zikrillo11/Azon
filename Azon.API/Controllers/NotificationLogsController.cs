
using Azon.BLL.Interfaces;
using Azon.Shared.DTOs.NotificationLogDTOs;
using Azon.Shared.Responses;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Azon.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class NotificationLogsController : ControllerBase
{
    private readonly INotificationLogService _service;

    public NotificationLogsController(
        INotificationLogService notificationLogService)
    {
        _service = notificationLogService;
    }

    private bool IsAdmin => User.IsInRole("Admin");

    private long CurrentUserId =>
        long.TryParse(
            User.FindFirstValue(ClaimTypes.NameIdentifier),
            out var userId) ? userId : 0;

    [HttpGet("{id:long}")]
    public async Task<IActionResult> GetById(long id)
    {
        var log = await _service.GetByIdAsync(id);

        if (log is null)
            return NotFound(ApiResponse<object>.Fail(
                "Bildirishnoma tarixi topilmadi."));

        if (!IsAdmin && log.UserId != CurrentUserId)
            return Forbid();

        return Ok(ApiResponse<object>.Ok(
            log, "Bildirishnoma tarixi olindi."));
    }

    [HttpGet("user/{userId:long}")]
    public async Task<IActionResult> GetByUserId(long userId)
    {
        if (!IsAdmin && userId != CurrentUserId)
            return Forbid();

        var logs = await _service.GetByUserIdAsync(userId);

        return Ok(ApiResponse<object>.Ok(
            logs, "Bildirishnomalar tarixi olindi."));
    }

    [Authorize(Roles = "Admin")]
    [HttpGet("pending/{date}")]
    public async Task<IActionResult> GetPendingNotifications(
        DateOnly date)
    {
        var notifications =
            await _service.GetPendingNotificationsAsync(date);

        return Ok(ApiResponse<object>.Ok(
            notifications, "Kutilayotgan bildirishnomalar olindi."));
    }

    [Authorize(Roles = "Admin")]
    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] NotificationLogForCreateDto dto)
    {
        var log = await _service.CreateAsync(dto);

        return StatusCode(
            StatusCodes.Status201Created,
            ApiResponse<object>.Ok(
                log, "Bildirishnoma tarixi yaratildi."));
    }

    [Authorize(Roles = "Admin")]
    [HttpPut]
    public async Task<IActionResult> Update(
        [FromBody] NotificationLogForUpdateDto dto)
    {
        var log = await _service.UpdateAsync(dto);

        if (log is null)
            return NotFound(ApiResponse<object>.Fail(
                "Yangilanadigan bildirishnoma tarixi topilmadi."));

        return Ok(ApiResponse<object>.Ok(
            log, "Bildirishnoma tarixi yangilandi."));
    }

    [Authorize(Roles = "Admin")]
    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Delete(long id)
    {
        var deleted = await _service.DeleteAsync(id);

        if (!deleted)
            return NotFound(ApiResponse<object>.Fail(
                "O'chiriladigan bildirishnoma tarixi topilmadi."));

        return Ok(ApiResponse<object>.Ok(
            true, "Bildirishnoma tarixi o'chirildi."));
    }
}
