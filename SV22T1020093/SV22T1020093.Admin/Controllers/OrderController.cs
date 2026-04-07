using LiteCommerce.Admin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using SV22T1020093.BusinessLayers;
using SV22T1020093.Models.Catalog;
using SV22T1020093.Models.Common;
using SV22T1020093.Models.Sales;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;

namespace SV22T1020093.Admin.Controllers
{
    /// <summary>
    /// Các chức năng liên quan đến nghiệp vụ bán hàng
    /// </summary>
    [Authorize(Roles = WebUserRoles.Administrator + "," + WebUserRoles.Sales)]
    public class OrderController : Controller
    {
        private const string ORDER_SEARCH = "OrderSearch";
        private const string PRODUCT_SEARCH = "SearchProductToSale";

        /// <summary>
        /// Nhập đầu vào tìm kiếm và kết quả tìm kiếm đơn hàng
        /// </summary>
        /// <returns></returns>
        public IActionResult Index()
        {
            var input = ApplicationContext.GetSessionData<OrderSearchInput>(ORDER_SEARCH);
            if (input == null)
                input = new OrderSearchInput()
                {
                    Status = 0,
                    DateFrom = null,
                    DateTo = null,
                    Page = 1,
                    PageSize = ApplicationContext.PageSize,
                    SearchValue = ""
                };

            return View(input);
        }

        /// <summary>
        /// Tìm kiếm đơn hàng 
        /// </summary>
        /// <returns></returns>
        public async Task<IActionResult> Search(OrderSearchInput input)
        {
            // Hàm parse dùng chung (Parse date về lại)
            DateTime? ParseDate(string key)
            {
                if (!Request.HasFormContentType || !Request.Form.ContainsKey(key))
                    return null;

                var raw = Request.Form[key].ToString();

                if (string.IsNullOrWhiteSpace(raw))
                    return null;

                string[] formats = { "dd/MM/yyyy", "yyyy-MM-dd" };

                if (DateTime.TryParseExact(raw, formats,
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out var date))
                {
                    return date;
                }

                return null;
            }

            var dateFrom = ParseDate("DateFrom");
            var dateTo = ParseDate("DateTo");

            if (dateFrom.HasValue)
                input.DateFrom = dateFrom;

            if (dateTo.HasValue)
                input.DateTo = dateTo;

            var result = await SalesDataService.ListOrdersAsync(input);
            ApplicationContext.SetSessionData(ORDER_SEARCH, input);

            return PartialView(result);
        }

        //public async Task<IActionResult> Search(OrderSearchInput input)
        //{
        //    var result = await SalesDataService.ListOrdersAsync(input); 
        //    ApplicationContext.SetSessionData(ORDER_SEARCH, input); 

        //    return PartialView(result);
        //}

        /// <summary>
        /// Giao diện gồm các chức năng hỗ trợ cho nghiệp vụ tạo đơn hàng mới
        /// </summary>
        /// <returns></returns>
        public IActionResult Create()
        {
            var input = ApplicationContext.GetSessionData<ProductSearchInput>(PRODUCT_SEARCH);
            if (input == null)
                input = new ProductSearchInput()
                {
                    Page = 1,
                    PageSize = 3
                };

            return View(input);
        }

        /// <summary>
        /// Tìm kiếm và hiển thị danh sách sản phẩm để add vào giỏ
        /// </summary>
        /// <param name="input"></param>
        /// <returns></returns>
        public async Task<IActionResult> SearchProduct(ProductSearchInput input)
        {
            var result = await CatalogDataService.ListProductsAsync(input);
            ApplicationContext.SetSessionData(PRODUCT_SEARCH, input);

            return View(result);
        }

        /// <summary>
        /// Hiển thị giỏ hàng
        /// </summary>
        /// <returns></returns>
        public IActionResult ShowCart()
        {
            var cart = ShoppingCartService.GetShoppingCart();
            return View(cart);
        }

