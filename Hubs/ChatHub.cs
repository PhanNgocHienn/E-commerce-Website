using _2280600919_PhanNgocHien_Nhom8.Models; 
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.SignalR;
using System.Threading.Tasks;

namespace _2280600919_PhanNgocHien_Nhom8.Hubs
{
    public class ChatHub : Hub
    {
        private readonly UserManager<AppUser> _userManager;

 
        public ChatHub(UserManager<AppUser> userManager)
        {
            _userManager = userManager;
        }

        public async Task SendMessage(string message)
        {  var user = await _userManager.GetUserAsync(Context.User);
            if (user == null) return;

        
            var isAdmin = await _userManager.IsInRoleAsync(user, "ROLE_ADMIN");

            
            await Clients.All.SendAsync("ReceiveMessage", user.Id, user.FullName, message, isAdmin);
        }
    }
}
