using Connexta.Data.Helpers.Constants;
using Connexta.Data.Models;
using Connexta.ViewModels.Authentication;
using Connexta.ViewModels.Settings;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using System.Security.Claims;
using System.Security.Cryptography;

namespace Connexta.Controllers
{
    public class AuthenticationController : Controller
    {
        private readonly UserManager<User> _userManager;
        private readonly SignInManager<User> _signInManager;
        private readonly IEmailSender _emailSender;
        private readonly IMemoryCache _cache;

        private static string OtpKey(string email) => $"pwd-otp:{email.ToLower().Trim()}";

        public AuthenticationController(
            UserManager<User> userManager,
            SignInManager<User> signInManager,
            IEmailSender emailSender,
            IMemoryCache cache)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _emailSender = emailSender;
            _cache = cache;
        }

        [HttpGet, AllowAnonymous]
        public IActionResult Login() => View();

        [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginVM vm)
        {
            if (!ModelState.IsValid) return View(vm);

            var user = await _userManager.FindByEmailAsync(vm.Email?.Trim());
            if (user == null)
            {
                ModelState.AddModelError("", "Invalid email or password");
                return View(vm);
            }

            var result = await _signInManager.PasswordSignInAsync(user.UserName, vm.Password, false, false);
            if (result.Succeeded)
            {
                var isAdmin = await _userManager.IsInRoleAsync(user, AppRoles.Admin);
                return isAdmin ? RedirectToAction("Index", "Admin") : RedirectToAction("Index", "Home");
            }

            ModelState.AddModelError("", "Invalid login attempt");
            return View(vm);
        }

        [HttpGet, AllowAnonymous]
        public IActionResult Register() => View();

        [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterVM vm)
        {
            if (!ModelState.IsValid) return View(vm);

            if (await _userManager.FindByEmailAsync(vm.Email?.Trim()) != null)
            {
                ModelState.AddModelError("Email", "Email already exists");
                return View(vm);
            }

            var user = new User
            {
                FullName = $"{vm.FirstName} {vm.LastName}",
                Email = vm.Email!,
                UserName = vm.Email!
            };

            var result = await _userManager.CreateAsync(user, vm.Password);
            if (result.Succeeded)
            {
                await _userManager.AddToRoleAsync(user, AppRoles.User);
                await _signInManager.SignInAsync(user, false);
                return RedirectToAction("Index", "Home");
            }

            foreach (var e in result.Errors)
                ModelState.AddModelError("", e.Description);

            return View(vm);
        }

        [HttpGet, AllowAnonymous]
        public IActionResult ForgotPassword() => View(new ForgotPasswordVM());

        [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
        public async Task<IActionResult> ForgotPassword(ForgotPasswordVM model)
        {
            if (!ModelState.IsValid) return View(model);

            var email = model.Email?.Trim();
            var user = await _userManager.FindByEmailAsync(email);
            if (user == null)
            {
                TempData["Info"] = "If the email exists, a code has been sent.";
                return RedirectToAction(nameof(VerifyCode), new { email });
            }

            var otp = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");

            _cache.Set(OtpKey(email!), otp, new MemoryCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5),
                SlidingExpiration = TimeSpan.FromMinutes(2)
            });

            var html = $@"
                <p>Вашиот код за ресетирање на лозинка е:</p>
                <h2 style='color:#2563eb;letter-spacing:3px'>{otp}</h2>
                <p>Овој код важи 5 минути. Ако не сте вие, игнорирајте ја пораката.</p>";

            await _emailSender.SendEmailAsync(email!, "Password reset code", html);

