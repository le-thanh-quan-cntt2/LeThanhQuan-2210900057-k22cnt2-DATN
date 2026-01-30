using Microsoft.AspNetCore.Mvc;
using MenFashionProject.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore; 
namespace MenFashionProject.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class SupplierController : Controller
    {
        private readonly MenFashionContext _context;

        public SupplierController(MenFashionContext context)
        {
            _context = context;
        }

        // 1. DANH SÁCH NHÀ CUNG CẤP
        public async Task<IActionResult> Index()
        {
            var suppliers = await _context.Suppliers.ToListAsync();
            return View(suppliers);
        }

        // 2. THÊM MỚI (GET)
        public IActionResult Create()
        {
            return View();
        }

        // 3. THÊM MỚI (POST)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Supplier supplier)
        {
            if (ModelState.IsValid)
            {
                _context.Add(supplier);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Thêm nhà cung cấp thành công!";
                return RedirectToAction(nameof(Index));
            }
            return View(supplier);
        }

        // 4. CHỈNH SỬA (GET)
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var supplier = await _context.Suppliers.FindAsync(id);

            if (supplier == null) return NotFound();

            // Dòng này cực kỳ quan trọng, phải có chữ 'supplier' trong ngoặc
            return View(supplier);
        } 

        // 5. CHỈNH SỬA - LƯU DỮ LIỆU MỚI (POST)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Supplier supplier)
        {
            // Kiểm tra ID trong URL và ID trong Form có khớp không
            if (id != supplier.SupplierId) return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    // Cập nhật toàn bộ đối tượng vào Database
                    _context.Update(supplier);
                    await _context.SaveChangesAsync();

                    TempData["Success"] = "Cập nhật thông tin nhà cung cấp thành công!";
                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!_context.Suppliers.Any(e => e.SupplierId == supplier.SupplierId))
                    {
                        return NotFound();
                    }
                    else throw;
                }
            }
            // Nếu có lỗi (ModelState không hợp lệ), quay lại trang sửa kèm dữ liệu đã nhập
            return View(supplier);
        }

        // 6. XÓA (POST)
        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            var supplier = await _context.Suppliers.FindAsync(id);
            if (supplier != null)
            {
                // Kiểm tra xem nhà cung cấp có đang chứa sản phẩm nào không
                var hasProducts = await _context.Products.AnyAsync(p => p.SupplierId == id);
                if (hasProducts)
                {
                    TempData["Error"] = "Không thể xóa nhà cung cấp đang có sản phẩm!";
                }
                else
                {
                    _context.Suppliers.Remove(supplier);
                    await _context.SaveChangesAsync();
                    TempData["Success"] = "Xóa nhà cung cấp thành công!";
                }
            }
            return RedirectToAction(nameof(Index));
        }
    }
}