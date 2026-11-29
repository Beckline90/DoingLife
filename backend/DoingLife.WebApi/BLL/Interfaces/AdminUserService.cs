using DoingLife.WebApi.Shared.Helper;

namespace DoingLife.WebApi.BLL.Interfaces
{
    public interface IAdminUserService
    {
        Task<SResult> GrantEditorAsync(int actingUserId, string email);
        Task<SResult> RevokeEditorAsync(int actingUserId, string email);
    }
}