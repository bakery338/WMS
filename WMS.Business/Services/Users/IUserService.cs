
using WMS.Business.DTOs.Users;

namespace WMS.Business.Services.Users
{
    public interface IUserService
    {
        Task<List<UserListItemDto>> GetAllAsync();

        Task<List<UserListItemDto>> SearchAsync(string searchTerm);

        Task<UserListItemDto?> GetByIdAsync(string userId);

        Task<(bool Succeeded, List<string> Errors)> CreateAsync(
            UserCreateDto model);

        Task<(bool Succeeded, List<string> Errors)> UpdateAsync(
            UserEditDto model);

        Task<(bool Succeeded, List<string> Errors)> UpdateStatusAsync(
            string userId,
            bool isActive,
            string currentUserId);

        Task<List<string>> GetAllRolesAsync();
    }
}
