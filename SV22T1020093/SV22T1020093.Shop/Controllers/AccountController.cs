using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using SV22T1020093.BusinessLayers;
using SV22T1020093.Models.Partner;
using SV22T1020093.Shop;

namespace SV22T1020093.Shop.Controllers
{
    public class AccountController : Controller
    {
        private static bool IsShopCustomer(WebUserData? u)
        {
            return u?.Roles?.Any(r => r.Equals(WebUserRoles.Customer, StringComparison.OrdinalIgnoreCase)) == true;
        }

        private static int? ParseCustomerId(WebUserData? u)
        {
            if (u?.UserId == null || !int.TryParse(u.UserId, out int id))
                return null;
            return id;
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> Register()
        {
            ViewBag.Provinces = await ListProvincesAsync();
            return View(new Customer { CustomerID = 0 });
        }

        [HttpPost]
        [AllowAnonymous]
        public async Task<IActionResult> Register(Customer data, string password, string confirmPassword)
        {
            if (string.IsNullOrWhiteSpace(data.CustomerName))
                ModelState.AddModelError(nameof(data.CustomerName), "Vui lòng nhập tên");
            if (string.IsNullOrWhiteSpace(data.Email))
                ModelState.AddModelError(nameof(data.Email), "Vui lòng nhập email");
            else if (!await PartnerDataService.ValidatelCustomerEmailAsync(data.Email, 0))
                ModelState.AddModelError(nameof(data.Email), "Email đã được sử dụng");
            if (string.IsNullOrWhiteSpace(data.Province))
                ModelState.AddModelError(nameof(data.Province), "Vui lòng chọn tỉnh/thành");
            if (string.IsNullOrWhiteSpace(password))
                ModelState.AddModelError("", "Vui lòng nhập mật khẩu");
            else if (password != confirmPassword)
                ModelState.AddModelError("", "Mật khẩu xác nhận không khớp");

            if (!ModelState.IsValid)
            {
                ViewBag.Provinces = await ListProvincesAsync();
                return View(data);
            }

            if (string.IsNullOrWhiteSpace(data.ContactName))
                data.ContactName = data.CustomerName;
            data.Phone ??= "";
            data.Address ??= "";
            data.IsLocked = false;
            data.Password = CryptHelper.HashMD5(password);

            await PartnerDataService.AddCustomerAsync(data);
            TempData["Message"] = "Đăng ký thành công. Vui lòng đăng nhập.";
            return RedirectToAction("Login");
        }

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

            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                ModelState.AddModelError("Error", "Vui lòng nhập email và mật khẩu.");
                return View();
            }

            string hashedPassword = CryptHelper.HashMD5(password);
            var userAccount = await SecurityDataService.AuthorizeAsync(username, hashedPassword);
            if (userAccount == null)
            {
                ModelState.AddModelError("Error", "Tài khoản hoặc mật khẩu không chính xác.");
                return View();
            }

            var roles = userAccount.RoleNames?.Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select(r => r.Trim().ToLower()).ToList() ?? new List<string>();
            if (!roles.Contains(WebUserRoles.Customer))
            {
                ModelState.AddModelError("Error", "Tài khoản này không dùng được cho cửa hàng.");
                return View();
            }

