
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using WMS.Business.DTOs.Users;
using WMS.Business.Services.Users;
using WMS.Web.ViewModels.Users;

namespace WMS.Web.Controllers
{
    [Authorize(Roles = "Admin")]
    public class UsersController : Controller
    {
        private readonly IUserService _userService;

        public UsersController(IUserService userService)
        {
            _userService = userService;
        }

        // عرض قائمة المستخدمين والبحث
        public async Task<IActionResult> Index(string? searchTerm)
        {
            var users = string.IsNullOrWhiteSpace(searchTerm)
                ? await _userService.GetAllAsync()
                : await _userService.SearchAsync(searchTerm);

            ViewBag.SearchTerm = searchTerm;

            return View(users);
        }

        // عرض صفحة إنشاء مستخدم جديد
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            await LoadRolesAsync();

            return View(new UserCreateViewModel());
        }

        // استقبال بيانات المستخدم وإنشاء الحساب
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(UserCreateViewModel model)
        {
            if (!ModelState.IsValid)
            {
                await LoadRolesAsync();
                return View(model);
            }

            var userDto = new UserCreateDto
            {
                FullName = model.FullName,
                UserName = model.UserName,
                Email = model.Email,
                Password = model.Password,
                Role = model.Role
            };

            var result = await _userService.CreateAsync(userDto);

            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error);
                }

                await LoadRolesAsync();

                return View(model);
            }

            TempData["SuccessMessage"] = "UserCreatedSuccessfully";

            return RedirectToAction(nameof(Index));
        }

        // عرض صفحة تعديل بيانات المستخدم
        [HttpGet]
        public async Task<IActionResult> Edit(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                return NotFound();
            }

            var user = await _userService.GetByIdAsync(id);

            if (user == null)
            {
                return NotFound();
            }

            var model = new UserEditViewModel
            {
                Id = user.Id,
                FullName = user.FullName,
                UserName = user.UserName,
                Email = user.Email
            };

            return View(model);
        }

        // استقبال وحفظ تعديلات المستخدم
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(UserEditViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var userDto = new UserEditDto
            {
                Id = model.Id,
                FullName = model.FullName,
                UserName = model.UserName,
                Email = model.Email
            };

            var result = await _userService.UpdateAsync(userDto);

            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error);
                }

                return View(model);
            }

            TempData["SuccessMessage"] = "UserUpdatedSuccessfully";

            return RedirectToAction(nameof(Index));
        }

        // تفعيل أو تعطيل حساب المستخدم
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleStatus(
            string id,
            bool isActive)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                return NotFound();
            }

            var currentUserId =
                User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(currentUserId))
            {
                return Forbid();
            }

            var result = await _userService.UpdateStatusAsync(
                id,
                isActive,
                currentUserId);

            if (!result.Succeeded)
            {
                TempData["ErrorMessage"] = string.Join(" ", result.Errors);
                return RedirectToAction(nameof(Index));
            }

            TempData["SuccessMessage"] = isActive
                ? "UserActivatedSuccessfully"
                : "UserDeactivatedSuccessfully";

            return RedirectToAction(nameof(Index));
        }

        // تحميل الأدوار المتاحة
        private async Task LoadRolesAsync()
        {
            var roles = await _userService.GetAllRolesAsync();

            ViewBag.Roles = new SelectList(roles);
        }
    }
}
