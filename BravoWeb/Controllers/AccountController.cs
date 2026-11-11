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

        public AccountController(UserAuthenticationService auth)
        {
            _auth = auth;
        }

        [HttpGet]
        public IActionResult ChangePassword()
        {
            return View(new ChangePasswordViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var userId = User.GetUserId();
            if (userId == null)
                return RedirectToAction("Login", "Auth");

            var result = await _auth.UpdatePasswordAsync(userId.Value, model.CurrentPassword, model.NewPassword);
            if (!result.Success)
            {
                ModelState.AddModelError(string.Empty, Translate(result.Message));
                return View(model);
            }

            TempData["Notice"] = "Đã đổi mật khẩu.";
            return RedirectToAction(nameof(ChangePassword));
        }

        private static string Translate(string message) => message switch
        {
            "Current and new passwords are required" => "Nhập đủ mật khẩu hiện tại và mật khẩu mới.",
            "New password must be at least 8 characters" => "Mật khẩu mới cần ít nhất 8 ký tự.",
            "User not found" => "Không tìm thấy tài khoản.",
            "Current password is incorrect" => "Mật khẩu hiện tại không đúng.",
            _ => message
        };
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
}
