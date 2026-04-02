using _2280600919_PhanNgocHien_Nhom8.Data;
using _2280600919_PhanNgocHien_Nhom8.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;

namespace _2280600919_PhanNgocHien_Nhom8.Controllers
{
    [Authorize(Roles = "ROLE_CUSTOMER")] 
    public class OrderController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<AppUser> _userManager;

        public OrderController(ApplicationDbContext context, UserManager<AppUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }


        public async Task<IActionResult> Index(string searchTerm)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var query = _context.Orders
                                .Where(o => o.UserId == userId)
                                .Include(o => o.OrderDetails) 
                                .ThenInclude(od => od.Product) 
                                .AsQueryable();

            if (!string.IsNullOrEmpty(searchTerm))
            {
                var lowerTerm = searchTerm.ToLower();
                query = query.Where(o =>
                    o.Id.ToString().Contains(lowerTerm) ||
                    o.OrderDetails.Any(od => od.Product.Name.ToLower().Contains(lowerTerm))
                );
            }

            var orders = await query.OrderByDescending(o => o.OrderDate).ToListAsync();

            ViewData["CurrentSearch"] = searchTerm;

            return View(orders);
        }

    }
}