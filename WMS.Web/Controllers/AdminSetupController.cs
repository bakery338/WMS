
using System.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using WMS.DataAccess.Context;
using WMS.Entities.Users;
using WMS.Web.ViewModels.AdminSetup;

namespace WMS.Web.Controllers
{
    [AllowAnonymous]
    public class AdminSetupController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly IConfiguration _configuration;
        private readonly WMSDbContext _dbContext;

        public AdminSetupController(
            UserManager<ApplicationUser> userManager,
            RoleManager<IdentityRole> roleManager,
            IConfiguration configuration,
            WMSDbContext dbContext)
        {
            _userManager = userManager;
            _roleManager = roleManager;
            _configuration = configuration;
            _dbContext = dbContext;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            // Prevent setup if any user already exists
            if (await _userManager.Users.AnyAsync())
            {
                return NotFound();
            }

            return View(new AdminSetupViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [EnableRateLimiting("AdminSetup")]
        public async Task<IActionResult> Index(AdminSetupViewModel model)
        {
            // Prevent repeated setup
            if (await _userManager.Users.AnyAsync())
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // Validate setup key
            var configuredSetupKey =
                _configuration["AdminSetup:SetupKey"];

            if (string.IsNullOrWhiteSpace(configuredSetupKey) ||
                !string.Equals(
                    model.SetupKey,
                    configuredSetupKey,
                    StringComparison.Ordinal))
            {
                ModelState.AddModelError(
                    nameof(model.SetupKey),
                    "مفتاح التهيئة غير صحيح.");

                return View(model);
            }

            // Start a serializable transaction to prevent concurrent setup
            await using var transaction =
                await _dbContext.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable);

            // Recheck inside the transaction
            if (await _userManager.Users.AnyAsync())
            {
                await transaction.RollbackAsync();
                return NotFound();
            }

            const string adminRole = "Admin";

            // Create Admin role if it does not exist
            if (!await _roleManager.RoleExistsAsync(adminRole))
            {
                var roleResult = await _roleManager.CreateAsync(
                    new IdentityRole(adminRole));

                if (!roleResult.Succeeded)
                {
                    await transaction.RollbackAsync();

                    foreach (var error in roleResult.Errors)
                    {
                        ModelState.AddModelError(
                            string.Empty,
                            error.Description);
                    }

                    return View(model);
                }
            }

            // Create first administrator
            var adminUser = new ApplicationUser
            {
                FullName = model.FullName.Trim(),
                UserName = model.UserName.Trim(),
                Email = model.Email.Trim(),
                IsActive = true,
                CreatedAt = DateTime.Now,
                EmailConfirmed = true
            };

            var userResult = await _userManager.CreateAsync(
                adminUser,
                model.Password);

            if (!userResult.Succeeded)
            {
                await transaction.RollbackAsync();

                foreach (var error in userResult.Errors)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        error.Description);
                }

                return View(model);
            }

            // Assign Admin role
            var roleAssignmentResult =
                await _userManager.AddToRoleAsync(
                    adminUser,
                    adminRole);

            if (!roleAssignmentResult.Succeeded)
            {
                await transaction.RollbackAsync();

                foreach (var error in roleAssignmentResult.Errors)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        error.Description);
                }

                return View(model);
            }

            // Commit all changes together
            await transaction.CommitAsync();

            TempData["SuccessMessage"] =
                "تم إنشاء حساب المدير الأول بنجاح. يمكنك تسجيل الدخول الآن.";

            return RedirectToAction("Login", "Account");
        }
    }
}
