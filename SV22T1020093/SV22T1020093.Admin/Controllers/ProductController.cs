using LiteCommerce.Admin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020093.BusinessLayers;
using SV22T1020093.Models.Catalog;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace SV22T1020093.Admin.Controllers
{
    /// <summary>
    /// Các chức năng liên quan đến Mặt hàng
    /// </summary>
    [Authorize(Roles = WebUserRoles.Administrator + "," + WebUserRoles.Sales)]
    public class ProductController : Controller
    {
        private const string PRODUCT_SEARCH = "ProductSearch";

        /// <summary>
        /// Tìm kiếm và hiển thị danh sách Mặt hàng
        /// </summary>
        /// <returns></returns>
        public IActionResult Index()
        {
            var input = ApplicationContext.GetSessionData<ProductSearchInput>(PRODUCT_SEARCH);

            if (input == null)
            input = new ProductSearchInput()
            {
                Page = 1,
                PageSize = ApplicationContext.PageSize,
                SearchValue = "",
                MaxPrice = null,
                MinPrice = null,
                CategoryID = 0,
                SupplierID = 0
            };

            return View(input);
        }

        /// <summary>
        /// Tim kiem va hien thi ket qua
        /// </summary>
        /// <param name="input"></param>
        /// <returns></returns>
        public async Task<IActionResult> Search(ProductSearchInput input)
        {
            decimal? ParsePrice(string key)
            {
                if (!Request.Query.ContainsKey(key))
                    return null;

                var raw = Request.Query[key].ToString()?.Trim();
                if (string.IsNullOrWhiteSpace(raw))
                    return null;

                // Hỗ trợ dữ liệu từ textbox money-input:
                // 1.000.000 | 1,000,000 | 1000000
                var normalized = raw.Replace(" ", "").Replace(",", "").Replace(".", "");
                if (decimal.TryParse(normalized, NumberStyles.Number, CultureInfo.InvariantCulture, out var price))
                    return price;

                // fallback cho trường hợp nhập số thập phân chuẩn
                if (decimal.TryParse(raw, NumberStyles.Number, CultureInfo.CurrentCulture, out price))
                    return price;
                if (decimal.TryParse(raw, NumberStyles.Number, CultureInfo.InvariantCulture, out price))
                    return price;

                return null;
            }

            if (input.CategoryID < 0) input.CategoryID = 0;
            if (input.SupplierID < 0) input.SupplierID = 0;
            input.MinPrice = ParsePrice("MinPrice") ?? input.MinPrice;
            input.MaxPrice = ParsePrice("MaxPrice") ?? input.MaxPrice;
            // 0 hoặc âm được hiểu là không lọc theo giá
            if (input.MinPrice.GetValueOrDefault() <= 0) input.MinPrice = null;
            if (input.MaxPrice.GetValueOrDefault() <= 0) input.MaxPrice = null;
            if (input.MaxPrice.HasValue && input.MinPrice.HasValue && input.MaxPrice < input.MinPrice)
            {
                (input.MinPrice, input.MaxPrice) = (input.MaxPrice, input.MinPrice);
            }

            var result = await CatalogDataService.ListProductsAsync(input);
            ApplicationContext.SetSessionData(PRODUCT_SEARCH, input);

            return View(result);
        }

        /// <summary>
        /// Bổ sung Mặt hàng mới vào hệ thống
        /// </summary>
        /// <returns></returns>
        public async Task<IActionResult> Create()
        {
            ViewBag.Title = "Bổ sung Mặt hàng";
            var model = new Product()
            {
                ProductID = 0,
                IsSelling = true,
                Photo = "nophoto.png"
            };
            ViewBag.Attributes = new List<ProductAttribute>();
            ViewBag.Photos = new List<ProductPhoto>();
            return View("Edit", model);
        }

        /// <summary>
        /// Cập nhật Mặt hàng và các thông tin liên quan của Mặt hàng(thuộc tính, hình ảnh)
        /// </summary>
        /// <param name="id">Mã mặt hàng cần cập nhật</param>
        /// <returns></returns>
        public async Task<IActionResult> Edit(int id)
        {
            ViewBag.Title = "Cập nhật thông tin Mặt hàng";
            var model = await CatalogDataService.GetProductAsync(id);
            if (model == null)
            {
                return RedirectToAction("Index");
            }

            model.Photo ??= "nophoto.png";
            ViewBag.Attributes = await CatalogDataService.ListAttributesAsync(id);
            ViewBag.Photos = await CatalogDataService.ListPhotosAsync(id);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveData(Product data, IFormFile? uploadPhoto)
        {
            ViewBag.Title = data.ProductID == 0 ? "Bổ sung Mặt hàng" : "Cập nhật thông tin Mặt hàng";
            if (string.IsNullOrWhiteSpace(data.ProductName))
                ModelState.AddModelError(nameof(data.ProductName), "Vui lòng nhập tên mặt hàng");
            if (data.SupplierID.GetValueOrDefault() <= 0)
                ModelState.AddModelError(nameof(data.SupplierID), "Vui lòng chọn nhà cung cấp");
            if (data.CategoryID.GetValueOrDefault() <= 0)
                ModelState.AddModelError(nameof(data.CategoryID), "Vui lòng chọn loại hàng");
            if (string.IsNullOrWhiteSpace(data.Unit))
                ModelState.AddModelError(nameof(data.Unit), "Vui lòng nhập đơn vị tính");
            if (data.Price < 0)
                ModelState.AddModelError(nameof(data.Price), "Giá bán không hợp lệ");
            if (data.ProductName?.Length > 255)
                ModelState.AddModelError(nameof(data.ProductName), "Tên mặt hàng tối đa 255 ký tự");
            if (!string.IsNullOrWhiteSpace(data.ProductDescription) && data.ProductDescription.Length > 2000)
                ModelState.AddModelError(nameof(data.ProductDescription), "Mô tả tối đa 2000 ký tự");

            if (!ModelState.IsValid)
            {
                data.Photo ??= "nophoto.png";
                var productId = data.ProductID;
                ViewBag.Attributes = productId > 0
                    ? await CatalogDataService.ListAttributesAsync(productId)
                    : new List<ProductAttribute>();
                ViewBag.Photos = productId > 0
                    ? await CatalogDataService.ListPhotosAsync(productId)
                    : new List<ProductPhoto>();
                return View("Edit", data);
            }

            if (uploadPhoto != null)
            {
                var ext = Path.GetExtension(uploadPhoto.FileName).ToLowerInvariant();
                string[] allowedExt = { ".jpg", ".jpeg", ".png", ".gif", ".webp" };
                if (!allowedExt.Contains(ext))
                    ModelState.AddModelError("uploadPhoto", "Định dạng ảnh không hợp lệ");
                if (uploadPhoto.Length > 5 * 1024 * 1024)
                    ModelState.AddModelError("uploadPhoto", "Kích thước ảnh tối đa 5MB");
            }

            if (!ModelState.IsValid)
            {
                data.Photo ??= "nophoto.png";
                var productId = data.ProductID;
                ViewBag.Attributes = productId > 0
                    ? await CatalogDataService.ListAttributesAsync(productId)
                    : new List<ProductAttribute>();
                ViewBag.Photos = productId > 0
                    ? await CatalogDataService.ListPhotosAsync(productId)
                    : new List<ProductPhoto>();
                return View("Edit", data);
            }

            if (uploadPhoto != null)
            {
                var fileName = $"{Guid.NewGuid()}{Path.GetExtension(uploadPhoto.FileName)}";
                var filePath = Path.Combine(ApplicationContext.WWWRootPath, "images/products", fileName);
                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await uploadPhoto.CopyToAsync(stream);
                }
                data.Photo = fileName;
            }
            else if (string.IsNullOrWhiteSpace(data.Photo))
            {
                data.Photo = "nophoto.png";
            }

            if (string.IsNullOrWhiteSpace(data.ProductDescription))
                data.ProductDescription = data.ProductName;

            if (data.ProductID == 0)
                await CatalogDataService.AddProductAsync(data);
            else
                await CatalogDataService.UpdateProductAsync(data);

            return RedirectToAction("Index");
        }

        /// <summary>
        /// Xóa Mặt hàng khỏi hệ thống
        /// </summary>
        /// <param name="id">Mã mặt hàng cần xóa</param>
        /// <returns></returns>
        public async Task<IActionResult> Delete(int id)
        {
            if (id <= 0)
                return RedirectToAction("Index");
            if (Request.Method == "POST")
            {
                if (!await CatalogDataService.IsUsedProductAsync(id))
                    await CatalogDataService.DeleteProductAsync(id);
                return RedirectToAction("Index");
            }

            var model = await CatalogDataService.GetProductAsync(id);
            if (model == null)
                return RedirectToAction("Index");

            ViewBag.CanDelete = !await CatalogDataService.IsUsedProductAsync(id);
            return View(model);
        }

        public async Task<IActionResult> Detail(int id)
        {
            if (id <= 0)
                return RedirectToAction("Index");
            var model = await CatalogDataService.GetProductAsync(id);
            if (model == null)
                return RedirectToAction("Index");

            ViewBag.Attributes = await CatalogDataService.ListAttributesAsync(id);
            ViewBag.Photos = await CatalogDataService.ListPhotosAsync(id);
            return View(model);
        }

        /// <summary>
        /// Hiển thị danh sách thuộc tính của Mặt hàng
        /// </summary>
        /// <param name="id">Mã mặt hàng cần lấy thuộc tính</param>
        /// <returns></returns>
        public async Task<IActionResult> ListAttribute(int id)
        {
            if (id <= 0)
                return Content("Mặt hàng không hợp lệ.");
            ViewBag.ProductID = id;
            var model = await CatalogDataService.ListAttributesAsync(id);
            return View("ListAttributes", model);
        }

        /// <summary>
        /// Bổ sung thuộc tính mới cho Mặt hàng
        /// </summary>
        /// <param name="id">Mã mặt hàng cần bổ sung thuộc tính</param>
        /// <returns></returns>
        public IActionResult CreateAttribute(int id)
        {
            if (id <= 0)
                return RedirectToAction("Index");
            ViewBag.Title = "Bổ sung thuộc tính cho Mặt hàng";
            var model = new ProductAttribute()
            {
                ProductID = id,
                DisplayOrder = 1
            };
            return View("EditAttribute", model);
        }

        /// <summary>
        /// Cập nhật thuộc tính của Mặt hàng
        /// </summary>
        /// <param name="id">Mã mặt hàng có thuộc tính cần cập nhật</param>
        /// <param name="attributeId">Mã thuộc tính cần cập nhật</param>
        /// <returns></returns>
        public async Task<IActionResult> EditAttribute(int id, long attributeId)
        {
            ViewBag.Title = "Cập nhật thuộc tính của Mặt hàng";
            var model = await CatalogDataService.GetAttributeAsync(attributeId);
            if (model == null)
                return RedirectToAction("Edit", new { id });
            if (model.ProductID != id)
                return RedirectToAction("Edit", new { id });

            model.ProductID = id;
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditAttribute(ProductAttribute data)
        {
            ViewBag.Title = data.AttributeID == 0 ? "Bổ sung thuộc tính cho Mặt hàng" : "Cập nhật thuộc tính của Mặt hàng";
            if (data.ProductID <= 0)
                ModelState.AddModelError(nameof(data.ProductID), "Mặt hàng không hợp lệ");
            if (string.IsNullOrWhiteSpace(data.AttributeName))
                ModelState.AddModelError(nameof(data.AttributeName), "Vui lòng nhập tên thuộc tính");
            if (string.IsNullOrWhiteSpace(data.AttributeValue))
                ModelState.AddModelError(nameof(data.AttributeValue), "Vui lòng nhập giá trị thuộc tính");
            if (data.DisplayOrder < 0)
                ModelState.AddModelError(nameof(data.DisplayOrder), "Thứ tự hiển thị không hợp lệ");
            if (data.AttributeName?.Length > 100)
                ModelState.AddModelError(nameof(data.AttributeName), "Tên thuộc tính tối đa 100 ký tự");
            if (data.AttributeValue?.Length > 255)
                ModelState.AddModelError(nameof(data.AttributeValue), "Giá trị thuộc tính tối đa 255 ký tự");

            if (!ModelState.IsValid)
                return View(data);

            if (data.AttributeID > 0)
            {
                var current = await CatalogDataService.GetAttributeAsync(data.AttributeID);
                if (current == null || current.ProductID != data.ProductID)
                    return RedirectToAction("Edit", new { id = data.ProductID });
            }

            if (data.AttributeID == 0)
                await CatalogDataService.AddAttributeAsync(data);
            else
                await CatalogDataService.UpdateAttributeAsync(data);

            return RedirectToAction("Edit", new { id = data.ProductID });
        }

        /// <summary>
        /// Xóa thuộc tính của Mặt hàng khỏi hệ thống
        /// </summary>
        /// <param name="id">Mã mặt hàng có thuộc tính cần xóa</param>
        /// <param name="attributeId">Mã thuộc tính cần xóa</param>
        /// <returns></returns>
        public async Task<IActionResult> DeleteAttribute(int id, long attributeId)
        {
            if (id <= 0 || attributeId <= 0)
                return RedirectToAction("Index");
            var current = await CatalogDataService.GetAttributeAsync(attributeId);
            if (current != null && current.ProductID == id)
                await CatalogDataService.DeleteAttributeAsync(attributeId);
            return RedirectToAction("Edit", new { id }); // Sau khi xóa thuộc tính, quay về trang cập nhật thông tin Mặt hàng
        }

        /// <summary>
        /// Hiển thị danh sách hình ảnh của Mặt hàng
        /// </summary>
        /// <param name="id">Mã mặt hàng cần lấy danh sách ảnh</param>
        /// <returns></returns>
        public async Task<IActionResult> ListPhots(int id)
        {
            if (id <= 0)
                return Content("Mặt hàng không hợp lệ.");
            ViewBag.ProductID = id;
            var model = await CatalogDataService.ListPhotosAsync(id);
            return View("ListPhotos", model);
        }

        /// <summary>
        /// Bổ sung hình ảnh mới cho Mặt hàng
        /// </summary>
        /// <param name="id">Mã mặt hàng</param>
        /// <returns></returns>
        public IActionResult CreatePhoto(int id)
        {
            if (id <= 0)
                return RedirectToAction("Index");
            ViewBag.Title = "Bổ sung hình ảnh";
            var model = new ProductPhoto()
            {
                ProductID = id,
                DisplayOrder = 1
            };
            return View("EditPhoto", model);
        }

        /// <summary>
        /// Cập nhật hình ảnh của Mặt hàng
        /// </summary>
        /// <param name="id">Mã mặt hàng có ảnh cần cập nhật</param>
        /// <param name="photoId">Mã ảnh cần cập nhật</param>
        /// <returns></returns>
        public async Task<IActionResult> EditPhoto(int id, long photoId)
        {
            ViewBag.Title = "Cập nhật hình ảnh của Mặt hàng";
            var model = await CatalogDataService.GetPhotoAsync(photoId);
            if (model == null)
                return RedirectToAction("Edit", new { id });
            if (model.ProductID != id)
                return RedirectToAction("Edit", new { id });

            model.ProductID = id;
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditPhoto(ProductPhoto data, IFormFile? uploadPhoto)
        {
            ViewBag.Title = data.PhotoID == 0 ? "Bổ sung hình ảnh" : "Cập nhật hình ảnh của Mặt hàng";
            if (data.ProductID <= 0)
                ModelState.AddModelError(nameof(data.ProductID), "Mặt hàng không hợp lệ");
            if (!string.IsNullOrWhiteSpace(data.Description) && data.Description.Length > 255)
                ModelState.AddModelError(nameof(data.Description), "Mô tả ảnh tối đa 255 ký tự");
            if (data.DisplayOrder < 0)
                ModelState.AddModelError(nameof(data.DisplayOrder), "Thứ tự hiển thị không hợp lệ");

            if (uploadPhoto != null)
            {
                var ext = Path.GetExtension(uploadPhoto.FileName).ToLowerInvariant();
                string[] allowedExt = { ".jpg", ".jpeg", ".png", ".gif", ".webp" };
                if (!allowedExt.Contains(ext))
                    ModelState.AddModelError("uploadPhoto", "Định dạng ảnh không hợp lệ");
                if (uploadPhoto.Length > 5 * 1024 * 1024)
                    ModelState.AddModelError("uploadPhoto", "Kích thước ảnh tối đa 5MB");
            }

            if (!ModelState.IsValid)
                return View(data);

            if (uploadPhoto != null)
            {
                var fileName = $"{Guid.NewGuid()}{Path.GetExtension(uploadPhoto.FileName)}";
                var filePath = Path.Combine(ApplicationContext.WWWRootPath, "images/products", fileName);
                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await uploadPhoto.CopyToAsync(stream);
                }
                data.Photo = fileName;
            }

            if (string.IsNullOrWhiteSpace(data.Photo))
                ModelState.AddModelError(nameof(data.Photo), "Vui lòng chọn ảnh");

            if (!ModelState.IsValid)
                return View(data);

            if (data.PhotoID > 0)
            {
                var current = await CatalogDataService.GetPhotoAsync(data.PhotoID);
                if (current == null || current.ProductID != data.ProductID)
                    return RedirectToAction("Edit", new { id = data.ProductID });
            }

            if (data.PhotoID == 0)
                await CatalogDataService.AddPhotoAsync(data);
            else
                await CatalogDataService.UpdatePhotoAsync(data);

            return RedirectToAction("Edit", new { id = data.ProductID });
        }

        /// <summary>
        /// Xóa ảnh của mặt hàng
        /// </summary>
        /// <param name="id">Mã mặt hàng có ảnh cần xóa</param>
        /// <param name="photoId">Mã ảnh cần xóa</param>
        /// <returns></returns>
        public async Task<IActionResult> DeletePhoto(int id, long photoId)
        {
            if (id <= 0 || photoId <= 0)
                return RedirectToAction("Index");
            var current = await CatalogDataService.GetPhotoAsync(photoId);
            if (current != null && current.ProductID == id)
                await CatalogDataService.DeletePhotoAsync(photoId);
            return RedirectToAction("Edit", new { id }); // Sau khi xóa ảnh, quay về trang cập nhật thông tin Mặt hàng
        }
    }
}
