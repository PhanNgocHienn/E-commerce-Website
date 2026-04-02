using _2280600919_PhanNgocHien_Nhom8.Data;
using _2280600919_PhanNgocHien_Nhom8.Models;
using _2280600919_PhanNgocHien_Nhom8.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using OfficeOpenXml;
using _2280600919_PhanNgocHien_Nhom8.Helpers;
using OfficeOpenXml.Drawing;
using System.IO;

namespace _2280600919_PhanNgocHien_Nhom8.Controllers
{
    [Authorize(Roles = "ROLE_ADMIN")]
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<AppUser> _userManager;
        private readonly IWebHostEnvironment _webHostEnvironment;
        public AdminController(ApplicationDbContext context, UserManager<AppUser> userManager, IWebHostEnvironment webHostEnvironment)
        {
            _context = context;
            _userManager = userManager;
            _webHostEnvironment = webHostEnvironment;
        }

        public IActionResult Index() => View();

        private async Task<List<SelectListItem>> GetHierarchicalCategoriesAsync()
        {
            var allCategories = await _context.Categories.ToListAsync();
            var items = new List<SelectListItem>();
            GenerateCategoryListItems(allCategories, items, null, "");
            return items;
        }

        private void GenerateCategoryListItems(List<Category> categories, List<SelectListItem> items, int? parentId, string indent)
        {
            var children = categories.Where(c => c.ParentCategoryId == parentId).OrderBy(c => c.Name);
            foreach (var child in children)
            {
                items.Add(new SelectListItem { Value = child.Id.ToString(), Text = indent + child.Name });
                GenerateCategoryListItems(categories, items, child.Id, indent + "— ");
            }
        }


        #region Product Management
       
        public async Task<IActionResult> Products(string searchTerm)
        {
           
            var query = _context.Products.Include(p => p.Category).AsQueryable();

           
            if (!string.IsNullOrEmpty(searchTerm))
            {
                query = query.Where(p => p.Name.ToLower().Contains(searchTerm.ToLower()));
            }

           
            ViewData["CurrentSearch"] = searchTerm;

            var products = await query.OrderByDescending(p => p.Id).ToListAsync();
            return View(products);
        }
       
