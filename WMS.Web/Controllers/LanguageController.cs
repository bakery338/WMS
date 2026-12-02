
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;

namespace WMS.Web.Controllers
{
    public class LanguageController : Controller
    {
        // Change system language and save user preference
        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult SetLanguage(string culture, string returnUrl)
        {
            // Allow Arabic and English only
            if (culture != "ar" && culture != "en")
            {
                culture = "ar";
            }

            // Create language cookie value
            var cookieValue = CookieRequestCultureProvider.MakeCookieValue(
                new RequestCulture(culture));

            // Save selected language in browser
            Response.Cookies.Append(
                CookieRequestCultureProvider.DefaultCookieName,
                cookieValue,
                new CookieOptions
                {
                    Expires = DateTimeOffset.UtcNow.AddYears(1),
                    IsEssential = true,
                    HttpOnly = true,
                    SameSite = SameSiteMode.Lax,
                    Secure = Request.IsHttps
                });

            // Return to previous page if URL is local
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return LocalRedirect(returnUrl);
            }

            // Return to Dashboard if no valid URL exists
            return RedirectToAction("Index", "Dashboard");
        }
    }
}
