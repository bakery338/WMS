
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using WMS.Business.DTOs.Users;
using WMS.Entities.Users;

namespace WMS.Business.Services.Users
{
    public class UserService : IUserService
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;

        public UserService(
            UserManager<ApplicationUser> userManager,
            RoleManager<IdentityRole> roleManager)
        {
            _userManager = userManager;
            _roleManager = roleManager;
        }

        // Get all users
        public async Task<List<UserListItemDto>> GetAllAsync()
        {
            return await _userManager.Users
                .OrderByDescending(u => u.CreatedAt)
                .Select(u => new UserListItemDto
                {
                    Id = u.Id,
                    FullName = u.FullName,
                    UserName = u.UserName ?? string.Empty,
                    Email = u.Email ?? string.Empty,
                    IsActive = u.IsActive,
                    CreatedAt = u.CreatedAt
                })
                .ToListAsync();
        }

        // Search users
        public async Task<List<UserListItemDto>> SearchAsync(string searchTerm)
        {
            if (string.IsNullOrWhiteSpace(searchTerm))
            {
                return await GetAllAsync();
            }

            searchTerm = searchTerm.Trim();

            return await _userManager.Users
                .Where(u =>
                    u.FullName.Contains(searchTerm) ||
                    (u.UserName != null && u.UserName.Contains(searchTerm)) ||
                    (u.Email != null && u.Email.Contains(searchTerm)))
                .OrderByDescending(u => u.CreatedAt)
                .Select(u => new UserListItemDto
                {
                    Id = u.Id,
                    FullName = u.FullName,
                    UserName = u.UserName ?? string.Empty,
                    Email = u.Email ?? string.Empty,
                    IsActive = u.IsActive,
                    CreatedAt = u.CreatedAt
                })
                .ToListAsync();
        }

        // Get user by ID
        public async Task<UserListItemDto?> GetByIdAsync(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);

            if (user == null)
            {
                return null;
            }

            return new UserListItemDto
            {
                Id = user.Id,
                FullName = user.FullName,
                UserName = user.UserName ?? string.Empty,
                Email = user.Email ?? string.Empty,
                IsActive = user.IsActive,
                CreatedAt = user.CreatedAt
            };
        }

        // Create new user
        public async Task<(bool Succeeded, List<string> Errors)> CreateAsync(
            UserCreateDto model)
        {
            var errors = new List<string>();

            // Check role
            if (!await _roleManager.RoleExistsAsync(model.Role))
            {
                errors.Add("The selected role does not exist.");
                return (false, errors);
            }

            // Check email
            var existingEmail = await _userManager.FindByEmailAsync(model.Email);

            if (existingEmail != null)
            {
                errors.Add("This email is already registered.");
                return (false, errors);
            }

            var user = new ApplicationUser
            {
                FullName = model.FullName.Trim(),
                UserName = model.UserName.Trim(),
                Email = model.Email.Trim(),
                IsActive = true,
                CreatedAt = DateTime.Now
            };

            var createResult = await _userManager.CreateAsync(
                user,
                model.Password);

            if (!createResult.Succeeded)
            {
                errors.AddRange(createResult.Errors.Select(e => e.Description));
                return (false, errors);
            }

            // Assign role
            var roleResult = await _userManager.AddToRoleAsync(
                user,
                model.Role);

            if (!roleResult.Succeeded)
            {
                errors.AddRange(roleResult.Errors.Select(e => e.Description));

                // Delete the user if role assignment fails
                await _userManager.DeleteAsync(user);

                return (false, errors);
            }

            return (true, errors);
        }

        // Update existing user
        public async Task<(bool Succeeded, List<string> Errors)> UpdateAsync(
            UserEditDto model)
        {
            var errors = new List<string>();

            var user = await _userManager.FindByIdAsync(model.Id);

            if (user == null)
            {
                errors.Add("User was not found.");
                return (false, errors);
            }

            var email = model.Email.Trim();

            // Check whether the email belongs to another user
            var existingEmail = await _userManager.FindByEmailAsync(email);

            if (existingEmail != null && existingEmail.Id != user.Id)
            {
                errors.Add("This email is already registered.");
                return (false, errors);
            }

            user.FullName = model.FullName.Trim();
            user.UserName = model.UserName.Trim();
            user.Email = email;

            var result = await _userManager.UpdateAsync(user);

            if (!result.Succeeded)
            {
                errors.AddRange(result.Errors.Select(e => e.Description));
                return (false, errors);
            }

            return (true, errors);
        }

        // Activate or deactivate user account
        public async Task<(bool Succeeded, List<string> Errors)> UpdateStatusAsync(
            string userId,
            bool isActive,
            string currentUserId)
        {
            var errors = new List<string>();

            var user = await _userManager.FindByIdAsync(userId);

            if (user == null)
            {
                errors.Add("User was not found.");
                return (false, errors);
            }

            // Prevent administrator from deactivating their own account
            if (!isActive && user.Id == currentUserId)
            {
                errors.Add("You cannot deactivate your own account.");
                return (false, errors);
            }

            // Prevent deactivating the last active administrator
            if (!isActive &&
                await _userManager.IsInRoleAsync(user, "Admin"))
            {
                var administrators =
                    await _userManager.GetUsersInRoleAsync("Admin");

                var activeAdministrators = administrators
                    .Count(u => u.IsActive);

                if (activeAdministrators <= 1)
                {
                    errors.Add(
                        "The last active administrator cannot be deactivated.");

                    return (false, errors);
                }
            }

            user.IsActive = isActive;

            var result = await _userManager.UpdateAsync(user);

            if (!result.Succeeded)
            {
                errors.AddRange(
                    result.Errors.Select(e => e.Description));

                return (false, errors);
            }

            return (true, errors);
        }

        // Get all available roles
        public async Task<List<string>> GetAllRolesAsync()
        {
            return await _roleManager.Roles
                .OrderBy(r => r.Name)
                .Select(r => r.Name!)
                .ToListAsync();
        }
    }
}