        /// <summary>
        /// Thêm 1 mặt hàng vào giỏ
        /// </summary>
        /// <param name="productID"></param>
        /// <param name="quantity"></param>
        /// <param name="price"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> AddCartItem(int productID, int quantity, decimal price)
        {
            //Xử lý dữ liệu đầu vào
            if (quantity <= 0) return Json(new ApiResult(0, "Số lượng không hợp lệ"));
            if (price < 0) return Json(new ApiResult(0, "Giá bán không hợp lệ"));

            var product = await CatalogDataService.GetProductAsync(productID);
            if (product == null) return Json(new ApiResult(0, "Mặt hàng không tồn tại"));

            if (!product.IsSelling) return Json(new ApiResult(0, "Mặt hàng này hiện đã ngưng bán"));

            //Add vào giỏ
            ShoppingCartService.AddCartItem(new OrderDetailViewInfo()
            {
                ProductID = productID,
                Quantity = quantity,
                SalePrice = price,
                ProductName = product.ProductName,
                Unit = product.Unit,
                Photo = product.Photo ?? "nophoto.png"
            });

            return Json(new ApiResult(1));
        }

        /// <summary>
        /// Cập nhật thông tin (số lượng, giá bán) của một mặt hàng trong một giỏ hàng hoặc một đơn hàng
        /// </summary>
        /// <param name="id">0: Cập nhật cho giỏ hàng, khác 0: Mã đơn hàng cần xử lý</param>
        /// <param name="productId">Mã mặt hàng</param>
        /// <returns></returns>
        public async Task<IActionResult> EditCartItem(int id = 0, int productId = 0)
        {
            OrderDetailViewInfo? item;
            if (id > 0)
                item = await SalesDataService.GetDetailAsync(id, productId);
            else
                item = ShoppingCartService.GetCartItem(productId);

            if (item == null)
                return Content("Không tìm thấy mặt hàng.");

            item.OrderID = id;
            return PartialView(item); //View không dùng layout
        }

        public async Task<IActionResult> UpdateCartItem(int orderID, int productID, int quantity, decimal salePrice)
        {
            if (productID <= 0) return Json(new ApiResult(0, "Mặt hàng không hợp lệ"));
            if (quantity <= 0) return Json(new ApiResult(0, "Số lượng không hợp lệ"));
            if (salePrice < 0) return Json(new ApiResult(0, "Giá bán không hợp lệ"));

            if (orderID > 0)
            {
                var order = await SalesDataService.GetOrderAsync(orderID);
                if (order == null) return Json(new ApiResult(0, "Đơn hàng không tồn tại"));
                if (order.Status != OrderStatusEnum.New)
                    return Json(new ApiResult(0, "Chỉ được chỉnh sửa chi tiết khi đơn hàng đang chờ xác nhận"));

                var ok = await SalesDataService.UpdateDetailAsync(new OrderDetail()
                {
                    OrderID = orderID,
                    ProductID = productID,
                    Quantity = quantity,
                    SalePrice = salePrice
                });
                if (!ok) return Json(new ApiResult(0, "Không thể cập nhật mặt hàng trong đơn hàng"));
            }
            else
            {
                ShoppingCartService.UpdateCartItem(productID, quantity, salePrice);
            }
            return Json(new ApiResult(1));
        }

        /// <summary>
        /// Xóa một mặt hàng khỏi giỏ hàng hoặc đơn hàng
        /// </summary>
        /// <param name="productId">Mã mặt hàng</param>
        /// <returns></returns>
        public async Task<IActionResult> DeleteCartItem(int id = 0, int productId = 0)
        {
            //POST
            if (Request.Method == "POST")
            {
                if (id > 0)
                {
                    var order = await SalesDataService.GetOrderAsync(id);
                    if (order == null) return Json(new ApiResult(0, "Đơn hàng không tồn tại"));
                    if (order.Status != OrderStatusEnum.New)
                        return Json(new ApiResult(0, "Chỉ được xóa chi tiết khi đơn hàng đang chờ xác nhận"));

                    var ok = await SalesDataService.DeleteDetailAsync(id, productId);
                    if (!ok) return Json(new ApiResult(0, "Không thể xóa mặt hàng khỏi đơn hàng"));
                }
                else
                {
                    ShoppingCartService.RemoveCartItem(productId);
                }
                return Json(new ApiResult(1));
            }

            //GET
            OrderDetailViewInfo? item;
            if (id > 0)
                item = await SalesDataService.GetDetailAsync(id, productId);
            else
                item = ShoppingCartService.GetCartItem(productId);

            if (item == null)
                return Content("Không tìm thấy mặt hàng.");

            item.OrderID = id;
            return PartialView(item);
        }

