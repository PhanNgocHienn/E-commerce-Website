using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using _2280600919_PhanNgocHien_Nhom8.Data;
using _2280600919_PhanNgocHien_Nhom8.Models;

[Authorize] 
public class ReviewController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<AppUser> _userManager;

    public ReviewController(ApplicationDbContext context, UserManager<AppUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddReview(int ProductId, int Rating, string? Comment)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

       

        if (ModelState.IsValid)
        {
            var review = new Review
            {
                ProductId = ProductId,
                Rating = Rating,
                Comment = Comment,
                ReviewDate = DateTime.Now,
                UserId = userId
            };

            _context.Reviews.Add(review);
            await _context.SaveChangesAsync();

           
            return RedirectToAction("Details", "Home", new { id = ProductId });
        }

     
        return RedirectToAction("Details", "Home", new { id = ProductId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteMyReview(int reviewId, int productId)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

       
        var review = await _context.Reviews.FindAsync(reviewId);

        
        if (review != null && review.UserId == userId)
        {
            _context.Reviews.Remove(review);
            await _context.SaveChangesAsync();
        }
        else
        {
            
        }

       
        return RedirectToAction("Details", "Home", new { id = productId });
    }
}
