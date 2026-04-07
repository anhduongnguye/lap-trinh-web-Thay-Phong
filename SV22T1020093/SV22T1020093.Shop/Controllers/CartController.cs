using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020093.BusinessLayers;
using SV22T1020093.Models.Sales;
using SV22T1020093.Shop;

namespace SV22T1020093.Shop.Controllers
{
    [Authorize(Roles = WebUserRoles.Customer)]
    public class CartController : Controller
    {
        public IActionResult Index()
        {
            var cart = ShoppingCartService.GetShoppingCart();
            return View(cart);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Add(int productId, int quantity = 1)
        {
            if (quantity <= 0)
            {
                TempData["Error"] = "Số lượng không hợp lệ";
                return RedirectToAction("Details", "Product", new { id = productId });
            }

            var product = await CatalogDataService.GetProductAsync(productId);
            if (product == null || !product.IsSelling)
            {
                TempData["Error"] = "Sản phẩm không tồn tại hoặc đã ngừng bán";
                return RedirectToAction("Index", "Product");
            }

            ShoppingCartService.AddCartItem(new OrderDetailViewInfo
            {
                ProductID = productId,
                Quantity = quantity,
                SalePrice = product.Price,
                ProductName = product.ProductName,
                Unit = product.Unit,
                Photo = string.IsNullOrEmpty(product.Photo) ? "nophoto.png" : product.Photo
            });

            TempData["Message"] = "Đã thêm vào giỏ hàng";
            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Update(int productId, int quantity, decimal salePrice)
        {
            if (quantity <= 0)
            {
                ShoppingCartService.RemoveCartItem(productId);
            }
            else
            {
                ShoppingCartService.UpdateCartItem(productId, quantity, salePrice);
            }
            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Remove(int productId)
        {
            ShoppingCartService.RemoveCartItem(productId);
            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Clear()
        {
            ShoppingCartService.ClearCart();
            return RedirectToAction("Index");
        }
    }
}