        /// <summary>
        /// Xóa giỏ hàng
        /// </summary>
        /// <returns></returns>
        public IActionResult ClearCart()
        {
            if (Request.Method == "POST")
            {
                ShoppingCartService.ClearCart();
                return Json(new ApiResult(1));
            }


            return PartialView();
        }

        public async Task<IActionResult> CreateOrder(int customerID = 0, string province = "", string address = "")
        {
            // 1. Kiểm tra giỏ hàng
            var cart = ShoppingCartService.GetShoppingCart();
            if (cart == null || cart.Count == 0)
            {
                return Json(new ApiResult(0, "Giỏ hàng đang trống, không lập được đơn hàng"));
            }

            // 2. Kiểm tra customerID
            if (customerID <= 0)
            {
                return Json(new ApiResult(0, "Khách hàng không hợp lệ"));
            }

            // 3. Kiểm tra province
            if (string.IsNullOrWhiteSpace(province))
            {
                return Json(new ApiResult(0, "Vui lòng chọn tỉnh/thành"));
            }

            // 4. Kiểm tra address
            if (string.IsNullOrWhiteSpace(address))
            {
                return Json(new ApiResult(0, "Vui lòng nhập địa chỉ giao hàng"));
            }

            // (Optional) Giới hạn độ dài để tránh dữ liệu quá dài
            if (address.Length > 255)
            {
                return Json(new ApiResult(0, "Địa chỉ không được vượt quá 255 ký tự"));
            }

            // 5. Tạo đơn hàng
            int orderID = await SalesDataService.AddOrderAsync(customerID, province.Trim(), address.Trim());

            if (orderID <= 0)
            {
                return Json(new ApiResult(0, "Không thể tạo đơn hàng"));
            }

            // 6. Thêm chi tiết đơn hàng
            foreach (var item in cart)
            {
                if (item.Quantity <= 0)
                {
                    return Json(new ApiResult(0, "Sản phẩm có số lượng không hợp lệ"));
                }

                item.OrderID = orderID;
                await SalesDataService.AddDetailAsync(item);
            }

            // 7. Xóa giỏ hàng
            ShoppingCartService.ClearCart();

            return Json(new ApiResult(orderID));
        }

        /// <summary>
        /// Hiển thị thông tin chi tiết của một đơn hàng và điều hướng đến các chức năng xử lý trên đơn hàng
        /// </summary>
        /// <param name="id">Mã đơn hàng cần xem và xử lý</param>
        /// <returns></returns>
        public async Task<IActionResult> Detail(int id)
        {
            var model = await SalesDataService.GetOrderAsync(id);
            if (model == null)
                return RedirectToAction(nameof(Index));
            var listDetails = await SalesDataService.ListDetailsAsync(id);
            ViewBag.OrderDetails = listDetails;

            return View(model);
        }

        /// <summary>
        /// Duyệt chấp nhận đơn hàng
        /// </summary>
        /// <param name="id">Mã đơn hàng cần xử lý</param>
        /// <returns></returns>
        public IActionResult Accept(int id)
        {
            return PartialView(id);
        }

        /// <summary>
        /// Ghi nhận duyệt chấp nhận đơn hàng
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AcceptConfirmed(int id)
        {
            var userData = User.GetUserData();
            if (userData == null || !int.TryParse(userData.UserId, out int employeeID))
            {
                TempData["Error"] = "Không xác định được nhân viên xử lý.";
                return RedirectToAction(nameof(Detail), new { id });
            }

            bool ok = await SalesDataService.AcceptOrderAsync(id, employeeID);
            if (!ok)
                TempData["Error"] = "Không thể duyệt đơn hàng (chỉ duyệt khi đơn đang ở trạng thái chờ xác nhận).";
            else
                TempData["Message"] = "Đã duyệt đơn hàng.";

            return RedirectToAction(nameof(Detail), new { id });
        }

