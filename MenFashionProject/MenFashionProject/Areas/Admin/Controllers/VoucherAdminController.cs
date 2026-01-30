using MenFashionProject.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace MenFashionProject.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")] // Đảm bảo khớp với Role được nạp lúc đăng nhập
    public class VoucherAdminController : Controller
    {
        private readonly MenFashionContext _context;

        public VoucherAdminController(MenFashionContext context)
        {
            _context = context;
        }

        // --- 1. HIỂN THỊ DANH SÁCH VOUCHER (CÓ TÌM KIẾM & LỌC) ---
        public async Task<IActionResult> Index(string searchCode, int? applyType)
        {
            var query = _context.Vouchers.AsQueryable();

            if (!string.IsNullOrEmpty(searchCode))
            {
                query = query.Where(v => v.Code.Contains(searchCode)); // Lọc theo mã
            }

            if (applyType.HasValue)
            {
                query = query.Where(v => v.ApplyType == applyType.Value); // Lọc theo loại áp dụng
            }

            ViewBag.SearchCode = searchCode;
            ViewBag.SelectedApplyType = applyType;

            var list = await query.OrderByDescending(v => v.VoucherId).ToListAsync();
            return View(list);
        }

        // --- 2. TRANG THÊM MỚI (GET: CÓ BỘ LỌC SẢN PHẨM) ---
        public IActionResult Create()
        {
            // Lấy danh sách danh mục để làm bộ lọc trong View
            ViewBag.Categories = _context.Categories.Where(c => c.ParentId != null).ToList();

            // Lấy danh sách sản phẩm hoạt động để hiển thị chọn
            // Lưu ý: Gửi List nguyên bản để View xử lý lọc động bằng JS
            ViewBag.Products = _context.Products.Where(p => p.IsActive == true).ToList();

            return View();
        }

        // --- 3. XỬ LÝ THÊM MỚI (POST) ---
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Voucher voucher)
        {
            if (ModelState.IsValid)
            {
                if (voucher.ApplyType == 1) voucher.ProductId = null;

                // Ép trạng thái là hoạt động khi tạo mới
                voucher.IsActive = true;

                _context.Add(voucher);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            // Nếu lỗi, nạp lại dữ liệu cho các bộ lọc
            ViewBag.Categories = _context.Categories.Where(c => c.ParentId != null).ToList();
            ViewBag.Products = _context.Products.Where(p => p.IsActive == true).ToList();
            return View(voucher);
        }

        // --- 4. XỬ LÝ XÓA ---
        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            var voucher = await _context.Vouchers.FindAsync(id);
            if (voucher != null)
            {
                _context.Vouchers.Remove(voucher);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }
        // --- 5. TRANG CHỈNH SỬA (GET) ---
        // GET: Admin/VoucherAdmin/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            var voucher = await _context.Vouchers.FindAsync(id);
            if (voucher == null) return NotFound();

            // Nạp lại dữ liệu cho bộ lọc sản phẩm giống trang Create
            ViewBag.Categories = _context.Categories.Where(c => c.ParentId != null).ToList();
            ViewBag.Products = _context.Products.Where(p => p.IsActive == true).ToList();

            return View(voucher);
        }

        // POST: Admin/VoucherAdmin/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Voucher voucher)
        {
            if (id != voucher.VoucherId) return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    // Nếu đổi về áp dụng toàn bộ, xóa ProductId cũ
                    if (voucher.ApplyType == 1) voucher.ProductId = null;

                    _context.Update(voucher);
                    await _context.SaveChangesAsync();
                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!_context.Vouchers.Any(e => e.VoucherId == voucher.VoucherId)) return NotFound();
                    else throw;
                }
            }

            // Nạp lại dữ liệu nếu có lỗi xảy ra
            ViewBag.Categories = _context.Categories.Where(c => c.ParentId != null).ToList();
            ViewBag.Products = _context.Products.Where(p => p.IsActive == true).ToList();
            return View(voucher);
        }
    }
}