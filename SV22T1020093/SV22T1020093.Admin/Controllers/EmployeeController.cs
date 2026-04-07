using LiteCommerce.Admin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020093.BusinessLayers;
using SV22T1020093.Models.Common;
using SV22T1020093.Models.HR;
using System.Threading.Tasks;

namespace SV22T1020093.Admin.Controllers
{
    /// <summary>
    /// Cung cấp các chức năng liên quan đến nhân viên
    /// </summary>
    /// 
    /// 
    [Authorize(Roles = WebUserRoles.Administrator + "," + WebUserRoles.DataManager)]
    public class EmployeeController : Controller
    {
        private const string EMPLOYEE_SEARCH = "EmployeeSearch";

        /// <summary>
        /// Tìm kiếm và hiển thị danh sách nhân viên
        /// </summary>
        /// <returns></returns>
        public IActionResult Index()
        {
            var input = ApplicationContext.GetSessionData<PaginationSearchInput>(EMPLOYEE_SEARCH);

            if (input == null)
                input = new PaginationSearchInput()
                {
                    Page = 1,
                    PageSize = ApplicationContext.PageSize,
                    SearchValue = ""
                };

            return View(input);
        }

        /// <summary>
        /// Tìm kiếm và trả về kết quả tìm kiếm nhân viên
        /// </summary>
        /// <param name="input"></param>
        /// <returns></returns>
        public async Task<IActionResult> Search(PaginationSearchInput input)
        {
            var result = await HRDataService.ListEmployeesAsync(input);
            ApplicationContext.SetSessionData(EMPLOYEE_SEARCH, input);

            return View(result);
        }

        /// <summary>
        /// Bổ sung nhân viên
        /// </summary>
        /// <returns></returns>
        public IActionResult Create()
        {
            ViewBag.Title = "Bổ sung nhân viên";
            var model = new Employee()
            {
                EmployeeID = 0,
                IsWorking = true
            };
            return View("Edit", model);
        }

        public async Task<IActionResult> Edit(int id)
        {
            ViewBag.Title = "Cập nhật thông tin nhân viên";
            var model = await HRDataService.GetEmployeeAsync(id);
            if (model == null)
                return RedirectToAction("Index");

            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> SaveData(Employee data, IFormFile? uploadPhoto, string[] SelectedRoles, string? Password, string? ConfirmPassword)
        {
            try
            {
                ViewBag.Title = data.EmployeeID == 0 ? "Bổ sung nhân viên" : "Cập nhật thông tin nhân viên";

                // 1. KIỂM TRA DỮ LIỆU ĐẦU VÀO CƠ BẢN
                if (string.IsNullOrWhiteSpace(data.FullName))
                    ModelState.AddModelError(nameof(data.FullName), "Vui lòng nhập họ tên nhân viên");

                if (string.IsNullOrWhiteSpace(data.Email))
                    ModelState.AddModelError(nameof(data.Email), "Vui lòng nhập email nhân viên");
                else if (!await HRDataService.ValidateEmployeeEmailAsync(data.Email, data.EmployeeID))
                    ModelState.AddModelError(nameof(data.Email), "Email đã được sử dụng bởi nhân viên khác");

                // 2. XỬ LÝ MẬT KHẨU (Chỉ chạy khi tạo mới ID == 0)
                if (data.EmployeeID == 0)
                {
                    if (string.IsNullOrEmpty(Password))
                        ModelState.AddModelError(string.Empty, "Vui lòng nhập mật khẩu cho tài khoản mới");
                    else if (Password != ConfirmPassword)
                        ModelState.AddModelError(string.Empty, "Mật khẩu xác nhận không trùng khớp");

                    if (ModelState.IsValid)
                        data.Password = CryptHelper.HashMD5(Password); // Tạo mới thì Hash mật khẩu
                }

                if (!ModelState.IsValid)
                    return View("Edit", data);

                // 3. XỬ LÝ PHÂN QUYỀN (Chỉ chạy khi tạo mới ID == 0)
                if (data.EmployeeID == 0)
                {
                    data.RoleNames = SelectedRoles?.Length > 0 ? string.Join(",", SelectedRoles) : "";
                }

                // 4. XỬ LÝ UPLOAD ẢNH
                if (uploadPhoto != null)
                {
                    var fileName = $"{Guid.NewGuid()}{Path.GetExtension(uploadPhoto.FileName)}";
                    var filePath = Path.Combine(ApplicationContext.WWWRootPath, "images/employees", fileName);
                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        await uploadPhoto.CopyToAsync(stream);
                    }
                    data.Photo = fileName;
                }

                // 5. CHUẨN HÓA DỮ LIỆU CHUỖI RỖNG
                data.Address ??= "";
                data.Phone ??= "";
                data.Photo ??= "nophoto.png";

                // 6. LƯU DỮ LIỆU VÀO DATABASE
                if (data.EmployeeID == 0)
                    await HRDataService.AddEmployeeAsync(data);
                else
                    await HRDataService.UpdateEmployeeAsync(data);

                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                // TODO: Ghi log lỗi tại đây
                ModelState.AddModelError(string.Empty, "Hệ thống đang bận hoặc dữ liệu không hợp lệ. Vui lòng thử lại sau.");
                return View("Edit", data);
            }
        }
        /// <summary>
        /// Xóa nhân viên
        /// </summary>
        /// <param name="id">Mã nhân viên cần xóa</param>
        /// <returns></returns>
        public async Task<IActionResult> Delete(int id)
        {
            //POST
            if (Request.Method == "POST")
            {
                await HRDataService.DeleteEmployeeAsync(id);
                return RedirectToAction("Index");
            }

            //GET
            var model = await HRDataService.GetEmployeeAsync(id);
            if (model == null)
            {
                return RedirectToAction("Index");
            }

            ViewBag.CanDelete = !await HRDataService.IsUsedEmployeeAsync(id);

            return View(model);
        }

        /// <summary>
        /// Đổi mật khẩu cho nhân viên
        /// </summary>
        /// <param name="id">Mã nhân viên cần đổi mật khẩu</param>
        /// <returns></returns>
        public IActionResult ChangePassword(int id)
        {
            ViewBag.Title = "Đổi mật khẩu nhân viên";
            return View();
        }

        /// <summary>
        /// Phân quyền cho nhân viên
        /// </summary>
        /// <param name="id">Mã nhân viên cần phân quyền</param>
        /// <returns></returns>
        public IActionResult ChangeRole(int id)
        {
            ViewBag.Title = "Thay đổi quyền hạn nhân viên";
            return View();
        }
    }
}
