using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using SV22T1020093.BusinessLayers;
using SV22T1020093.Models.Sales;
using SV22T1020093.Shop;

namespace SV22T1020093.Shop.Controllers
{
    [Authorize(Roles = WebUserRoles.Customer)]
    public class OrderController : Controller
    {
        private const string ORDER_SEARCH = "ShopOrderSearch";

        private static int? CustomerId(ClaimsPrincipal user)
        {
            var u = user.GetUserData();
            if (u?.UserId == null || !int.TryParse(u.UserId, out int id))
                return null;
            return id;
        }

        public async Task<IActionResult> Checkout()
        {
            var cart = ShoppingCartService.GetShoppingCart();
            if (cart.Count == 0)
            {
                TempData["Error"] = "Giỏ hàng đang trống";
                return RedirectToAction("Index", "Cart");
            }
            ViewBag.Provinces = await ListProvincesAsync();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Checkout(string province, string address)
        {
            var cart = ShoppingCartService.GetShoppingCart();
            if (cart.Count == 0)
            {
                TempData["Error"] = "Giỏ hàng đang trống";
                return RedirectToAction("Index", "Cart");
            }

            int? customerId = CustomerId(User);
            if (customerId == null)
                return RedirectToAction("Login", "Account");

            if (string.IsNullOrWhiteSpace(province))
            {
                ModelState.AddModelError(nameof(province), "Vui lòng chọn tỉnh/thành");
                ViewBag.Provinces = await ListProvincesAsync();
                return View();
            }
            if (string.IsNullOrWhiteSpace(address))
            {
                ModelState.AddModelError(nameof(address), "Vui lòng nhập địa chỉ giao hàng");
                ViewBag.Provinces = await ListProvincesAsync();
                return View();
            }

            int orderID = await SalesDataService.AddOrderAsync(customerId.Value, province.Trim(), address.Trim());
            if (orderID <= 0)
            {
                ModelState.AddModelError("", "Không thể tạo đơn hàng");
                ViewBag.Provinces = await ListProvincesAsync();
                return View();
            }

            foreach (var item in cart)
            {
                item.OrderID = orderID;
                await SalesDataService.AddDetailAsync(item);
            }

            ShoppingCartService.ClearCart();
            TempData["Message"] = "Đặt hàng thành công.";
            return RedirectToAction("Detail", new { id = orderID });
        }

        [HttpGet]
        public async Task<IActionResult> MyOrders()
        {
            var input = ApplicationContext.GetSessionData<OrderSearchInput>(ORDER_SEARCH);
            if (input == null)
            {
                input = new OrderSearchInput
                {
                    Page = 1,
                    PageSize = ApplicationContext.PageSize,
                    SearchValue = "",
                    Status = 0
                };
            }
            input.CustomerID = CustomerId(User) ?? 0;
            if (input.Page < 1) input.Page = 1;
            if (input.PageSize <= 0) input.PageSize = ApplicationContext.PageSize;

            var result = await SalesDataService.ListOrdersAsync(input);
            ViewBag.StatusList = OrderStatusSelectList(input.Status);
            ViewBag.OrderResult = result;
            return View(input);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MyOrders(OrderSearchInput input)
        {
            input.CustomerID = CustomerId(User) ?? 0;
            if (input.Page < 1) input.Page = 1;
            if (input.PageSize <= 0) input.PageSize = ApplicationContext.PageSize;

            var result = await SalesDataService.ListOrdersAsync(input);
            ApplicationContext.SetSessionData(ORDER_SEARCH, input);
            ViewBag.StatusList = OrderStatusSelectList(input.Status);
            ViewBag.OrderResult = result;
            return View(input);
        }

        public async Task<IActionResult> Detail(int id)
        {
            int? customerId = CustomerId(User);
            var order = await SalesDataService.GetOrderAsync(id);
            if (order == null || customerId == null || order.CustomerID != customerId)
                return NotFound();

            var details = await SalesDataService.ListDetailsAsync(id);
            ViewBag.OrderDetails = details;
            return View(order);
        }

        private static List<SelectListItem> OrderStatusSelectList(OrderStatusEnum current)
        {
            int cur = (int)current;
            var list = new List<SelectListItem>
            {
                new SelectListItem { Value = "0", Text = "Tất cả trạng thái", Selected = cur == 0 },
                new SelectListItem { Value = ((int)OrderStatusEnum.New).ToString(), Text = "Chờ xác nhận", Selected = cur == (int)OrderStatusEnum.New },
                new SelectListItem { Value = ((int)OrderStatusEnum.Accepted).ToString(), Text = "Đã duyệt", Selected = cur == (int)OrderStatusEnum.Accepted },
                new SelectListItem { Value = ((int)OrderStatusEnum.Shipping).ToString(), Text = "Đang giao hàng", Selected = cur == (int)OrderStatusEnum.Shipping },
                new SelectListItem { Value = ((int)OrderStatusEnum.Completed).ToString(), Text = "Hoàn tất", Selected = cur == (int)OrderStatusEnum.Completed },
                new SelectListItem { Value = ((int)OrderStatusEnum.Rejected).ToString(), Text = "Bị từ chối", Selected = cur == (int)OrderStatusEnum.Rejected },
                new SelectListItem { Value = ((int)OrderStatusEnum.Cancelled).ToString(), Text = "Đã hủy", Selected = cur == (int)OrderStatusEnum.Cancelled }
            };
            return list;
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
