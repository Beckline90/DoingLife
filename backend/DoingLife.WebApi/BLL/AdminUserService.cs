using DoingLife.WebApi.BLL.Interfaces;
using DoingLife.WebApi.DAL;
using DoingLife.WebApi.Entities;
using DoingLife.WebApi.Shared.Helper;
using Microsoft.AspNetCore.Identity;
using DoingLife.WebApi.Shared.Constant;

namespace DoingLife.WebApi.BLL
{
    public class AdminUserService: IAdminUserService
    {
        private readonly UserManager<User> _userManager;
        private readonly RoleManager<IdentityRole<int>> _roles;
        private readonly ILogger<AdminUserService> _logger;
        private readonly ISessionService _sessionService;
        public AdminUserService(UserManager<User> userManager, RoleManager<IdentityRole<int>> roles, ILogger<AdminUserService> logger, ISessionService sessionService)
        {
            _userManager = userManager;
            _roles = roles;
            _logger = logger;
            _sessionService = sessionService;
        }

        public async Task<SResult>GrantEditorAsync(int actingUserId, string email )
        {
            if (string.IsNullOrWhiteSpace(email))
            {
                return SResult.Failure("invalid_request", ErrorCodes.InvalidRequest);
            }

            var normalizedEmail = email.Trim().ToLowerInvariant();
            var user = await _userManager.FindByEmailAsync(normalizedEmail);
            if(user == null|| !user.IsActive || user.IsDeleted || !user.EmailConfirmed)
            {
                return SResult.Failure("user_not_eligible", ErrorCodes.UserNotEligible);
            }
            if (await _userManager.IsInRoleAsync(user, RoleNames.SuperAdmin))
            {
                return SResult.Failure("cannot modify superadmin", ErrorCodes.CannotModifySuperAdmin);

            }
            if (await _userManager.IsInRoleAsync(user, RoleNames.Editor))
            {
                return SResult.Success();
            }
            var result = await _userManager.AddToRoleAsync(user, RoleNames.Editor);
            if (!result.Succeeded)
            {
                _logger.LogError("Failed to grant Editor to user {TargetUserId} by {ActingUserId}",
                    user.Id, actingUserId);
                return SResult.Failure("grant_failed", ErrorCodes.GrantFailed);
            }

            _logger.LogInformation("User {ActingUserId} granted Editor to user {TargetUserId}",
                actingUserId, user.Id);
            return SResult.Success();
        }



        public async Task<SResult> RevokeEditorAsync(int actingUserId, string email)
        {
            if (string.IsNullOrWhiteSpace(email))
            {
                return SResult.Failure("invalid_request", ErrorCodes.InvalidRequest);
            }

            var normalizedEmail = email.Trim().ToLowerInvariant();
            var user = await _userManager.FindByEmailAsync(normalizedEmail);

            if (user == null)
            {
                return SResult.Failure("user_not_eligible", ErrorCodes.UserNotEligible);
            }

            if (await _userManager.IsInRoleAsync(user, RoleNames.SuperAdmin))
            {
                return SResult.Failure("cannot_modify_super_admin", ErrorCodes.CannotModifySuperAdmin);
            }

            if (!await _userManager.IsInRoleAsync(user, RoleNames.Editor))
            {
                return SResult.Success(); // not an Editor: nothing to do
            }

            var result = await _userManager.RemoveFromRoleAsync(user, RoleNames.Editor);
            if (!result.Succeeded)
            {
                _logger.LogError("Failed to revoke Editor from user {TargetUserId} by {ActingUserId}",
                    user.Id, actingUserId);
                return SResult.Failure("revoke_failed", ErrorCodes.RevokeFailed);
            }

            await _sessionService.RevokeAllSessionsAsync(user.Id);

            _logger.LogInformation("User {ActingUserId} revoked Editor from user {TargetUserId}",
                actingUserId, user.Id);
            return SResult.Success();
        }

    }
}