        public async Task<IActionResult> CreateProduct()
        {
           
            ViewData["CategoryId"] = new SelectList(await GetHierarchicalCategoriesAsync(), "Value", "Text");
            return View();
        }

        
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateProduct([Bind("Name,Price,Description,CategoryId,ImageFile")] Product product)
        {
            
            ModelState.Remove(nameof(product.Category));

            if (ModelState.IsValid)
            {
                if (product.ImageFile != null)
                {
                    string uploadsFolder = Path.Combine(_webHostEnvironment.WebRootPath, "uploads");
                    if (!Directory.Exists(uploadsFolder)) Directory.CreateDirectory(uploadsFolder);
                    string uniqueFileName = Guid.NewGuid().ToString() + "_" + product.ImageFile.FileName;
                    string filePath = Path.Combine(uploadsFolder, uniqueFileName);
                    using (var fileStream = new FileStream(filePath, FileMode.Create))
                    {
                        await product.ImageFile.CopyToAsync(fileStream);
                    }
                    product.ImageUrl = "/uploads/" + uniqueFileName;
                }
                _context.Add(product);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Products));
            }

          
            ViewData["CategoryId"] = new SelectList(await GetHierarchicalCategoriesAsync(), "Value", "Text", product.CategoryId);
            return View(product);
        }

       
        public async Task<IActionResult> EditProduct(int? id)
        {
            if (id == null) return NotFound();
            var product = await _context.Products.FindAsync(id);
            if (product == null) return NotFound();

            ViewData["CategoryId"] = new SelectList(await GetHierarchicalCategoriesAsync(), "Value", "Text", product.CategoryId);
            return View(product);
        }

        
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditProduct(int id, [Bind("Id,Name,Price,Description,ImageUrl,CategoryId,ImageFile")] Product product)
        {
            if (id != product.Id) return NotFound();

            ModelState.Remove(nameof(product.Category));

            if (ModelState.IsValid)
            {
                try
                {
                   
                    var originalProduct = await _context.Products.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id);

                    if (product.ImageFile != null)
                    {
                        
                        string uploadsFolder = Path.Combine(_webHostEnvironment.WebRootPath, "uploads");
                        string uniqueFileName = Guid.NewGuid().ToString() + "_" + product.ImageFile.FileName;
                        string filePath = Path.Combine(uploadsFolder, uniqueFileName);
                        using (var fileStream = new FileStream(filePath, FileMode.Create))
                        {
                            await product.ImageFile.CopyToAsync(fileStream);
                        }
                        product.ImageUrl = "/uploads/" + uniqueFileName;
                    }
                    else
                    {
                        
                        product.ImageUrl = originalProduct?.ImageUrl;
                    }
                    _context.Update(product);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!_context.Products.Any(e => e.Id == product.Id)) return NotFound();
                    else throw;
                }
                return RedirectToAction(nameof(Products));
            }

           
            ViewData["CategoryId"] = new SelectList(await GetHierarchicalCategoriesAsync(), "Value", "Text", product.CategoryId);
            return View(product);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleProductVisibility(int id)
        {
            var product = await _context.Products.FindAsync(id);
            if (product == null)
            {
                return NotFound();
            }

           
            product.IsHidden = !product.IsHidden;
            _context.Update(product);
            await _context.SaveChangesAsync();

            var status = product.IsHidden ? "ẩn" : "hiện";
            TempData["SuccessMessage"] = $"Đã thay đổi trạng thái sản phẩm '{product.Name}' thành công (hiện đang {status}).";

            return RedirectToAction(nameof(Products));
        }

        [HttpPost]
        public async Task<IActionResult> ImportProducts(IFormFile file)
        {
            if (file == null || file.Length <= 0)
            {
                TempData["ErrorMessage"] = "Vui lòng chọn một file Excel.";
                return RedirectToAction(nameof(Products));
            }

            

            var newProducts = new List<Product>();
            var categories = await _context.Categories.ToDictionaryAsync(c => c.Name.ToLower(), c => c.Id);

            try
            {
                using (var stream = new MemoryStream())
                {
                    await file.CopyToAsync(stream);
                    using (var package = new ExcelPackage(stream))
                    {
                        ExcelWorksheet worksheet = package.Workbook.Worksheets[0];
                        var rowCount = worksheet.Dimension.Rows;

                        for (int row = 2; row <= rowCount; row++) 
                        {
                           
                            var imageUrl = worksheet.Cells[row, 1].Value?.ToString()?.Trim();
                            var productName = worksheet.Cells[row, 2].Value?.ToString()?.Trim();
                            var categoryName = worksheet.Cells[row, 5].Value?.ToString()?.Trim();

                            if (string.IsNullOrEmpty(productName) || string.IsNullOrEmpty(categoryName))
                            {
                                continue;
                            }

                            if (!decimal.TryParse(worksheet.Cells[row, 3].Value?.ToString(), out decimal price))
                            {
                                continue;
                            }

                            if (!categories.TryGetValue(categoryName.ToLower(), out int categoryId))
                            {
                                var newCategory = new Category { Name = categoryName };
                                _context.Categories.Add(newCategory);
                                await _context.SaveChangesAsync();

                                categoryId = newCategory.Id;
                                categories.Add(categoryName.ToLower(), categoryId);
                            }

                            var product = new Product
                            {
                                ImageUrl = imageUrl, 
                                Name = productName,
                                Price = price,
                                Description = worksheet.Cells[row, 4].Value?.ToString()?.Trim(),
                                CategoryId = categoryId
                            };
                            newProducts.Add(product);
                        }
                    }
                }

                if (newProducts.Any())
                {
                    await _context.Products.AddRangeAsync(newProducts);
                    await _context.SaveChangesAsync();
                    TempData["SuccessMessage"] = $"Đã import thành công {newProducts.Count} sản phẩm.";
                }
                else
                {
                    TempData["ErrorMessage"] = "Không tìm thấy dữ liệu sản phẩm hợp lệ trong file.";
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Có lỗi xảy ra trong quá trình import: " + ex.Message;
            }

            return RedirectToAction(nameof(Products));
        }
        #endregion

        #region Order Management
      
        public async Task<IActionResult> Orders(string searchTerm, string statusFilter)
        {
          
            var query = _context.Orders
                                .Include(o => o.User)
                                .Include(o => o.OrderDetails)
                                .ThenInclude(od => od.Product)
                                .AsQueryable();

            if (!string.IsNullOrEmpty(searchTerm))
            {
                var lowerTerm = searchTerm.ToLower();
                query = query.Where(o =>
                    (o.User != null && o.User.FullName.ToLower().Contains(lowerTerm)) ||
                    (o.User != null && o.User.Email.ToLower().Contains(lowerTerm)) ||
                    o.Id.ToString().Contains(lowerTerm)
                );
            }

            
            if (!string.IsNullOrEmpty(statusFilter))
            {
                query = query.Where(o => o.Status == statusFilter);
            }

           
            var orders = await query.OrderByDescending(o => o.OrderDate).ToListAsync();

           
            ViewData["CurrentSearch"] = searchTerm;
            ViewData["CurrentStatusFilter"] = statusFilter;

            return View(orders);
        }

        [HttpPost]
        public async Task<IActionResult> ConfirmOrder(int orderId)
        {
            var order = await _context.Orders.FindAsync(orderId);
            if (order != null && order.Status == "Chờ Xác nhận")
            {
                order.Status = "Hoàn thành";
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Orders));
        }

       
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CancelOrder(int orderId)
        {
            var order = await _context.Orders.FindAsync(orderId);

           
            if (order != null && order.Status == "Chờ Xác nhận")
            {
                order.Status = "Đã hủy"; 
                _context.Update(order);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"Đã hủy thành công đơn hàng #{order.Id}.";
            }
            else
            {
                TempData["ErrorMessage"] = "Không thể hủy đơn hàng này.";
            }
            return RedirectToAction(nameof(Orders));
        }
        #endregion

        #region User Management
        public async Task<IActionResult> Users()
        {
            var currentAdminId = _userManager.GetUserId(User);
            var users = await _context.Users.Where(u => u.Id != currentAdminId).ToListAsync();
            return View(users);
        }

        [HttpPost]
        public async Task<IActionResult> ToggleUserStatus(string userId)
        {
            if (string.IsNullOrEmpty(userId)) return NotFound();
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null) return NotFound();

            if (await _userManager.IsLockedOutAsync(user))
            {
                await _userManager.SetLockoutEndDateAsync(user, null);
            }
            else
            {
                await _userManager.SetLockoutEndDateAsync(user, DateTimeOffset.MaxValue);
            }
            return RedirectToAction(nameof(Users));
        }
        public async Task<IActionResult> EditUser(string id)
        {
            if (id == null) return NotFound();

            var user = await _userManager.FindByIdAsync(id);
            if (user == null) return NotFound();

            var viewModel = new EditUserViewModel
            {
                Id = user.Id,
                Email = user.Email,
                FullName = user.FullName
            };

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditUser(EditUserViewModel viewModel)
        {
            if (ModelState.IsValid)
            {
                var user = await _userManager.FindByIdAsync(viewModel.Id);
                if (user == null) return NotFound();

                user.FullName = viewModel.FullName;
                user.Email = viewModel.Email;
                user.UserName = viewModel.Email; 

                var result = await _userManager.UpdateAsync(user);

                if (result.Succeeded)
                {
                    return RedirectToAction(nameof(Users));
                }

                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
            }
            return View(viewModel);
        }


       
        public async Task<IActionResult> DeleteUser(string id)
        {
            if (id == null) return NotFound();

            var user = await _userManager.FindByIdAsync(id);
            if (user == null) return NotFound();

            return View(user);
        }

        
        [HttpPost, ActionName("DeleteUser")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteUserConfirmed(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null) return NotFound();

            if (await _context.Orders.AnyAsync(o => o.UserId == id))
            {
                TempData["ErrorMessage"] = $"Không thể xóa người dùng '{user.FullName}' vì họ đã có đơn hàng trong hệ thống.";
                return RedirectToAction(nameof(Users));
            }

            var result = await _userManager.DeleteAsync(user);
            if (result.Succeeded)
            {
                return RedirectToAction(nameof(Users));
            }

            
            TempData["ErrorMessage"] = "Có lỗi xảy ra khi xóa người dùng.";
            foreach (var error in result.Errors)
            {
                TempData["ErrorMessage"] += " " + error.Description;
            }
            return RedirectToAction(nameof(Users));
        }


        #endregion


        #region Category Management

     
        public async Task<IActionResult> Categories()
        {
           
            var allCategories = await _context.Categories.ToListAsync();

           
            var categoriesByParent = allCategories.ToLookup(c => c.ParentCategoryId);

            foreach (var category in allCategories)
            {
                category.SubCategories = categoriesByParent[category.Id].ToList();
            }

            var topLevelCategories = categoriesByParent[null].ToList();

            return View(topLevelCategories);
        }


        public async Task<IActionResult> CreateCategory()
        {
            ViewData["ParentCategoryId"] = new SelectList(await _context.Categories.ToListAsync(), "Id", "Name");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateCategory([Bind("Name,ParentCategoryId")] Category category)
        {
            ModelState.Remove(nameof(category.ParentCategory));
            ModelState.Remove(nameof(category.SubCategories));
            ModelState.Remove(nameof(category.Products));

            if (ModelState.IsValid)
            {
                _context.Add(category);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Categories));
            }
            ViewData["ParentCategoryId"] = new SelectList(await _context.Categories.ToListAsync(), "Id", "Name", category.ParentCategoryId);
            return View(category);
        }

        public async Task<IActionResult> EditCategory(int? id)
        {
            if (id == null) return NotFound();
            var category = await _context.Categories.FindAsync(id);
            if (category == null) return NotFound();
            ViewData["ParentCategoryId"] = new SelectList(await _context.Categories.Where(c => c.Id != id).ToListAsync(), "Id", "Name", category.ParentCategoryId);
            return View(category);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditCategory(int id, [Bind("Id,Name,ParentCategoryId")] Category category)
        {
            if (id != category.Id) return NotFound();

            ModelState.Remove(nameof(category.ParentCategory));
            ModelState.Remove(nameof(category.SubCategories));
            ModelState.Remove(nameof(category.Products));

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(category);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!_context.Categories.Any(e => e.Id == category.Id)) return NotFound();
                    else throw;
                }
                return RedirectToAction(nameof(Categories));
            }
            ViewData["ParentCategoryId"] = new SelectList(await _context.Categories.Where(c => c.Id != id).ToListAsync(), "Id", "Name", category.ParentCategoryId);
            return View(category);
        }
     
        public async Task<IActionResult> DeleteCategory(int? id)
        {
            if (id == null) return NotFound();

            var category = await _context.Categories.FindAsync(id);
            if (category == null) return NotFound();

            return View(category);
        }

        [HttpPost, ActionName("DeleteCategory")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteCategoryConfirmed(int id)
        {
            var categoryToDelete = await _context.Categories.FindAsync(id);
            if (categoryToDelete == null)
            {
                TempData["ErrorMessage"] = "Không tìm thấy danh mục để xóa.";
                return RedirectToAction(nameof(Categories));
            }

            if (await _context.Categories.AnyAsync(c => c.ParentCategoryId == id))
            {
                TempData["ErrorMessage"] = "Không thể xóa danh mục này vì nó vẫn còn danh mục con. Vui lòng xóa các danh mục con trước.";
                return RedirectToAction(nameof(Categories));
            }

            var productsToUpdate = await _context.Products
                                               .Where(p => p.CategoryId == id)
                                               .ToListAsync();

            foreach (var product in productsToUpdate)
            {
                product.CategoryId = null; 
            }

            _context.Categories.Remove(categoryToDelete);

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Đã xóa thành công danh mục '{categoryToDelete.Name}' và cập nhật {productsToUpdate.Count} sản phẩm liên quan.";
            return RedirectToAction(nameof(Categories));
        }


        #endregion

        #region Review Management

        public async Task<IActionResult> Reviews()
        {
            var reviews = await _context.Reviews
                                        .Include(r => r.User)
                                        .Include(r => r.Product)
                                        .OrderByDescending(r => r.ReviewDate)
                                        .ToListAsync();
            return View(reviews);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteReview(int id)
        {
            var review = await _context.Reviews.FindAsync(id);
            if (review != null)
            {
                _context.Reviews.Remove(review);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Đã xóa đánh giá thành công.";
            }
            else
            {
                TempData["ErrorMessage"] = "Không tìm thấy đánh giá để xóa.";
            }
            return RedirectToAction(nameof(Reviews));
        }

        #endregion



        #region Dashboard API

        [HttpGet]
        public async Task<IActionResult> GetDashboardStats()
        {
            var totalRevenue = await _context.Orders.Where(o => o.Status == "Hoàn thành").SumAsync(o => o.TotalAmount);
            var totalOrders = await _context.Orders.CountAsync();
            var customerRole = await _context.Roles.FirstOrDefaultAsync(r => r.Name == "ROLE_CUSTOMER");
            var totalCustomers = (customerRole != null) ? await _context.UserRoles.CountAsync(ur => ur.RoleId == customerRole.Id) : 0;
            return Json(new { totalRevenue, totalOrders, totalCustomers });
        }

        [HttpGet]
        public async Task<IActionResult> GetRevenueByDay()
        {
            var today = DateTime.Today;
            var sevenDaysAgo = today.AddDays(-6);
            var revenueData = await _context.Orders
                .Where(o => o.Status == "Hoàn thành" && o.OrderDate.Date >= sevenDaysAgo && o.OrderDate.Date <= today)
                .GroupBy(o => o.OrderDate.Date)
                .Select(g => new { Date = g.Key, Total = g.Sum(o => o.TotalAmount) })
                .OrderBy(d => d.Date).ToListAsync();

            var labels = new List<string>();
            var data = new List<decimal>();
            for (var date = sevenDaysAgo; date <= today; date = date.AddDays(1))
            {
                labels.Add(date.ToString("dd/MM"));
                data.Add(revenueData.FirstOrDefault(d => d.Date == date)?.Total ?? 0);
            }
            return Json(new { labels, data });
        }

        [HttpGet]
        public async Task<IActionResult> GetRevenueByCategory()
        {
            var data = await _context.OrderDetails
                .Where(od => od.Order.Status == "Hoàn thành" && od.Product.Category != null)
                .GroupBy(od => od.Product.Category.Name)
                .Select(g => new {
                    CategoryName = g.Key ?? "Không có danh mục",
                    TotalRevenue = g.Sum(od => od.Quantity * od.Price)
                })
                .OrderByDescending(x => x.TotalRevenue)
                .ToListAsync();

            var labels = data.Select(x => x.CategoryName).ToList();
            var revenue = data.Select(x => x.TotalRevenue).ToList();

            return Json(new { labels, data = revenue });
        }

        [HttpGet]
        public async Task<IActionResult> GetTopSellingProducts()
        {
            var topProducts = await _context.OrderDetails
                .Where(od => od.Product != null)
                .GroupBy(od => od.Product.Name)
                .Select(g => new {
                    ProductName = g.Key,
                    TotalQuantity = g.Sum(od => od.Quantity)
                })
                .OrderByDescending(x => x.TotalQuantity)
                .Take(5)
                .ToListAsync();

            return Json(topProducts);
        }
        [HttpGet]
        public async Task<IActionResult> GetRecentOrders()
        {
            var recentOrders = await _context.Orders
                .Include(o => o.User)
                .OrderByDescending(o => o.OrderDate)
                .Take(5)
                .Select(o => new {
                    id = o.Id,
                    customerName = o.User.FullName,
                    totalAmount = o.TotalAmount,
                    status = o.Status,
                    orderDate = o.OrderDate.ToString("dd/MM/yyyy")
                })
                .ToListAsync();

            return Json(recentOrders);
        }

        #endregion


        


        #region Voucher Management

        public async Task<IActionResult> Vouchers()
        {
            var vouchers = await _context.Vouchers.OrderByDescending(v => v.StartDate).ToListAsync();
            return View(vouchers);
        }

        public IActionResult CreateVoucher()
        {
            var model = new Voucher
            {
                StartDate = DateTime.Today,
                EndDate = DateTime.Today.AddDays(30),
                IsActive = true
            };
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateVoucher(Voucher voucher)
        {
            if (await _context.Vouchers.AnyAsync(v => v.Code.ToLower() == voucher.Code.ToLower()))
            {
                ModelState.AddModelError("Code", "Mã voucher này đã tồn tại.");
            }

            if (voucher.EndDate < voucher.StartDate)
            {
                ModelState.AddModelError("EndDate", "Ngày kết thúc không được nhỏ hơn ngày bắt đầu.");
            }

            if (ModelState.IsValid)
            {
                _context.Add(voucher);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Đã tạo voucher thành công.";
                return RedirectToAction(nameof(Vouchers));
            }
            return View(voucher);
        }

        public async Task<IActionResult> EditVoucher(int? id)
        {
            if (id == null) return NotFound();
            var voucher = await _context.Vouchers.FindAsync(id);
            if (voucher == null) return NotFound();
            return View(voucher);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditVoucher(int id, Voucher voucher)
        {
            if (id != voucher.Id) return NotFound();

            if (await _context.Vouchers.AnyAsync(v => v.Code.ToLower() == voucher.Code.ToLower() && v.Id != id))
            {
                ModelState.AddModelError("Code", "Mã voucher này đã tồn tại.");
            }

            if (voucher.EndDate < voucher.StartDate)
            {
                ModelState.AddModelError("EndDate", "Ngày kết thúc không được nhỏ hơn ngày bắt đầu.");
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(voucher);
                    await _context.SaveChangesAsync();
                    TempData["SuccessMessage"] = "Đã cập nhật voucher thành công.";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!_context.Vouchers.Any(e => e.Id == voucher.Id)) return NotFound();
                    else throw;
                }
                return RedirectToAction(nameof(Vouchers));
            }
            return View(voucher);
        }


        public async Task<IActionResult> DeleteVoucher(int? id)
        {
            if (id == null) return NotFound();
            var voucher = await _context.Vouchers.FirstOrDefaultAsync(m => m.Id == id);
            if (voucher == null) return NotFound();
            return View(voucher);
        }

        [HttpPost, ActionName("DeleteVoucher")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteVoucherConfirmed(int id)
        {
            var voucher = await _context.Vouchers.FindAsync(id);
            if (voucher != null)
            {
                _context.Vouchers.Remove(voucher);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Đã xóa voucher thành công.";
            }
            return RedirectToAction(nameof(Vouchers));
        }

        #endregion
    }
}