            TempData["Email"] = email;
            return RedirectToAction(nameof(VerifyCode), new { email });
        }

        [HttpGet, AllowAnonymous]
        public IActionResult VerifyCode(string? email)
        {
            email ??= TempData["Email"]?.ToString();
            if (string.IsNullOrWhiteSpace(email))
                return RedirectToAction(nameof(ForgotPassword));

            ViewBag.Email = email;
            TempData["Email"] = email;
            return View();
        }

        [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
        public IActionResult VerifyCode(string email, string code)
        {
            email = email?.Trim() ?? "";
            code = code?.Trim() ?? "";

            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(code))
            {
                ModelState.AddModelError("", "All fields are required.");
                ViewBag.Email = email;
                return View();
            }

            if (_cache.TryGetValue(OtpKey(email), out string? cachedOtp) && cachedOtp == code)
            {
                _cache.Remove(OtpKey(email));
                TempData["VerifiedEmail"] = email;
                return RedirectToAction(nameof(ResetPassword));
            }

            ModelState.AddModelError("", "Invalid or expired code.");
            ViewBag.Email = email;
            return View();
        }

        [HttpGet, AllowAnonymous]
        public IActionResult ResetPassword()
        {
            var email = TempData["VerifiedEmail"]?.ToString();
            if (string.IsNullOrEmpty(email))
                return RedirectToAction(nameof(ForgotPassword));

            return View(new ResetPasswordVM { Email = email });
        }

        [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(ResetPasswordVM model)
        {
            if (!ModelState.IsValid) return View(model);

            var user = await _userManager.FindByEmailAsync(model.Email?.Trim());
            if (user == null)
            {
                TempData["Success"] = "Password successfully reset.";
                return RedirectToAction(nameof(Login));
            }

            var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            var result = await _userManager.ResetPasswordAsync(user, token, model.Password);

            if (result.Succeeded)
            {
                TempData["Success"] = "Password successfully reset.";
                return RedirectToAction(nameof(Login));
            }

            foreach (var e in result.Errors)
                ModelState.AddModelError("", e.Description);

            return View(model);
        }

        [HttpGet]
        [Authorize]
        [Route("Authentication/UpdatePassword")]
        public IActionResult UpdatePassword()
        {
            TempData["ActiveTab"] = "Password";
            return RedirectToAction("Index", "Settings");
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdatePassword(string currentPassword, string newPassword, string confirmPassword)
        {
            if (newPassword != confirmPassword)
            {
                TempData["PasswordError"] = "Passwords do not match.";
                TempData["ActiveTab"] = "Password";
                return RedirectToAction("Index", "Settings");
            }

            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                TempData["PasswordError"] = "User not found.";
                TempData["ActiveTab"] = "Password";
                return RedirectToAction("Index", "Settings");
            }

            var result = await _userManager.ChangePasswordAsync(user, currentPassword, newPassword);
            if (result.Succeeded)
            {
                TempData["PasswordSuccess"] = "Password successfully updated.";
                TempData["ActiveTab"] = "Password";
                return RedirectToAction("Index", "Settings");
            }

            TempData["PasswordError"] = string.Join(" ", result.Errors.Select(e => e.Description));
            TempData["ActiveTab"] = "Password";
            return RedirectToAction("Index", "Settings");
        }

        [HttpGet("Authentication/Logout")]
        [Authorize]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            await HttpContext.SignOutAsync(IdentityConstants.ExternalScheme);
            return RedirectToAction("Login");
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> LogoutPost()
        {
            return await Logout();
        }
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateProfile(string fullName, string username, string bio)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                TempData["UserProfileError"] = "User not found.";
                return RedirectToAction("Index", "Settings");
            }

            user.FullName = fullName;
            user.UserName = username;
            user.Bio = bio;

            var result = await _userManager.UpdateAsync(user);
            if (result.Succeeded)
            {
                TempData["UserProfileSuccess"] = "Profile successfully updated.";
            }
            else
            {
                TempData["UserProfileError"] = string.Join("; ", result.Errors.Select(e => e.Description));
            }

            TempData["ActiveTab"] = "Profile";
            return RedirectToAction("Index", "Settings");
        }
        [HttpGet]
        [AllowAnonymous]
        public IActionResult ExternalLogin(string provider, string? returnUrl = null)
        {
            returnUrl ??= Url.Action("Index", "Home");

            var redirectUrl = Url.Action(nameof(ExternalLoginCallback), "Authentication", new { returnUrl });

            var properties = _signInManager.ConfigureExternalAuthenticationProperties(provider, redirectUrl);

            return Challenge(properties, provider);
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> ExternalLoginCallback(string? returnUrl = null, string? remoteError = null)
        {
            returnUrl ??= Url.Action("Index", "Home");

            if (!string.IsNullOrEmpty(remoteError))
            {
                TempData["Error"] = $"Error from external provider: {remoteError}";
                return RedirectToAction(nameof(Login));
            }

            var info = await _signInManager.GetExternalLoginInfoAsync();
            if (info == null)
            {
                TempData["Error"] = "Error loading external login information.";
                return RedirectToAction(nameof(Login));
            }

            var email = info.Principal.FindFirstValue(ClaimTypes.Email);
            var name = info.Principal.FindFirstValue(ClaimTypes.Name) ?? email;

            if (string.IsNullOrEmpty(email))
            {
                TempData["Error"] = "Google did not provide an email address.";
                return RedirectToAction(nameof(Login));
            }

            var user = await _userManager.FindByEmailAsync(email);

            if (user == null)
            {
                user = new User
                {
                    Email = email,
                    UserName = email,
                    FullName = name,
                    EmailConfirmed = true
                };

                var createResult = await _userManager.CreateAsync(user);
                if (!createResult.Succeeded)
                {
                    TempData["Error"] = string.Join("; ", createResult.Errors.Select(e => e.Description));
                    return RedirectToAction(nameof(Login));
                }

                await _userManager.AddToRoleAsync(user, AppRoles.User);
            }

            await _signInManager.SignInAsync(user, isPersistent: false);

            return LocalRedirect(returnUrl);
        }

    }
}
