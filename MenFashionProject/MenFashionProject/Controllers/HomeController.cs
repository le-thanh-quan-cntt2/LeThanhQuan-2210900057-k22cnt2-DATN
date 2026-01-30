using MenFashionProject.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;
using System.Linq;

namespace MenFashionProject.Controllers
{
    public class HomeController : Controller
    {
        private readonly MenFashionContext _context;

        public HomeController(MenFashionContext context)
        {
            _context = context;
        }

        public IActionResult Index(
            string searchString,
            decimal? minPrice,
            decimal? maxPrice,
            int? categoryId,        // lọc 1 category
            string categoryIds,     // 🔥 lọc nhiều category (phong cách)
            int? page)
        {
            // 1. Query gốc
            var products = _context.Products
                .Include(p => p.Category)
                .Include(p => p.ProductImages)
                .Where(p => p.IsActive == true);

            // 2. Tìm kiếm
            if (!string.IsNullOrEmpty(searchString))
            {
                products = products.Where(p =>
                    p.ProductName.Contains(searchString));
            }

            // 3. Lọc giá
            if (minPrice.HasValue)
            {
                products = products.Where(p =>
                    (p.PriceSale > 0 ? p.PriceSale : p.Price) >= minPrice.Value);
            }

            if (maxPrice.HasValue)
            {
                products = products.Where(p =>
                    (p.PriceSale > 0 ? p.PriceSale : p.Price) <= maxPrice.Value);
            }

            // 4. Lọc category đơn
            if (categoryId.HasValue)
            {
                products = products.Where(p => p.CategoryId == categoryId.Value);
            }

            // 5. Lọc category nhiều (Phong cách)
            if (!string.IsNullOrEmpty(categoryIds))
            {
                var ids = categoryIds
                    .Split(',')
                    .Select(int.Parse)
                    .ToList();

                products = products.Where(p =>
                    p.CategoryId.HasValue && ids.Contains(p.CategoryId.Value)
                );
            }

            // 6. Phân trang
            int pageSize = 12;
            int pageNumber = page ?? 1;

            int totalItems = products.Count();
            int totalPages = (int)Math.Ceiling((double)totalItems / pageSize);

            var data = products
                .OrderByDescending(p => p.CreatedDate)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            // 7. ViewBag
            ViewBag.Categories = _context.Categories.ToList();
            ViewBag.SearchString = searchString;
            ViewBag.MinPrice = minPrice;
            ViewBag.MaxPrice = maxPrice;
            ViewBag.CategoryId = categoryId;
            ViewBag.CategoryIds = categoryIds;
            ViewBag.CurrentPage = pageNumber;
            ViewBag.TotalPages = totalPages;

            return View(data);
        }

        public IActionResult About()
        {
            ViewData["Title"] = "Về chúng tôi";
            return View();
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel
            {
                RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
            });
        }
    }
}
