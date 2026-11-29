using DoingLife.WebApi.BLL.Interfaces;
using DoingLife.WebApi.Shared.Constant;
using DoingLife.WebApi.Shared.Helper;
using DoingLife.WebApi.ViewModel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using System.Security.Claims;
// MATCH: add your usings for IAdminUserService, EditorRoleRequestView, SResult, ErrorCodes

namespace DoingLife.WebApi.Controllers; // MATCH

[ApiController]
[Route("api/admin/users")]
[Authorize(Policy = PolicyNames.CatalogPublish)] // SuperAdmin only
public class AdminUsersController : ControllerBase
{
    private readonly IAdminUserService _adminUsers;

    public AdminUsersController(IAdminUserService adminUsers)
    {
        _adminUsers = adminUsers;
    }

    [HttpPost("editors")]
    [EnableRateLimiting("change-email")] // MATCH: use the exact policy name you registered
    public async Task<IActionResult> GrantEditor([FromBody] EditorRoleRequestView request)
    {
        if (!TryGetActingUserId(out var actingUserId))
            return Unauthorized();

        var result = await _adminUsers.GrantEditorAsync(actingUserId, request.Email);
        return ToResponse(result);
    }

    [HttpPost("editors/revoke")]
    [EnableRateLimiting("change-email")] // MATCH
    public async Task<IActionResult> RevokeEditor([FromBody] EditorRoleRequestView request)
    {
        if (!TryGetActingUserId(out var actingUserId))
            return Unauthorized();

        var result = await _adminUsers.RevokeEditorAsync(actingUserId, request.Email);
        return ToResponse(result);
    }

    // MATCH: if AccountController already has a helper for this, use that instead.
    // MapInboundClaims=false means the id is usually under "sub", not NameIdentifier.
    private bool TryGetActingUserId(out int userId)
    {
        var raw = User.FindFirstValue("sub") ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(raw, out userId);
    }

    // MATCH: adjust property names to your SResult (success flag, error code).
    private IActionResult ToResponse(SResult result)
    {
        if (result.Succeeded)
            return NoContent();

        return result.ErrorCode switch
        {
            ErrorCodes.CannotModifySuperAdmin => StatusCode(StatusCodes.Status403Forbidden, new { error = result.ErrorCode }),
            ErrorCodes.UserNotEligible => BadRequest(new { error = result.ErrorCode }),
            ErrorCodes.InvalidRequest => BadRequest(new { error = result.ErrorCode }),
            _ => StatusCode(StatusCodes.Status500InternalServerError, new { error = result.ErrorCode })
        };
    }
}