using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Discounts.Application.Models.Auth;
using Discounts.Application.Services.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Discounts.WEB.Controllers
{
    [AllowAnonymous]
    public class AccountController : Controller
    {
        private readonly IUserService _userService;
        private readonly ILogger<AccountController> _logger;

        public AccountController(IUserService userService, ILogger<AccountController> logger)
        {
            _userService = userService;
            _logger = logger;
        }

        [HttpGet]
        public IActionResult Login()
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                var role = User.FindFirst(ClaimTypes.Role)?.Value;

                return Redirect(GetRoleBasedHome(role!));
            }
            return View();
        }

        [HttpPost]
        [AutoValidateAntiforgeryToken]
        public async Task<IActionResult> Login(UserLoginRequestModel model)
        {

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            try
            {
                var token = await _userService.LoginAsync(model, CancellationToken.None).ConfigureAwait(false);

                Response.Cookies.Append("JWTToken", token, new CookieOptions
                {
                    HttpOnly = true,
                    Secure = true,
                    SameSite = SameSiteMode.Strict,
                    Expires = DateTimeOffset.UtcNow.AddMinutes(60),
                    Path = "/"
                });

                var handler = new JwtSecurityTokenHandler();
                var jsonToken = handler.ReadJwtToken(token);
                var role = jsonToken.Claims.FirstOrDefault(c => c.Type == "role" || c.Type == "http://schemas.microsoft.com/ws/2008/06/identity/claims/role")?.Value;
                if(role == null)
                {
                    TempData["Error"] = "Role does not exists anymore";
                    return RedirectToAction("Login", "Account");
                }

                return Redirect(GetRoleBasedHome(role));
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", ex.Message);
                return View(model);
            }
        }

        [HttpGet]
        public IActionResult Register()
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                var role = User.FindFirst(ClaimTypes.Role)?.Value;
                return Redirect(GetRoleBasedHome(role));
            }

            return View();
        }

        private static string GetRoleBasedHome(string role)
        {
            return role?.ToLower() switch
            {
                "admin" => "/Admin/Dashboard",
                "merchant" => "/Merchant/Dashboard",
                "customer" => "/Customer/Offers",
                _ => "/"
            };
        }

        [HttpPost]
        public IActionResult Logout()
        {
            HttpContext.Response.Cookies.Delete("JWTToken");
            return RedirectToAction("Login", "Account");
        }
    }
}
