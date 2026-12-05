using Azon.Shared.Responses;
using Microsoft.AspNetCore.Mvc;

namespace Azon.API.Extensions;

public static class ApiResponseExtensions
{
    public static IActionResult ToApiResponse<T>(
        this ControllerBase controller,
        ApiResponse<T> response)
    {
        if (response.Success)
            return controller.Ok(response);

        return controller.BadRequest(response);
    }

    public static IActionResult NotFoundResponse(
        this ControllerBase controller,
        string message = "Ma'lumot topilmadi.")
    {
        return controller.NotFound(
            ApiResponse<object>.Fail(message));
    }

    public static IActionResult UnauthorizedResponse(
        this ControllerBase controller,
        string message = "Ruxsat berilmagan.")
    {
        return controller.Unauthorized(
            ApiResponse<object>.Fail(message));
    }
}