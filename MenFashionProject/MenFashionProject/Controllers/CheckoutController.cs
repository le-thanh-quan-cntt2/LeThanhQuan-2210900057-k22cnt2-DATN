using MenFashionProject.Helpers;
using MenFashionProject.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MenFashionProject.Controllers
{
    [Authorize]
    public class CheckoutController : Controller
    {
        private readonly MenFashionContext _context;

        private const string CART_KEY = "MYCART";
        private const string VOUCHER_KEY = "MY_VOUCHER"; // ĐỒNG BỘ với Cart

        public CheckoutController(MenFashionContext context)
        {
            _context = context;
        }

        // =============================
        // HÀM TÍNH GIẢM GIÁ VOUCHER
        // =============================
        private decimal CalculateVoucherDiscount(Voucher voucher, List<CartItem> cart, decimal subTotal)
        {
            if (voucher == null) return 0;

            // Áp dụng toàn đơn
            if (voucher.ApplyType == 1)
            {
                if (voucher.DiscountType == 1) // giảm tiền
                    return voucher.DiscountValue;

                if (voucher.DiscountType == 2) // giảm %
                    return subTotal * voucher.DiscountValue / 100;
            }

            // Áp dụng cho sản phẩm cụ thể
            if (voucher.ApplyType == 2 && voucher.ProductId.HasValue)
            {
                var item = cart.FirstOrDefault(x => x.ProductId == voucher.ProductId.Value);
                if (item != null)
                {
                    if (voucher.DiscountType == 1)
                        return voucher.DiscountValue;

                    if (voucher.DiscountType == 2)
                        return item.Total * voucher.DiscountValue / 100;
                }
            }

            return 0;
        }

        // =============================
        // AJAX: ÁP DỤNG VOUCHER
        // =============================
        [HttpPost]
        public IActionResult ApplyVoucher(string code)
        {
            var cart = HttpContext.Session.GetObjectFromJson<List<CartItem>>(CART_KEY) ?? new();
            if (!cart.Any())
                return Json(new { success = false, message = "Giỏ hàng trống." });

            var voucher = _context.Vouchers.FirstOrDefault(v =>
                v.Code == code &&
                v.IsActive == true &&
                v.StartDate <= DateTime.Now &&
                v.EndDate >= DateTime.Now
            );

            if (voucher == null)
                return Json(new { success = false, message = "Mã giảm giá không hợp lệ hoặc đã hết hạn." });

            decimal subTotal = cart.Sum(x => x.Total);

            if (subTotal < (voucher.MinOrderAmount ?? 0))
                return Json(new
                {
                    success = false,
                    message = $"Đơn tối thiểu {voucher.MinOrderAmount:#,##0}đ mới dùng được mã này."
                });

            if (voucher.UsageLimit.HasValue && voucher.UsageLimit <= 0)
                return Json(new { success = false, message = "Mã giảm giá đã hết lượt sử dụng." });

            if (voucher.ApplyType == 2 && !cart.Any(x => x.ProductId == voucher.ProductId))
                return Json(new { success = false, message = "Voucher không áp dụng cho sản phẩm trong giỏ." });

            HttpContext.Session.SetObjectAsJson(VOUCHER_KEY, voucher);
            return Json(new { success = true });
        }

        [HttpPost]
        public IActionResult RemoveVoucher()
        {
            HttpContext.Session.Remove(VOUCHER_KEY);
            return Json(new { success = true });
        }

        // =============================
        // 1. TRANG THANH TOÁN
        // =============================
        public IActionResult Index(int? productId, int? quantity, string? size, string? color)
        {
            List<CartItem> cart;

            // ===== BUY NOW =====
            if (productId.HasValue && quantity.HasValue)
            {
                var product = _context.Products.Find(productId.Value);
                if (product == null)
                    return RedirectToAction("Index", "Home");

                cart = new List<CartItem>
                {
                    new CartItem
                    {
                        ProductId = product.ProductId,
                        ProductName = product.ProductName ?? "",
                        Image = product.Image ?? "",
                        Quantity = quantity.Value,
                        Size = size ?? "",
                        Color = color ?? "",
                        Price = product.PriceSale.HasValue && product.PriceSale.Value > 0
                                ? product.PriceSale.Value
                                : product.Price
                    }
                };

                HttpContext.Session.SetObjectAsJson(CART_KEY, cart);
                ViewBag.IsBuyNow = true;
            }
            else
            {
                cart = HttpContext.Session.GetObjectFromJson<List<CartItem>>(CART_KEY) ?? new();
            }

            if (!cart.Any())
                return RedirectToAction("Index", "Home");

            decimal subTotal = cart.Sum(x => x.Total);

            // ===== VIP =====
            int vipPercent = 0;
            User? user = null;
            if (User.Identity?.IsAuthenticated == true)
            {
                user = _context.Users.FirstOrDefault(u => u.UserName == User.Identity.Name);
                vipPercent = GetVipDiscount(user?.UserId);
            }

            decimal vipDiscount = subTotal * vipPercent / 100;

            // ===== VOUCHER =====
            var voucher = HttpContext.Session.GetObjectFromJson<Voucher>(VOUCHER_KEY);
            decimal voucherDiscount = CalculateVoucherDiscount(voucher, cart, subTotal);

            ViewBag.Cart = cart;
            ViewBag.SubTotal = subTotal;
            ViewBag.VipPercent = vipPercent;
            ViewBag.VipDiscount = vipDiscount;
            ViewBag.Voucher = voucher;
            ViewBag.VoucherDiscount = voucherDiscount;
            ViewBag.GrandTotal = Math.Max(0, subTotal - vipDiscount - voucherDiscount);

            return View();
        }

        // =============================
        // 2. XỬ LÝ ĐẶT HÀNG
        // =============================
        [HttpPost]
        public IActionResult ProcessCheckout(
            string customerName,
            string phone,
            string address,
            string email,
            int paymentMethod
        )
        {
            var cart = HttpContext.Session.GetObjectFromJson<List<CartItem>>(CART_KEY) ?? new();
            if (!cart.Any())
                return RedirectToAction("Index", "Home");

            decimal subTotal = cart.Sum(x => x.Total);

            var user = _context.Users.FirstOrDefault(u => u.UserName == User.Identity!.Name);
            int vipPercent = GetVipDiscount(user?.UserId);
            decimal vipDiscount = subTotal * vipPercent / 100;

            var voucher = HttpContext.Session.GetObjectFromJson<Voucher>(VOUCHER_KEY);
            decimal voucherDiscount = 0;

            if (voucher != null)
            {
                var vDb = _context.Vouchers.Find(voucher.VoucherId);
                if (vDb != null && vDb.IsActive == true)
                {
                    voucherDiscount = CalculateVoucherDiscount(vDb, cart, subTotal);
                    if (vDb.UsageLimit.HasValue)
                        vDb.UsageLimit--;
                }
            }

            var order = new Order
            {
                Code = "DH" + DateTime.Now.Ticks,
                UserId = user?.UserId,
                CustomerName = customerName,
                Phone = phone,
                Address = address,
                TotalAmount = Math.Max(0, subTotal - vipDiscount - voucherDiscount),
                CreatedDate = DateTime.Now,
                Status = 1,
                PaymentMethod = paymentMethod
            };

            _context.Orders.Add(order);
            _context.SaveChanges();

            // ===== CHI TIẾT + TRỪ TỒN =====
            foreach (var item in cart)
            {
                _context.OrderDetails.Add(new OrderDetail
                {
                    OrderId = order.OrderId,
                    ProductId = item.ProductId,
                    Quantity = item.Quantity,
                    Price = item.Price,
                    Size = item.Size,
                    Color = item.Color
                });

                var stock = _context.ProductAttributes.FirstOrDefault(p =>
                    p.ProductId == item.ProductId &&
                    p.Size == item.Size &&
                    p.Color == item.Color
                );

                if (stock != null)
                    stock.Quantity -= item.Quantity;
            }

            _context.SaveChanges();

            HttpContext.Session.Remove(CART_KEY);
            HttpContext.Session.Remove(VOUCHER_KEY);

            return RedirectToAction("Success", new { id = order.OrderId });
        }

        // =============================
        // VIP DISCOUNT
        // =============================
        private int GetVipDiscount(int? userId)
        {
            if (userId == null) return 0;

            var totalSpent = _context.Orders
                .Where(o => o.UserId == userId && o.Status == 4)
                .Sum(o => o.TotalAmount ?? 0);

            if (totalSpent >= 10_000_000) return 15;
            if (totalSpent >= 5_000_000) return 10;
            if (totalSpent >= 2_000_000) return 5;

            return 0;
        }

        public IActionResult Success(int id)
        {
            var order = _context.Orders
                .Include(o => o.OrderDetails)
                .FirstOrDefault(o => o.OrderId == id);

            return order == null
                ? RedirectToAction("Index", "Home")
                : View(order);
        }
    }
}
