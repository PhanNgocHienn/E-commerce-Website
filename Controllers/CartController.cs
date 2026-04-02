using _2280600919_PhanNgocHien_Nhom8.Data;
using _2280600919_PhanNgocHien_Nhom8.Helpers;
using _2280600919_PhanNgocHien_Nhom8.Models;
using _2280600919_PhanNgocHien_Nhom8.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace _2280600919_PhanNgocHien_Nhom8.Controllers
{
    [Authorize(Roles = "ROLE_CUSTOMER")]
    public class CartController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<AppUser> _userManager;
        public const string CARTKEY = "cart";
        public const string VOUCHERKEY = "AppliedVoucher";

        public CartController(ApplicationDbContext context, UserManager<AppUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            var cart = GetCartItems();
            var subTotal = cart.Sum(i => i.SubTotal);
            decimal discountAmount = 0;
            string appliedVoucherCode = null;

            var voucherCode = HttpContext.Session.GetString(VOUCHERKEY);
            if (!string.IsNullOrEmpty(voucherCode))
            {
                var voucher = await _context.Vouchers.FirstOrDefaultAsync(v => v.Code.ToUpper() == voucherCode.ToUpper());
                if (voucher != null && IsVoucherValid(voucher, subTotal))
                {
                    discountAmount = CalculateDiscount(subTotal, voucher);
                    appliedVoucherCode = voucher.Code;
                }
                else
                {
                    HttpContext.Session.Remove(VOUCHERKEY);
                }
            }

            ViewBag.SubTotal = subTotal;
            ViewBag.DiscountAmount = discountAmount;
            ViewBag.FinalTotal = subTotal - discountAmount;
            ViewBag.VoucherCode = appliedVoucherCode;

            return View(cart);
        }

        [HttpPost]
        public async Task<IActionResult> ApplyVoucher(string voucherCode)
        {
            if (string.IsNullOrWhiteSpace(voucherCode))
            {
                TempData["VoucherError"] = "Vui lòng nhập mã giảm giá.";
                return RedirectToAction(nameof(Index));
            }

            var trimmedCode = voucherCode.Trim().ToUpper();

            var voucher = await _context.Vouchers.FirstOrDefaultAsync(v => v.Code.ToUpper() == trimmedCode);
            var cart = GetCartItems();
            var subTotal = cart.Sum(i => i.SubTotal);

            if (!IsVoucherValid(voucher, subTotal, out string errorMessage))
            {
                TempData["VoucherError"] = errorMessage;
                HttpContext.Session.Remove(VOUCHERKEY);
            }
            else
            {
                HttpContext.Session.SetString(VOUCHERKEY, voucher.Code);
                TempData["VoucherSuccess"] = "Áp dụng mã giảm giá thành công.";
            }
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Checkout()
        {
            var cart = GetCartItems();
            if (!cart.Any()) return RedirectToAction("Index");

            var user = await _userManager.GetUserAsync(User);

            var subTotal = cart.Sum(i => i.SubTotal);
            decimal discountAmount = 0;
            var voucherCode = HttpContext.Session.GetString(VOUCHERKEY);
            Voucher appliedVoucher = null;

            if (!string.IsNullOrEmpty(voucherCode))
            {
                appliedVoucher = await _context.Vouchers.FirstOrDefaultAsync(v => v.Code.ToUpper() == voucherCode.ToUpper());
                if (IsVoucherValid(appliedVoucher, subTotal))
                {
                    discountAmount = CalculateDiscount(subTotal, appliedVoucher);
                }
            }

            var order = new Order
            {
                UserId = user.Id,
                OrderDate = DateTime.Now,
                SubTotal = subTotal, 
                AppliedVoucherCode = appliedVoucher?.Code, 
                TotalAmount = subTotal - discountAmount, 
                Status = "Chờ Xác nhận",
                OrderDetails = cart.Select(item => new OrderDetail
                {
                    ProductId = item.ProductId,
                    Quantity = item.Quantity,
                    Price = item.Price
                }).ToList()
            };

            _context.Orders.Add(order);
            await _context.SaveChangesAsync();

            if (appliedVoucher != null)
            {
                appliedVoucher.UsageCount++;
                _context.Update(appliedVoucher);
                await _context.SaveChangesAsync();
            }

            HttpContext.Session.Remove(VOUCHERKEY);
            HttpContext.Session.Remove(CARTKEY);

            return View("CheckoutSuccess");
        }

        [HttpPost]
        public IActionResult AddToCart(int productId, int quantity)
        {
            var cart = GetCartItems();
            var cartItem = cart.Find(p => p.ProductId == productId);

            if (cartItem != null)
            {
                cartItem.Quantity += quantity;
            }
            else
            {
                var product = _context.Products.Find(productId);
                if (product != null)
                {
                    cart.Add(new CartItemViewModel
                    {
                        ProductId = productId,
                        ProductName = product.Name,
                        ImageUrl = product.ImageUrl,
                        Price = product.Price,
                        Quantity = quantity
                    });
                }
            }
            SaveCartSession(cart);
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public IActionResult UpdateCart(List<CartItemViewModel> items)
        {
            var cart = GetCartItems();
            foreach (var item in items)
            {
                var cartItem = cart.Find(p => p.ProductId == item.ProductId);
                if (cartItem != null)
                {
                    cartItem.Quantity = (item.Quantity > 0) ? item.Quantity : 1;
                }
            }
            SaveCartSession(cart);
            return RedirectToAction(nameof(Index));
        }

        public IActionResult RemoveFromCart(int productId)
        {
            var cart = GetCartItems();
            cart.RemoveAll(p => p.ProductId == productId);
            SaveCartSession(cart);
            return RedirectToAction(nameof(Index));
        }


        private List<CartItemViewModel> GetCartItems()
        {
            var cart = HttpContext.Session.GetObjectFromJson<List<CartItemViewModel>>(CARTKEY);
            return cart ?? new List<CartItemViewModel>();
        }

        private void SaveCartSession(List<CartItemViewModel> cart)
        {
            HttpContext.Session.SetObjectAsJson(CARTKEY, cart);
        }

        private bool IsVoucherValid(Voucher voucher, decimal subTotal, out string errorMessage)
        {
            errorMessage = null;
            if (voucher == null) { errorMessage = "Mã giảm giá không tồn tại."; return false; }
            if (!voucher.IsActive || voucher.StartDate > DateTime.Now || voucher.EndDate < DateTime.Now) { errorMessage = "Mã giảm giá không hợp lệ hoặc đã hết hạn."; return false; }
            if (voucher.UsageCount >= voucher.MaxUsage) { errorMessage = "Mã giảm giá đã hết lượt sử dụng."; return false; }
            if (subTotal < voucher.MinAmount) { errorMessage = $"Đơn hàng phải có giá trị tối thiểu {voucher.MinAmount:N0} VNĐ."; return false; }
            return true;
        }

        private bool IsVoucherValid(Voucher voucher, decimal subTotal) => IsVoucherValid(voucher, subTotal, out _);

        private decimal CalculateDiscount(decimal subTotal, Voucher voucher)
        {
            if (voucher.DiscountType == DiscountType.Percentage)
            {
                return subTotal * (voucher.DiscountValue / 100);
            }
            return voucher.DiscountValue;
        }
    }
}