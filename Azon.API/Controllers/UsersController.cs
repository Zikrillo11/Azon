
using Azon.BLL.Interfaces;
using Azon.Shared.DTOs.UserDTOs;
using Azon.Shared.Responses;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Azon.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin")]
public class UsersController : ControllerBase
{
    private readonly IUserService _userService;

    public UsersController(IUserService userService)
    {
        _userService = userService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var users = await _userService.GetAllAsync();

        return Ok(ApiResponse<object>.Ok(
            users, "Foydalanuvchilar muvaffaqiyatli olindi."));
    }

    [HttpGet("{id:long}")]
    public async Task<IActionResult> GetById(long id)
    {
        var user = await _userService.GetByIdAsync(id);

        if (user is null)
            return NotFound(ApiResponse<object>.Fail(
                "Foydalanuvchi topilmadi."));

        return Ok(ApiResponse<object>.Ok(
            user, "Foydalanuvchi muvaffaqiyatli olindi."));
    }

    [HttpGet("telegram/{telegramUserId:long}")]
    public async Task<IActionResult> GetByTelegramUserId(
        long telegramUserId)
    {
        var user = await _userService
            .GetByTelegramUserIdAsync(telegramUserId);

        if (user is null)
            return NotFound(ApiResponse<object>.Fail(
                "Telegram foydalanuvchisi topilmadi."));

        return Ok(ApiResponse<object>.Ok(
            user, "Telegram foydalanuvchisi muvaffaqiyatli olindi."));
    }

    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] UserForCreateDto dto)
    {
        var user = await _userService.CreateAsync(dto);

        return StatusCode(
            StatusCodes.Status201Created,
            ApiResponse<object>.Ok(
                user, "Foydalanuvchi muvaffaqiyatli yaratildi."));
    }

    [HttpPut]
    public async Task<IActionResult> Update(
        [FromBody] UserForUpdateDto dto)
    {
        var user = await _userService.UpdateAsync(dto);

        if (user is null)
            return NotFound(ApiResponse<object>.Fail(
                "Yangilanadigan foydalanuvchi topilmadi."));

        return Ok(ApiResponse<object>.Ok(
            user, "Foydalanuvchi muvaffaqiyatli yangilandi."));
    }

    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Delete(long id)
    {
        var deleted = await _userService.DeleteAsync(id);

        if (!deleted)
            return NotFound(ApiResponse<object>.Fail(
                "O'chiriladigan foydalanuvchi topilmadi."));

        return Ok(ApiResponse<object>.Ok(
            true, "Foydalanuvchi muvaffaqiyatli o'chirildi."));
    }
}
