using Microsoft.AspNetCore.Identity;

namespace _2280600919_PhanNgocHien_Nhom8.Models
{
    public class AppUser : IdentityUser
    {
        public string FullName { get; set; }
    }
}
