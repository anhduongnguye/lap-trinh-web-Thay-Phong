using LiteCommerce.Admin;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020093.BusinessLayers;
using SV22T1020093.Models.Security;


namespace SV22T1020093.Admin.Controllers
{
    /// <summary>
    /// Các chức năng liên quan đến tài khoản
    /// </summary>
    /// 
    /// 
    [Authorize]
    public class AccountController : Controller
    {
        /// <summary>
        /// Đăng nhập
        /// </summary>
        /// <returns></returns>

        [HttpGet]
        [AllowAnonymous]
        public IActionResult Login()
        {
            return View();
        }

        [HttpPost]
        [AllowAnonymous]
        public async Task<IActionResult> Login(string username, string password)
        {
            ViewBag.Username = username;

            // 1. Kiểm tra dữ liệu đầu vào cơ bản
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                ModelState.AddModelError("Error", "Vui lòng nhập đầy đủ email và mật khẩu.");
                return View();
            }

            // 2. Băm mật khẩu người dùng nhập vào bằng MD5 (giống lúc tạo nhân viên)
            string hashedPassword = CryptHelper.HashMD5(password);

            // 3. Gọi Service kiểm tra tài khoản từ database (truyền pass đã băm)
            var userAccount = await SecurityDataService.AuthorizeAsync(username, hashedPassword);

            // 4. Nếu không tìm thấy tài khoản hoặc sai pass
            if (userAccount == null)
            {
                ModelState.AddModelError("Error", "Tài khoản hoặc mật khẩu không chính xác.");
                return View();
            }

            var userData = new WebUserData()
            {
                UserId = userAccount.UserId,
                UserName = userAccount.UserName,
                DisplayName = userAccount.DisplayName,
                Email = userAccount.Email,
                Photo = userAccount.Photo,
                Roles = userAccount.RoleNames?.Split(',', StringSplitOptions.RemoveEmptyEntries)
                             .Select(r => r.Trim().ToLower()) // Thêm .ToLower() ở đây
                             .ToList() ?? new List<string>()
            };
            Console.WriteLine(userAccount.UserId);
            foreach (var item in userAccount.RoleNames.Split(",")) 
            {
                Console.WriteLine(item);
            }
            // 6. Tạo Principal và thực hiện ghi nhận Cookie đăng nhập
            var principal = userData.CreatePrincipal();
            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);

            return RedirectToAction("Index", "Home");
        }

        /// <summary>
        /// Đăng xuất
        /// </summary>
        /// <returns></returns>
        /// 
        [AllowAnonymous]
        public async Task<IActionResult> Logout()
        {
            HttpContext.Session.Clear();
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Login");

        }
        /// <summary>
        /// Đổi mật khẩu
        /// </summary>
        /// <returns></returns>
        [HttpGet]
        public IActionResult ChangePassword()
        {
            return View();
        }
        [HttpPost]
        public async Task<IActionResult> ChangePassword(string oldPassword, string newPassword, string confirmPassword)
        {
            // Lấy thông tin user đang đăng nhập
            var userData = User.GetUserData();

            if (userData == null)
                return RedirectToAction("Login");

            // 1. Validate dữ liệu
            if (string.IsNullOrWhiteSpace(oldPassword) ||
                string.IsNullOrWhiteSpace(newPassword) ||
                string.IsNullOrWhiteSpace(confirmPassword))
            {
                ModelState.AddModelError("", "Vui lòng nhập đầy đủ thông tin");
                return View();
            }

            // 2. Kiểm tra xác nhận mật khẩu
            if (newPassword != confirmPassword)
            {
                ModelState.AddModelError("", "Mật khẩu xác nhận không đúng");
                return View();
            }

            // 3. Kiểm tra mật khẩu cũ đúng
            var account = await SecurityDataService.AuthorizeAsync(userData.UserName, CryptHelper.HashMD5(oldPassword));
            if (account == null)
            {
                ModelState.AddModelError("", "Mật khẩu cũ không đúng");
                return View();
            }

            // 4. Đổi mật khẩu
            bool result = await SecurityDataService.ChangePasswordAsync(userData.UserName, newPassword);

            if (!result)
            {
                ModelState.AddModelError("", "Đổi mật khẩu thất bại");
                return View();
            }

            // 5. Thành công
            ViewBag.Success = "Đổi mật khẩu thành công";
            return View();
        }
    }
}
