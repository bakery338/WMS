
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using WMS.Entities.Users;

namespace WMS.Web.Controllers
{
    public class AccountController : Controller
    {
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly UserManager<ApplicationUser> _userManager;

        public AccountController(
            SignInManager<ApplicationUser> signInManager,
            UserManager<ApplicationUser> userManager)
        {
            _signInManager = signInManager;
            _userManager = userManager;
        }

        // Allow visitors to access Login page
        [AllowAnonymous]
        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        // Allow visitors to submit Login credentials
        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(
            string userName,
            string password,
            string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;

            // Validate Input
            if (string.IsNullOrWhiteSpace(userName) ||
                string.IsNullOrWhiteSpace(password))
            {
                ModelState.AddModelError(string.Empty,
                    "يرجى إدخال اسم المستخدم وكلمة المرور.");

                return View();
            }

            // Find User
            var user = await _userManager.FindByNameAsync(userName);

            // Check User Existence and Active Status
            if (user == null || !user.IsActive)
            {
                ModelState.AddModelError(string.Empty,
                    "اسم المستخدم أو كلمة المرور غير صحيحة، أو أن الحساب غير نشط.");

                return View();
            }

            // Sign In
            var result = await _signInManager.PasswordSignInAsync(
                user,
                password,
                isPersistent: false,
                lockoutOnFailure: true);

            // Successful Login
            if (result.Succeeded)
            {
                if (!string.IsNullOrWhiteSpace(returnUrl) &&
                    Url.IsLocalUrl(returnUrl))
                {
                    return Redirect(returnUrl);
                }

                return RedirectToAction("Index", "Home");
            }

            // Handle Locked Account
            if (result.IsLockedOut)
            {
                ModelState.AddModelError(string.Empty,
                    "تم قفل الحساب مؤقتاً بسبب تكرار محاولات تسجيل الدخول الفاشلة. حاول مرة أخرى بعد 15 دقيقة.");

                return View();
            }

            // Invalid Credentials
            ModelState.AddModelError(string.Empty,
                "اسم المستخدم أو كلمة المرور غير صحيحة.");

            return View();
        }

        // Logout requires authentication
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();

            return RedirectToAction(nameof(Login));
        }

        // Allow visitors to see Access Denied page
        [AllowAnonymous]
        [HttpGet]
        public IActionResult AccessDenied()
        {
            return View();
        }
    }
}
