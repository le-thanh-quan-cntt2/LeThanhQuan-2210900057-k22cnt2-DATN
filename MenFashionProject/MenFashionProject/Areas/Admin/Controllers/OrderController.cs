using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MenFashionProject.Models;
using Microsoft.AspNetCore.Authorization; 

namespace MenFashionProject.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")] 
    public class OrderController : Controller
    {
        private readonly MenFashionContext _context;

        public OrderController(MenFashionContext context)
        {
            _context = context;
        }

        // 1. Danh sách đơn hàng
        public IActionResult Index(int? status)
        {
            // Bắt đầu với IQueryable để có thể thêm các điều kiện lọc linh hoạt
            var query = _context.Orders.AsQueryable();

            // Lọc theo trạng thái nếu có tham số truyền vào
            if (status.HasValue)
            {
                if (status == -1) // Ví dụ quy ước -1 là "Chưa hoàn thành" (1, 2, 3)
                {
                    query = query.Where(o => o.Status == 1 || o.Status == 2 || o.Status == 3);
                }
                else
                {
                    query = query.Where(o => o.Status == status);
                }
            }

            // Sắp xếp theo ngày mới nhất lên đầu
            var orders = query.OrderByDescending(o => o.CreatedDate).ToList();

            // Gửi trạng thái hiện tại về View để hiển thị lại trên dropdown
            ViewBag.CurrentStatus = status;

            return View(orders);
        }
        // 2. Xem chi tiết đơn hàng
        public IActionResult ViewOrder(int id)
        {
            var order = _context.Orders.FirstOrDefault(o => o.OrderId == id);
            var details = _context.OrderDetails
                .Include(od => od.Product)
                .Where(od => od.OrderId == id)
                .ToList();

            ViewBag.OrderDetails = details;
            return View(order);
        }
        // 3. Cập nhật trạng thái đơn hàng
        [HttpPost]
        public IActionResult UpdateStatus(int id, int status)
        {
            var order = _context.Orders.Find(id);
            if (order != null)
            {
                // Nếu đơn hàng đã hủy (0) thì không cho phép đổi sang trạng thái khác qua hàm này 
                // trừ khi bạn có logic khôi phục riêng
                if (order.Status == 5 && status != 5)
                {
                    TempData["Error"] = "Đơn hàng đã hủy không thể cập nhật trạng thái khác.";
                }
                else
                {
                    order.Status = status;
                    _context.SaveChanges();
                    TempData["SuccessMessage"] = "Cập nhật trạng thái thành công!";
                }
            }
            return RedirectToAction("ViewOrder", new { id = id });
        }
        // 4. Xóa đơn hàng
        [HttpPost]
        [ValidateAntiForgeryToken] // Bảo mật, chống giả mạo request
        public IActionResult Delete(int id)
        {
            // Tìm đơn hàng và bao gồm cả chi tiết (OrderDetails)
            var order = _context.Orders
                .Include(o => o.OrderDetails) // Quan trọng: nạp chi tiết để xóa
                .FirstOrDefault(o => o.OrderId == id);

            if (order != null)
            {
                // 1. Xóa chi tiết đơn hàng trước (Tránh lỗi khóa ngoại FK)
                _context.OrderDetails.RemoveRange(order.OrderDetails);

                // 2. Xóa đơn hàng chính
                _context.Orders.Remove(order);

                // 3. Lưu thay đổi
                _context.SaveChanges();
            }

            // Xóa xong quay về danh sách
            return RedirectToAction("Index");
        }

    }
}