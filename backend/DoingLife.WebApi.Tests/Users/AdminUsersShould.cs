using DoingLife.WebApi.BLL.Interfaces;
using DoingLife.WebApi.Entities;
using DoingLife.WebApi.Shared.Constant;
using DoingLife.WebApi.Shared.Helper;
using DoingLife.WebApi.Tests.Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace DoingLife.WebApi.Tests.Users;

[Collection("Database")]
public class AdminUsers_Should
{
    private readonly DatabaseFixture _db;

    public AdminUsers_Should(DatabaseFixture db) => _db = db;

    #region support methods

    private AuthTestHost Make_Host() => new AuthTestHost(_db.ConnectionString);

    // The test host has no RoleBootstrapper, so the roles are created here if they are missing
    private static async Task Ensure_Roles_Async(AuthTestHost host)
    {
        await using var scope = host.CreateScope();
        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<int>>>();
        foreach (var name in new[] { RoleNames.SuperAdmin, RoleNames.Editor })
        {
            if (!await roles.RoleExistsAsync(name))
                await roles.CreateAsync(new IdentityRole<int>(name));
        }
    }

    private static async Task<(string Email, int UserId)> Create_User_Async(AuthTestHost host)
    {
        var email = await host.RegisterConfirmedUserAsync();
        await using var scope = host.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
        var user = await users.FindByEmailAsync(email);
        Assert.NotNull(user);
        return (email, user!.Id);
    }

    private static async Task Add_Role_Async(AuthTestHost host, int userId, string role)
    {
        await using var scope = host.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
        var user = await users.FindByIdAsync(userId.ToString());
        var result = await users.AddToRoleAsync(user!, role);
        Assert.True(result.Succeeded);
    }

    private static async Task<IList<string>> Roles_Of_Async(AuthTestHost host, int userId)
    {
        await using var scope = host.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
        var user = await users.FindByIdAsync(userId.ToString());
        return await users.GetRolesAsync(user!);
    }

    private static async Task<SResult> Grant_Async(AuthTestHost host, string email)
    {
        await using var scope = host.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<IAdminUserService>()
            .GrantEditorAsync(1, email);
    }

    private static async Task<SResult> Revoke_Async(AuthTestHost host, string email)
    {
        await using var scope = host.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<IAdminUserService>()
            .RevokeEditorAsync(1, email);
    }

    #endregion

    // ---------- GrantEditorAsync ----------

    [Fact]
    public async Task Grant_The_Editor_Role_To_An_Eligible_User()
    {
        await using var host = Make_Host();
        await Ensure_Roles_Async(host);
        var (email, userId) = await Create_User_Async(host);

        var result = await Grant_Async(host, email);

        Assert.True(result.Succeeded);
        Assert.Contains(RoleNames.Editor, await Roles_Of_Async(host, userId));
    }

    [Fact]
    public async Task Grant_Twice_Without_Duplicating_The_Role()
    {
        await using var host = Make_Host();
        await Ensure_Roles_Async(host);
        var (email, userId) = await Create_User_Async(host);

        await Grant_Async(host, email);
        var second = await Grant_Async(host, email);

        Assert.True(second.Succeeded);
        Assert.Single(await Roles_Of_Async(host, userId), RoleNames.Editor);
    }

    [Fact]
    public async Task Grant_Ignores_Case_And_Spaces_In_The_Email()
    {
        await using var host = Make_Host();
        await Ensure_Roles_Async(host);
        var (email, userId) = await Create_User_Async(host);

        var result = await Grant_Async(host, $"  {email.ToUpperInvariant()} ");

        Assert.True(result.Succeeded);
        Assert.Contains(RoleNames.Editor, await Roles_Of_Async(host, userId));
    }

    [Fact]
    public async Task Refuse_To_Grant_For_An_Unknown_Email()
    {
        await using var host = Make_Host();
        await Ensure_Roles_Async(host);

        var result = await Grant_Async(host, "nobody-here@example.com");

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorCodes.UserNotEligible, result.ErrorCode);   // MATCH property name on SResult
    }

    [Fact]
    public async Task Refuse_To_Grant_To_A_Deleted_User()
    {
        await using var host = Make_Host();
        await Ensure_Roles_Async(host);
        var (email, userId) = await Create_User_Async(host);

        await using (var scope = host.CreateScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
            var user = await users.FindByIdAsync(userId.ToString());
            user!.IsDeleted = true;
            Assert.True((await users.UpdateAsync(user)).Succeeded);
        }

        var result = await Grant_Async(host, email);

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorCodes.UserNotEligible, result.ErrorCode);
        Assert.DoesNotContain(RoleNames.Editor, await Roles_Of_Async(host, userId));
    }

    [Fact]
    public async Task Refuse_To_Grant_To_A_User_Who_Has_Not_Confirmed_Their_Email()
    {
        await using var host = Make_Host();
        await Ensure_Roles_Async(host);

        var request = AuthTestExtensions.NewRegisterRequest();
        await using (var scope = host.CreateScope())
        {
            var registered = await scope.ServiceProvider.GetRequiredService<IAuthService>()
                .RegisterAsync(request);
            Assert.True(registered.Succeeded);
        }

        var result = await Grant_Async(host, request.Email);

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorCodes.UserNotEligible, result.ErrorCode);
    }

    [Fact]
    public async Task Refuse_To_Grant_To_A_Super_Admin()
    {
        await using var host = Make_Host();
        await Ensure_Roles_Async(host);
        var (email, userId) = await Create_User_Async(host);
        await Add_Role_Async(host, userId, RoleNames.SuperAdmin);

        var result = await Grant_Async(host, email);

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorCodes.CannotModifySuperAdmin, result.ErrorCode);
        Assert.DoesNotContain(RoleNames.Editor, await Roles_Of_Async(host, userId));
    }

    // ---------- RevokeEditorAsync ----------

    [Fact]
    public async Task Revoke_The_Editor_Role()
    {
        await using var host = Make_Host();
        await Ensure_Roles_Async(host);
        var (email, userId) = await Create_User_Async(host);
        await Add_Role_Async(host, userId, RoleNames.Editor);

        var result = await Revoke_Async(host, email);

        Assert.True(result.Succeeded);
        Assert.DoesNotContain(RoleNames.Editor, await Roles_Of_Async(host, userId));
    }

    [Fact]
    public async Task Revoke_Succeeds_When_The_User_Is_Not_An_Editor()
    {
        await using var host = Make_Host();
        await Ensure_Roles_Async(host);
        var (email, _) = await Create_User_Async(host);

        var result = await Revoke_Async(host, email);

        Assert.True(result.Succeeded);
    }

    [Fact]
    public async Task Refuse_To_Revoke_From_A_Super_Admin()
    {
        await using var host = Make_Host();
        await Ensure_Roles_Async(host);
        var (email, userId) = await Create_User_Async(host);
        await Add_Role_Async(host, userId, RoleNames.SuperAdmin);

        var result = await Revoke_Async(host, email);

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorCodes.CannotModifySuperAdmin, result.ErrorCode);
        Assert.Contains(RoleNames.SuperAdmin, await Roles_Of_Async(host, userId));
    }
}