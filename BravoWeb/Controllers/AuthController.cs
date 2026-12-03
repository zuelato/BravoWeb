using System;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using System.Threading.Tasks;
using BravoWeb.Models;
using BravoWeb.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;

namespace BravoWeb.Controllers;

[Route("[controller]")]
public class AuthController : Controller
{
    private readonly UserAuthenticationService _authService;
    private readonly PasswordResetService _resets;
    private readonly ILogger<AuthController> _logger;

    public AuthController(UserAuthenticationService authService, PasswordResetService resets, ILogger<AuthController> logger)
    {
        _authService = authService;
        _resets = resets;
        _logger = logger;
    }

    /// <summary>
    /// Display login form
    /// </summary>
    [HttpGet("login")]
    [HttpGet("signin")]
    public IActionResult Login(string? returnUrl = null)
    {
        // If already logged in, redirect to admin dashboard
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "AdminDashboard");
        }

        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }

    /// <summary>
    /// Handle login form submission
    /// </summary>
    [HttpPost("login")]
    [HttpPost("signin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
    {
        if (!ModelState.IsValid)
            return View(model);

        // Authenticate user
        var user = await _authService.AuthenticateAsync(model.Username, model.Password);

        if (user == null)
        {
            _logger.LogWarning($"Failed login attempt for username: {model.Username}");
            ModelState.AddModelError("", "Invalid username or password");
            return View(model);
        }

        // Create authentication claims
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.Username),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Role, user.Role),
            new Claim("Role", user.Role)
        };

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(identity);

        // Sign in user
        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            principal,
            new AuthenticationProperties
            {
                IsPersistent = model.RememberMe,
                ExpiresUtc = DateTimeOffset.UtcNow.AddDays(7)
            });

        _logger.LogInformation($"User logged in: {user.Username}");

        // Redirect to return URL or admin dashboard
        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            return Redirect(returnUrl);

        return RedirectToAction("Index", "AdminDashboard");
    }

    /// <summary>
    /// Logout user
    /// </summary>
    [HttpPost("logout")]
    [HttpGet("logout")]
    public async Task<IActionResult> Logout()
    {
        var username = User.FindFirst(ClaimTypes.Name)?.Value;
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);

        _logger.LogInformation($"User logged out: {username}");

        return RedirectToAction("Index", "Home");
    }

    [HttpGet("forgot-password")]
    public IActionResult ForgotPassword()
    {
        return View(new ForgotPasswordViewModel());
    }

    [HttpPost("forgot-password")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var result = await _resets.RequestSelfAsync(model.Email);
        if (!result.Ok)
        {
            ModelState.AddModelError(string.Empty, TranslateReset(result.Message));
            return View(model);
        }

        TempData["Notice"] = TranslateReset(result.Message);
        return RedirectToAction(nameof(ResetPassword), new { email = model.Email.Trim() });
    }

    [HttpGet("reset-password")]
    public IActionResult ResetPassword(string? email)
    {
        return View(new ResetPasswordViewModel { Email = email ?? "" });
    }

    [HttpPost("reset-password")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var result = await _resets.ConfirmSelfAsync(model.Email, model.Code, model.NewPassword);
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, TranslateReset(result.Message));
            return View(model);
        }

        TempData["Notice"] = "Đã đặt lại mật khẩu. Đăng nhập bằng mật khẩu mới.";
        return RedirectToAction(nameof(Login));
    }

    /// <summary>
    /// Access denied page
    /// </summary>
    [HttpGet("access-denied")]
    public IActionResult AccessDenied()
    {
        return View();
    }

    private static string TranslateReset(string message) => message switch
    {
        PasswordResetService.GenericSent => "Nếu email có trong hệ thống, mã OTP 6 số đã được gửi.",
        PasswordResetService.SmtpMissing => "Chưa cấu hình SMTP. Quản trị viên điền máy chủ gửi thư trong trang Tài khoản.",
        PasswordResetService.SendFailed => "Không gửi được email. Kiểm tra máy chủ SMTP.",
        PasswordResetService.CodeInvalid => "Mã OTP không đúng.",
        PasswordResetService.CodeExpired => "Mã OTP đã hết hạn.",
        "New password must be at least 8 characters" => "Mật khẩu mới cần ít nhất 8 ký tự.",
        "Password updated successfully" => "Đã đặt lại mật khẩu.",
        _ => message
    };
}

/// <summary>
/// View model for login form
/// </summary>
public class LoginViewModel
{
    public string Username { get; set; } = null!;
    public string Password { get; set; } = null!;
    public bool RememberMe { get; set; }
}

public class ForgotPasswordViewModel
{
    [Required(ErrorMessage = "Nhập email.")]
    [EmailAddress(ErrorMessage = "Email không hợp lệ.")]
    public string Email { get; set; } = "";
}

public class ResetPasswordViewModel
{
    [Required(ErrorMessage = "Nhập email.")]
    [EmailAddress(ErrorMessage = "Email không hợp lệ.")]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "Nhập mã OTP.")]
    [RegularExpression(@"^\d{6}$", ErrorMessage = "Mã OTP gồm 6 chữ số.")]
    public string Code { get; set; } = "";

    [Required(ErrorMessage = "Nhập mật khẩu mới.")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Mật khẩu mới cần ít nhất 8 ký tự.")]
    [DataType(DataType.Password)]
    public string NewPassword { get; set; } = "";

    [Required(ErrorMessage = "Nhập lại mật khẩu mới.")]
    [DataType(DataType.Password)]
    [Compare(nameof(NewPassword), ErrorMessage = "Hai lần nhập mật khẩu mới chưa khớp.")]
    public string ConfirmPassword { get; set; } = "";
}
