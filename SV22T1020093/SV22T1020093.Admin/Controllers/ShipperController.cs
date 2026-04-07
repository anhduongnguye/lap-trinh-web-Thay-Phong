using LiteCommerce.Admin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020093.BusinessLayers;
using SV22T1020093.Models.Common;
using SV22T1020093.Models.Partner;
using System.Threading.Tasks;

namespace SV22T1020093.Admin.Controllers
{
    /// <summary>
    /// Cung cấp các chức năng liên quan đến người giao hàng
    /// </summary>
    [Authorize(Roles = WebUserRoles.Administrator + "," + WebUserRoles.Sales)]
    public class ShipperController : Controller
    {
        private const string SHIPPER_SEARCH = "ShipperSearch";

        /// <summary>
        /// Tìm kiếm và hiển thị ket quả tìm kiếm người giao hàng
        /// </summary>
        /// <returns></returns>
        public IActionResult Index()
        {
            var input = ApplicationContext.GetSessionData<PaginationSearchInput>(SHIPPER_SEARCH);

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
        /// Tim kiem va tra ve ket qua
        /// </summary>
        /// <param name="input"></param>
        /// <returns></returns>
        public async Task<IActionResult> Search(PaginationSearchInput input)
        {
            var result = await PartnerDataService.ListShippersAsync(input);
            ApplicationContext.SetSessionData(SHIPPER_SEARCH, input);

            return View(result);
        }

        /// <summary>
        /// Bổ sung người giao hàng mới vào hệ thống
        /// </summary>
        /// <returns></returns>
        public IActionResult Create()
        {
            ViewBag.Title = "Bổ sung người giao hàng";
            var model = new Shipper()
            {
                ShipperID = 0
            };

            return View("Edit", model);
        }

        /// <summary>
        /// Cập nhật thông tin người giao hàng
        /// </summary>
        /// <param name="id">Mã người giao hàng</param>
        /// <returns></returns>
        public async Task<IActionResult> Edit(int id)
        {
            ViewBag.Title = "Cập nhật thông tin người giao hàng";
            var model = await PartnerDataService.GetShipperAsync(id);
            if (model == null)
                return RedirectToAction("Index");

            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> SaveData(Shipper data)
        {
            try
            {
                //Kiểm tra dữ liệu đầu vào
                if (string.IsNullOrWhiteSpace(data.ShipperName))
                    ModelState.AddModelError(nameof(data.ShipperName), "Vui lòng nhập tên người giao hàng");
                if (string.IsNullOrWhiteSpace(data.Phone))
                    ModelState.AddModelError(nameof(data.Phone), "Vui lòng nhập số điện thoại");

                if (!ModelState.IsValid)
                    return RedirectToAction("Edit", data);

                if (data.ShipperID == 0)
                    await PartnerDataService.AddShipperAsync(data);
                else await PartnerDataService.UpdateShipperAsync(data);


                return RedirectToAction("Index");
            }
            catch (Exception e)
            {
                ModelState.AddModelError("Error", "Hệ thống đang bận, vui lòng thử lại sau !");
                return View("Edit", data);
            }
        }

        /// <summary>
        /// Xóa người giao hàng
        /// </summary>
        /// <param name="id">Mã người giao hàng cần xóa</param>
        /// <returns></returns>
        public async Task<IActionResult> Delete(int id)
        {
            //POST
            if (Request.Method == "POST")
            {
                await PartnerDataService.DeleteShipperAsync(id);
                return RedirectToAction("Index");
            }

            //GET
            var model = await PartnerDataService.GetShipperAsync(id);
            if (model == null)           
                return RedirectToAction("Index");
            ViewBag.CanDelete = !await PartnerDataService.IsUsedShipperAsync(id);
                
            return View(model);
        }
    }
}
