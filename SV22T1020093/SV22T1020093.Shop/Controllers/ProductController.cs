using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using SV22T1020093.BusinessLayers;
using SV22T1020093.Models.Catalog;
using SV22T1020093.Models.Common;
using SV22T1020093.Shop;

namespace SV22T1020093.Shop.Controllers
{
    [AllowAnonymous]
    public class ProductController : Controller
    {
        private const string PRODUCT_SEARCH = "ShopProductSearch";

        public async Task<IActionResult> Index()
        {
            var input = ApplicationContext.GetSessionData<ProductSearchInput>(PRODUCT_SEARCH);
            if (input == null)
            {
                input = new ProductSearchInput
                {
                    Page = 1,
                    PageSize = ApplicationContext.PageSize,
                    SearchValue = "",
                    CategoryID = 0,
                    SupplierID = 0,
                    MinPrice = null,
                    MaxPrice = null,
                    OnlySelling = true
                };
            }
            if (input.Page < 1) input.Page = 1;
            if (input.PageSize <= 0) input.PageSize = ApplicationContext.PageSize;

            var cats = await ListCategoriesAsync();
            SelectCategory(cats, input.CategoryID);
            ViewBag.Categories = cats;
            return View(input);
        }

        public async Task<IActionResult> Search(ProductSearchInput input)
        {
            input.OnlySelling = true;
            if (input.Page < 1) input.Page = 1;
            if (input.PageSize <= 0) input.PageSize = ApplicationContext.PageSize;

            var result = await CatalogDataService.ListProductsAsync(input);
            ApplicationContext.SetSessionData(PRODUCT_SEARCH, input);
            return View(result);
        }

        public async Task<IActionResult> Details(int id)
        {
            var product = await CatalogDataService.GetProductAsync(id);
            if (product == null || !product.IsSelling)
                return NotFound();
            return View(product);
        }

        private static async Task<List<SelectListItem>> ListCategoriesAsync()
        {
            var list = new List<SelectListItem>
            {
                new SelectListItem { Value = "0", Text = "Tất cả loại hàng" }
            };
            var input = new PaginationSearchInput { Page = 1, PageSize = 500, SearchValue = "" };
            var data = await CatalogDataService.ListCategoriesAsync(input);
            foreach (var c in data.DataItems)
                list.Add(new SelectListItem { Value = c.CategoryID.ToString(), Text = c.CategoryName });
            return list;
        }

        private static void SelectCategory(List<SelectListItem> list, int categoryId)
        {
            string s = categoryId.ToString();
            foreach (var item in list)
                item.Selected = item.Value == s;
        }
    }
}
