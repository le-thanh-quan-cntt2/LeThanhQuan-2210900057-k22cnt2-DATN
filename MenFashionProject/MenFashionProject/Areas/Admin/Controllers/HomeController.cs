using MenFashionProject.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MenFashionProject.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class HomeController : Controller
    {
        private readonly MenFashionContext _context;

        public HomeController(MenFashionContext context)
        {
            _context = context;
        }

        public IActionResult Index()
        {
            // 1. Thống kê cơ bản
            ViewBag.TotalProducts = _context.Products.Count();
            ViewBag.TotalOrders = _context.Orders.Count();
            ViewBag.TotalRevenue = _context.Orders.Sum(o => o.TotalAmount) ?? 0;
            ViewBag.TotalCustomers = _context.Users.Count(u => u.Role == 0);

            // 2. Dữ liệu cho biểu đồ tròn: Doanh thu theo danh mục
            var categoryStats = _context.OrderDetails
                .Include(od => od.Product)
                .ThenInclude(p => p.Category)
                .GroupBy(od => od.Product.Category.CategoryName)
                .Select(g => new {
                    CategoryName = g.Key ?? "Chưa phân loại",
                    TotalAmount = g.Sum(od => (decimal?)od.Price * od.Quantity) ?? 0
                })
                .ToList();

            ViewBag.CategoryNames = categoryStats.Select(x => x.CategoryName).ToList();
            ViewBag.CategoryValues = categoryStats.Select(x => x.TotalAmount).ToList();

            // 3. Lấy 5 đơn hàng mới nhất
            var newOrders = _context.Orders.OrderByDescending(o => o.CreatedDate).Take(5).ToList();

            return View(newOrders);
        }
    }
}