            var userData = new WebUserData
            {
                UserId = userAccount.UserId,
                UserName = userAccount.UserName,
                DisplayName = userAccount.DisplayName,
                Email = userAccount.Email,
                Photo = userAccount.Photo,
                Roles = roles
            };

            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, userData.CreatePrincipal());
            return RedirectToAction("Index", "Product");
        }

        [AllowAnonymous]
        public async Task<IActionResult> Logout()
        {
            HttpContext.Session.Clear();
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Login");
        }

        [AllowAnonymous]
        public IActionResult AccessDenied()
        {
            return View();
        }

        [Authorize(Roles = WebUserRoles.Customer)]
        [HttpGet]
        public async Task<IActionResult> Profile()
        {
            var userData = User.GetUserData();
            if (!IsShopCustomer(userData))
                return RedirectToAction("AccessDenied");

            int? cid = ParseCustomerId(userData);
            if (cid == null)
                return RedirectToAction("Login");

            var model = await PartnerDataService.GetCustomerAsync(cid.Value);
            if (model == null)
                return RedirectToAction("Login");

            model.Password = null;
            ViewBag.Provinces = await ListProvincesAsync();
            return View(model);
        }

        [Authorize(Roles = WebUserRoles.Customer)]
        [HttpPost]
        public async Task<IActionResult> Profile(Customer data)
        {
            var userData = User.GetUserData();
            if (!IsShopCustomer(userData))
                return RedirectToAction("AccessDenied");

            int? cid = ParseCustomerId(userData);
            if (cid == null || data.CustomerID != cid.Value)
                return RedirectToAction("Login");

            if (string.IsNullOrWhiteSpace(data.CustomerName))
                ModelState.AddModelError(nameof(data.CustomerName), "Vui lòng nhập tên");
            if (string.IsNullOrWhiteSpace(data.Email))
                ModelState.AddModelError(nameof(data.Email), "Vui lòng nhập email");
            else if (!await PartnerDataService.ValidatelCustomerEmailAsync(data.Email, data.CustomerID))
                ModelState.AddModelError(nameof(data.Email), "Email đã được sử dụng");
            if (string.IsNullOrWhiteSpace(data.Province))
                ModelState.AddModelError(nameof(data.Province), "Vui lòng chọn tỉnh/thành");

            if (!ModelState.IsValid)
            {
                ViewBag.Provinces = await ListProvincesAsync();
                return View(data);
            }

            if (string.IsNullOrWhiteSpace(data.ContactName))
                data.ContactName = data.CustomerName;
            data.Phone ??= "";
            data.Address ??= "";

            await PartnerDataService.UpdateCustomerAsync(data);

            var fresh = await PartnerDataService.GetCustomerAsync(data.CustomerID);
            if (fresh != null)
            {
                var newPrincipal = new WebUserData
                {
                    UserId = fresh.CustomerID.ToString(),
                    UserName = fresh.Email,
                    DisplayName = fresh.CustomerName,
                    Email = fresh.Email,
                    Photo = "",
                    Roles = userData!.Roles
                }.CreatePrincipal();
                await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, newPrincipal);
            }

            ViewBag.Success = "Đã cập nhật thông tin.";
            ViewBag.Provinces = await ListProvincesAsync();
            return View(data);
        }

        [Authorize(Roles = WebUserRoles.Customer)]
        [HttpGet]
        public IActionResult ChangePassword()
        {
            if (!IsShopCustomer(User.GetUserData()))
                return RedirectToAction("AccessDenied");
            return View();
        }

        [Authorize(Roles = WebUserRoles.Customer)]
        [HttpPost]
        public async Task<IActionResult> ChangePassword(string oldPassword, string newPassword, string confirmPassword)
        {
            var userData = User.GetUserData();
            if (!IsShopCustomer(userData))
                return RedirectToAction("AccessDenied");

            if (string.IsNullOrWhiteSpace(oldPassword) || string.IsNullOrWhiteSpace(newPassword) ||
                string.IsNullOrWhiteSpace(confirmPassword))
            {
                ModelState.AddModelError("", "Vui lòng nhập đầy đủ thông tin");
                return View();
            }
            if (newPassword != confirmPassword)
            {
                ModelState.AddModelError("", "Mật khẩu xác nhận không đúng");
                return View();
            }

            var account = await SecurityDataService.AuthorizeAsync(userData!.UserName!, CryptHelper.HashMD5(oldPassword));
            if (account == null)
            {
                ModelState.AddModelError("", "Mật khẩu cũ không đúng");
                return View();
            }

            bool ok = await SecurityDataService.ChangePasswordAsync(userData.UserName!, newPassword);
            if (!ok)
            {
                ModelState.AddModelError("", "Đổi mật khẩu thất bại");
                return View();
            }

            ViewBag.Success = "Đổi mật khẩu thành công";
            return View();
        }

        private static async Task<List<SelectListItem>> ListProvincesAsync()
        {
            var list = new List<SelectListItem> { new SelectListItem { Value = "", Text = "-- Chọn tỉnh/thành --" } };
            var provinces = await DictionaryDataService.ListProvincesAsync();
            foreach (var p in provinces)
                list.Add(new SelectListItem { Value = p.ProvinceName, Text = p.ProvinceName });
            return list;
        }
    }
}
