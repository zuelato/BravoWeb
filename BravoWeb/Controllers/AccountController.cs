using System.ComponentModel.DataAnnotations;
using System.Threading.Tasks;
using BravoWeb.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BravoWeb.Controllers
{
    [Authorize]
    public class AccountController : Controller
    {
        private readonly UserAuthenticationService _auth;
        private readonly PasswordResetService _resets;
        private readonly SmtpSettingsStore _smtp;

        public AccountController(UserAuthenticationService auth, PasswordResetService resets, SmtpSettingsStore smtp)
        {
            _auth = auth;
            _resets = resets;
            _smtp = smtp;
        }

        [HttpGet]
        public async Task<IActionResult> ChangePassword(int? reset, string? step)
        {
            return View(await Page(reset, step));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword([Bind(Prefix = "Password")] ChangePasswordViewModel model)
        {
            if (!ModelState.IsValid)
                return View(await Page(password: model));

            var userId = User.GetUserId();
            if (userId == null)
                return RedirectToAction("Login", "Auth");

            var result = await _auth.UpdatePasswordAsync(userId.Value, model.CurrentPassword, model.NewPassword);
            if (!result.Success)
            {
                ModelState.AddModelError(string.Empty, Translate(result.Message));
                return View(await Page(password: model));
            }

            TempData["Notice"] = "Đã đổi mật khẩu.";
            return RedirectToAction(nameof(ChangePassword));
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind(Prefix = "Create")] CreateAccountViewModel model)
        {
            if (!ModelState.IsValid)
                return View(nameof(ChangePassword), await Page(create: model));

            var result = await _auth.CreateUserAsync(model.Username, model.Email, model.Password, model.Role);
            if (!result.Success)
            {
                ModelState.AddModelError(string.Empty, Translate(result.Message));
                return View(nameof(ChangePassword), await Page(create: model));
            }

            TempData["Notice"] = "Đã tạo tài khoản " + result.User!.Username + ".";
            return RedirectToAction(nameof(ChangePassword));
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveSmtp([Bind(Prefix = "Smtp")] SmtpSettingsViewModel model)
        {
            if (string.IsNullOrWhiteSpace(model.From) && string.IsNullOrWhiteSpace(model.User))
                ModelState.AddModelError("Smtp.From", "Nhập email người gửi.");

            if (!ModelState.IsValid)
                return View(nameof(ChangePassword), await Page(smtp: model));

            _smtp.Save(new SmtpSettings
            {
                Host = model.Host,
                Port = model.Port,
                User = model.User ?? "",
                Password = model.Password ?? "",
                From = model.From ?? "",
                EnableSsl = model.EnableSsl
            });
            TempData["Notice"] = "Đã lưu máy chủ gửi thư. Bấm Gửi OTP để nhận mã.";
            return RedirectToAction(nameof(ChangePassword));
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RequestReset([Bind(Prefix = "Reset")] SendResetViewModel model)
        {
            var actorId = User.GetUserId();
            if (actorId == null)
                return RedirectToAction("Login", "Auth");

            var result = await _resets.RequestAdminResetAsync(actorId.Value, model.UserId);
            if (!result.Ok)
            {
                ModelState.AddModelError(string.Empty, Translate(result.Message));
                return View(nameof(ChangePassword), await Page(reset: model.UserId, step: "otp"));
            }

            TempData["Notice"] = Translate(result.Message);
            return RedirectToAction(nameof(ChangePassword), new { reset = model.UserId, step = "otp" });
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmReset([Bind(Prefix = "Confirm")] ConfirmResetViewModel model)
        {
            if (!ModelState.IsValid)
                return View(nameof(ChangePassword), await Page(reset: model.UserId, step: "otp"));

            var actorId = User.GetUserId();
            if (actorId == null)
                return RedirectToAction("Login", "Auth");

            var result = await _resets.ConfirmAdminResetAsync(actorId.Value, model.UserId, model.Code);
            if (!result.Success)
            {
                ModelState.AddModelError(string.Empty, Translate(result.Message));
                return View(nameof(ChangePassword), await Page(reset: model.UserId, step: "otp"));
            }

            return RedirectToAction(nameof(ChangePassword), new { reset = model.UserId, step = "password" });
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApplyReset([Bind(Prefix = "Apply")] ApplyResetViewModel model)
        {
            if (!ModelState.IsValid)
                return View(nameof(ChangePassword), await Page(reset: model.UserId, step: "password"));

            var actorId = User.GetUserId();
            if (actorId == null)
                return RedirectToAction("Login", "Auth");

            var result = await _resets.ApplyAdminResetAsync(actorId.Value, model.UserId, model.NewPassword);
            if (!result.Success)
            {
                ModelState.AddModelError(string.Empty, Translate(result.Message));
                return View(nameof(ChangePassword), await Page(reset: model.UserId, step: "password"));
            }

            TempData["Notice"] = "Đã đặt lại mật khẩu. Mật khẩu mới không được hiển thị lại.";
            return RedirectToAction(nameof(ChangePassword));
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CancelReset([Bind(Prefix = "Cancel")] SendResetViewModel model)
        {
            var actorId = User.GetUserId();
            if (actorId != null)
                await _resets.CancelAdminResetAsync(actorId.Value, model.UserId);

            return RedirectToAction(nameof(ChangePassword));
        }

        private async Task<AccountPageViewModel> Page(
            int? reset = null,
            string? step = null,
            ChangePasswordViewModel? password = null,
            CreateAccountViewModel? create = null,
            SmtpSettingsViewModel? smtp = null)
        {
            var isAdmin = User.IsAdmin();
            var actorId = User.GetUserId();
            var resetStep = "";
            if (isAdmin && reset != null && actorId != null)
            {
                var verified = await _resets.IsAdminResetVerified(actorId.Value, reset.Value);
                resetStep = step == "password" && verified ? "password" : "otp";
            }

            var mail = _smtp.Current();
            var smtpForm = smtp ?? new SmtpSettingsViewModel
            {
                Host = string.IsNullOrWhiteSpace(mail.Host) ? "smtp.gmail.com" : mail.Host,
                Port = mail.Port is > 0 and <= 65535 ? mail.Port : 587,
                User = mail.User,
                From = string.IsNullOrWhiteSpace(mail.From) ? mail.User : mail.From,
                EnableSsl = mail.EnableSsl
            };
            smtpForm.Password = "";
            smtpForm.HasPassword = !string.IsNullOrEmpty(mail.Password);

            return new AccountPageViewModel
            {
                IsAdmin = isAdmin,
                Password = password ?? new ChangePasswordViewModel(),
                Create = create ?? new CreateAccountViewModel(),
                Smtp = smtpForm,
                MailReady = mail.IsReady,
                Accounts = isAdmin ? await _auth.ListAccountsAsync() : new List<AccountSummary>(),
                ResetTargetId = isAdmin ? reset : null,
                ResetStep = resetStep
            };
        }

        private static string Translate(string message) => message switch
        {
            "Current and new passwords are required" => "Nhập đủ mật khẩu hiện tại và mật khẩu mới.",
            "New password must be at least 8 characters" => "Mật khẩu mới cần ít nhất 8 ký tự.",
            "User not found" => "Không tìm thấy tài khoản.",
            "Current password is incorrect" => "Mật khẩu hiện tại không đúng.",
            "Username is required" => "Nhập tên đăng nhập.",
            "Email is required" => "Nhập email.",
            "Password must be at least 8 characters" => "Mật khẩu cần ít nhất 8 ký tự.",
            "Username already exists" => "Tên đăng nhập đã được dùng.",
            "Email already exists" => "Email đã được dùng.",
            "Role is invalid" => "Chỉ được chọn Quản trị viên hoặc Biên tập viên.",
            "User created successfully" => "Đã tạo tài khoản.",
            PasswordResetService.SentToActor => "Mã OTP 6 số đã được gửi tới email của bạn.",
            PasswordResetService.SmtpMissing => "Chưa cấu hình SMTP. Điền máy chủ gửi thư trong mục Gửi email OTP.",
            PasswordResetService.SendFailed => "Không gửi được email. Kiểm tra máy chủ SMTP.",
            PasswordResetService.CodeInvalid => "Mã OTP không đúng.",
            PasswordResetService.CodeExpired => "Mã OTP đã hết hạn.",
            PasswordResetService.CodeAccepted => "Mã OTP đúng. Nhập mật khẩu mới.",
            PasswordResetService.AdminOnly => "Chỉ quản trị viên mới đặt lại mật khẩu tài khoản khác.",
            PasswordResetService.AdminTargetBlocked => "Không đặt lại mật khẩu của quản trị viên khác. Người đó dùng quên mật khẩu với email của chính họ.",
            "Account is inactive" => "Tài khoản này đang bị khóa.",
            _ => message
        };
    }

    public class AccountPageViewModel
    {
        public bool IsAdmin { get; set; }
        public ChangePasswordViewModel Password { get; set; } = new();
        public CreateAccountViewModel Create { get; set; } = new();
        public SmtpSettingsViewModel Smtp { get; set; } = new();
        public bool MailReady { get; set; }
        public List<AccountSummary> Accounts { get; set; } = new();
        public int? ResetTargetId { get; set; }
        public string ResetStep { get; set; } = "";
    }

    public class ChangePasswordViewModel
    {
        [Required(ErrorMessage = "Nhập mật khẩu hiện tại.")]
        [DataType(DataType.Password)]
        [Display(Name = "Mật khẩu hiện tại")]
        public string CurrentPassword { get; set; } = "";

        [Required(ErrorMessage = "Nhập mật khẩu mới.")]
        [StringLength(100, MinimumLength = 8, ErrorMessage = "Mật khẩu mới cần ít nhất 8 ký tự.")]
        [DataType(DataType.Password)]
        [Display(Name = "Mật khẩu mới")]
        public string NewPassword { get; set; } = "";

        [Required(ErrorMessage = "Nhập lại mật khẩu mới.")]
        [DataType(DataType.Password)]
        [Display(Name = "Nhập lại mật khẩu mới")]
        [Compare(nameof(NewPassword), ErrorMessage = "Hai lần nhập mật khẩu mới chưa khớp.")]
        public string ConfirmPassword { get; set; } = "";
    }

    public class CreateAccountViewModel
    {
        [Required(ErrorMessage = "Nhập tên đăng nhập.")]
        [StringLength(100)]
        [Display(Name = "Tên đăng nhập")]
        public string Username { get; set; } = "";

        [Required(ErrorMessage = "Nhập email.")]
        [EmailAddress(ErrorMessage = "Email không hợp lệ.")]
        [Display(Name = "Email")]
        public string Email { get; set; } = "";

        [Required(ErrorMessage = "Nhập mật khẩu.")]
        [StringLength(100, MinimumLength = 8, ErrorMessage = "Mật khẩu cần ít nhất 8 ký tự.")]
        [DataType(DataType.Password)]
        [Display(Name = "Mật khẩu ban đầu")]
        public string Password { get; set; } = "";

        [Required(ErrorMessage = "Nhập lại mật khẩu.")]
        [DataType(DataType.Password)]
        [Compare(nameof(Password), ErrorMessage = "Hai lần nhập mật khẩu chưa khớp.")]
        [Display(Name = "Nhập lại mật khẩu")]
        public string ConfirmPassword { get; set; } = "";

        [Required]
        [Display(Name = "Quyền")]
        public string Role { get; set; } = "Editor";
    }

    public class SmtpSettingsViewModel
    {
        [Required(ErrorMessage = "Nhập máy chủ SMTP.")]
        [Display(Name = "Máy chủ")]
        public string Host { get; set; } = "";

        [Range(1, 65535, ErrorMessage = "Cổng SMTP không hợp lệ.")]
        [Display(Name = "Cổng")]
        public int Port { get; set; } = 587;

        [Display(Name = "Tài khoản")]
        public string? User { get; set; }

        [DataType(DataType.Password)]
        [Display(Name = "Mật khẩu ứng dụng")]
        public string? Password { get; set; }

        [EmailAddress(ErrorMessage = "Email người gửi không hợp lệ.")]
        [Display(Name = "Email người gửi")]
        public string? From { get; set; }

        [Display(Name = "Bật SSL")]
        public bool EnableSsl { get; set; } = true;

        public bool HasPassword { get; set; }
    }

    public class SendResetViewModel
    {
        public int UserId { get; set; }
    }

    public class ApplyResetViewModel
    {
        public int UserId { get; set; }

        [Required(ErrorMessage = "Nhập mật khẩu mới.")]
        [StringLength(100, MinimumLength = 8, ErrorMessage = "Mật khẩu cần ít nhất 8 ký tự.")]
        [DataType(DataType.Password)]
        public string NewPassword { get; set; } = "";

        [Required(ErrorMessage = "Nhập lại mật khẩu mới.")]
        [DataType(DataType.Password)]
        [Compare(nameof(NewPassword), ErrorMessage = "Hai lần nhập mật khẩu chưa khớp.")]
        public string ConfirmPassword { get; set; } = "";
    }

    public class ConfirmResetViewModel
    {
        public int UserId { get; set; }

        [Required(ErrorMessage = "Nhập mã OTP.")]
        [RegularExpression(@"^\d{6}$", ErrorMessage = "Mã OTP gồm 6 chữ số.")]
        public string Code { get; set; } = "";
    }
}