        /// <summary>
        /// CHuyển đơn hàng cho người giao hàng
        /// </summary>
        /// <param name="id">Mã đơn hàng cần xử lý</param>
        /// <returns></returns>
        public async Task<IActionResult> Shipping(int id)
        {
            var order = await SalesDataService.GetOrderAsync(id);
            if (order == null)
                return Content("Đơn hàng không tồn tại.");
            if (order.Status != OrderStatusEnum.Accepted)
                return Content("Chỉ chuyển giao cho shipper khi đơn hàng đã duyệt.");

            var input = new PaginationSearchInput() { Page = 1, PageSize = 100, SearchValue = "" };
            var shippers = await PartnerDataService.ListShippersAsync(input);
            ViewBag.Shippers = shippers.DataItems;
            return PartialView(id);
        }

        /// <summary>
        /// Ghi nhận đơn hàng kết thúc thành công
        /// </summary>
        /// <param name="id">Mã đơn hàng</param>
        /// <returns></returns>
        public IActionResult Finish(int id)
        {
            return PartialView(id);
        }

        /// <summary>
        /// Từ chối đơn hàng(không duyệt)
        /// </summary>
        /// <param name="id">Mã đơn hàng</param>
        /// <returns></returns>
        public IActionResult Reject(int id)
        {
            return PartialView(id);
        }

        /// <summary>
        /// Hủy đơn hàng
        /// </summary>
        /// <param name="id">Mã đơn hàng cần xử lý</param>
        /// <returns></returns>
        public IActionResult Cancel(int id)
        {
            return PartialView(id);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ShippingConfirmed(int id, int shipperID)
        {
            if (shipperID <= 0)
            {
                TempData["Error"] = "Vui lòng chọn người giao hàng.";
                return RedirectToAction(nameof(Detail), new { id });
            }

            bool ok = await SalesDataService.ShipOrderAsync(id, shipperID);
            TempData[ok ? "Message" : "Error"] = ok
                ? "Đã ghi nhận chuyển giao cho đơn vị vận chuyển."
                : "Không thể chuyển giao (đơn hàng phải ở trạng thái đã duyệt).";

            return RedirectToAction(nameof(Detail), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> FinishConfirmed(int id)
        {
            bool ok = await SalesDataService.CompleteOrderAsync(id);
            TempData[ok ? "Message" : "Error"] = ok
                ? "Đơn hàng đã được ghi nhận hoàn tất."
                : "Không thể hoàn tất đơn hàng (đơn chưa ở trạng thái đang giao).";

            return RedirectToAction(nameof(Detail), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RejectConfirmed(int id)
        {
            var userData = User.GetUserData();
            if (userData == null || !int.TryParse(userData.UserId, out int employeeID))
            {
                TempData["Error"] = "Không xác định được nhân viên xử lý.";
                return RedirectToAction(nameof(Detail), new { id });
            }

            bool ok = await SalesDataService.RejectOrderAsync(id, employeeID);
            TempData[ok ? "Message" : "Error"] = ok
                ? "Đã ghi nhận từ chối đơn hàng."
                : "Không thể từ chối đơn hàng (chỉ từ chối khi đơn đang chờ xác nhận).";

            return RedirectToAction(nameof(Detail), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CancelConfirmed(int id)
        {
            bool ok = await SalesDataService.CancelOrderAsync(id);
            TempData[ok ? "Message" : "Error"] = ok
                ? "Đã hủy đơn hàng."
                : "Không thể hủy đơn hàng ở trạng thái hiện tại.";

            return RedirectToAction(nameof(Detail), new { id });
        }

        /// <summary>
        /// Xóa đơn hàng
        /// </summary>
        /// <param name="id">Mã đơn hàng cần xử lý</param>
        /// <returns></returns>
        /// 
        /// 
        /// 
        [HttpGet]
        public IActionResult Delete(int id)
        {
            if (id <= 0)
                return Content("ID không hợp lệ");

            return PartialView(id); // truyền id vào view
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            if (id <= 0)
                return Json(new ApiResult(0, "ID không hợp lệ"));

            bool result = await SalesDataService.DeleteOrderAsync(id);

            if (!result)
                return Json(new ApiResult(0, "Xóa thất bại"));

            return RedirectToAction("Index");
        }
    }
}
