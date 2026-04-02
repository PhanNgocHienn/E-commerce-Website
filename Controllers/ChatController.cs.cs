using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace _2280600919_PhanNgocHien_Nhom8.Controllers
{
    [Authorize] 
    public class ChatController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}