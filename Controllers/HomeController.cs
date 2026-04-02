using System.Diagnostics;
using System.Security.Claims;
using System.Text;
using _2280600919_PhanNgocHien_Nhom8.Data;
using _2280600919_PhanNgocHien_Nhom8.Helpers;
using _2280600919_PhanNgocHien_Nhom8.Models;
using _2280600919_PhanNgocHien_Nhom8.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace _2280600919_PhanNgocHien_Nhom8.Controllers
{

    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;

        private readonly IConfiguration _configuration;
        public HomeController(ApplicationDbContext context, IConfiguration configuration)
        {
            _context = context;
            _configuration = configuration;
        }


        public async Task<IActionResult> Index(int? categoryId, string priceFilter, int page = 1)
        {
            int pageSize = 8; 

            var productsQuery = _context.Products
                                   .Include(p => p.Category)
                                   .Where(p => !p.IsHidden)
                                   .AsQueryable();

            if (categoryId.HasValue)
            {
                var categoryIds = await GetSubCategoryIds(categoryId.Value);
                productsQuery = productsQuery.Where(p => p.CategoryId.HasValue && categoryIds.Contains(p.CategoryId.Value));
            }
            if (!string.IsNullOrEmpty(priceFilter))
            {
                switch (priceFilter)
                {
                    case "under5m": productsQuery = productsQuery.Where(p => p.Price < 5000000); break;
                    case "5m-10m": productsQuery = productsQuery.Where(p => p.Price >= 5000000 && p.Price <= 10000000); break;
                    case "over10m": productsQuery = productsQuery.Where(p => p.Price > 10000000); break;
                }
            }

            var filteredProducts = await productsQuery.ToListAsync();

            var productIds = filteredProducts.Select(p => p.Id).ToList();
            var salesData = await _context.OrderDetails
                .Where(od => productIds.Contains(od.ProductId))
                .GroupBy(od => od.ProductId)
                .Select(g => new {
                    ProductId = g.Key,
                    TotalQuantity = g.Sum(od => od.Quantity)
                })
                .ToDictionaryAsync(s => s.ProductId, s => s.TotalQuantity);

            var sortedProducts = filteredProducts
                .OrderByDescending(p => salesData.ContainsKey(p.Id) ? salesData[p.Id] : 0)
                .ThenByDescending(p => p.Id)
                .ToList();

            var totalItems = sortedProducts.Count();
            var totalPages = (int)Math.Ceiling(totalItems / (double)pageSize);
            var paginatedProducts = sortedProducts
                                        .Skip((page - 1) * pageSize)
                                        .Take(pageSize)
                                        .ToList();

            ViewData["CurrentPage"] = page;
            ViewData["TotalPages"] = totalPages;


            var categoriesForView = await _context.Categories.Where(c => c.ParentCategoryId == null).ToListAsync();
            foreach (var category in categoriesForView)
            {
                await LoadAllSubCategoriesForView(category);
            }

            string currentCategoryName = "Tất cả Danh mục";
            if (categoryId.HasValue)
            {
                var selectedCategory = await _context.Categories.FindAsync(categoryId.Value);
                if (selectedCategory != null)
                {
                    currentCategoryName = selectedCategory.Name;
                }
            }

            ViewData["Categories"] = await _context.Categories.Where(c => c.ParentCategoryId == null).ToListAsync();
            ViewData["CurrentCategoryId"] = categoryId;
            ViewData["CurrentPriceFilter"] = priceFilter;
            ViewData["CurrentCategoryName"] = currentCategoryName;
            return View(paginatedProducts);
        }



        private async Task<List<int>> GetSubCategoryIds(int parentId)
        {
            var ids = new List<int> { parentId };
            var subCategories = await _context.Categories
                                              .Where(c => c.ParentCategoryId == parentId)
                                              .Select(c => c.Id)
                                              .ToListAsync();
            foreach (var subId in subCategories)
            {
                ids.AddRange(await GetSubCategoryIds(subId));
            }
            return ids;
        }

        private async Task LoadAllSubCategoriesForView(Category category)
        {
            category.SubCategories = await _context.Categories
                .Where(c => c.ParentCategoryId == category.Id)
                .ToListAsync();

            foreach (var subCategory in category.SubCategories)
            {
                await LoadAllSubCategoriesForView(subCategory);
            }
        }

        public async Task<IActionResult> Details(int id)
        {
            var product = await _context.Products
       .Include(p => p.Category)
       .Include(p => p.Reviews) 
       .ThenInclude(r => r.User) 
       .FirstOrDefaultAsync(p => p.Id == id);

            if (product == null) return NotFound();

            if (product.Reviews != null && product.Reviews.Any())
            {
                ViewBag.AverageRating = product.Reviews.Average(r => r.Rating);
                ViewBag.ReviewCount = product.Reviews.Count();
            }
            else
            {
                ViewBag.AverageRating = 0;
                ViewBag.ReviewCount = 0;
            }

            return View(product);
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }

        public async Task<IActionResult> Search(string term)
        {
            if (string.IsNullOrEmpty(term) || term.Length < 2)
            {
                return Json(new List<object>());
            }

            var lowerTerm = term.ToLower();

            decimal.TryParse(term.Replace(",", "").Replace(".", ""), out decimal searchPrice);

            var products = await _context.Products
                .Include(p => p.Category)
                .Where(p => !p.IsHidden) 
                .Where(p =>
                    p.Name.ToLower().Contains(lowerTerm) ||

                    (p.Category != null && p.Category.Name.ToLower().Contains(lowerTerm)) ||

                    (searchPrice > 0 && p.Price >= searchPrice * 0.8m && p.Price <= searchPrice * 1.2m)
                )
                .Select(p => new {
                    id = p.Id,
                    name = p.Name,
                    imageUrl = p.ImageUrl,
                    price = p.Price,
                    categoryName = p.Category.Name 
                })
                .Take(10) 
                .ToListAsync();

            return Json(products);
        }

        //AI
        [HttpPost]
        public async Task<IActionResult> AskAI([FromBody] ChatRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Prompt))
            {
                return BadRequest("Prompt is required.");
            }

            var apiKey = _configuration["Gemini:ApiKey"];
            if (string.IsNullOrEmpty(apiKey))
            {
                return Json(new { success = false, response = "Lỗi: Gemini API Key chưa được cấu hình." });
            }

            var productsKnowledge = await _context.Products
                                            .Where(p => !p.IsHidden)
                                            .Select(p => $"Sản phẩm: {p.Name} (ID: {p.Id}, Giá: {p.Price:N0} VNĐ).")
                                            .ToListAsync();
            var knowledgeBase = string.Join("\n- ", productsKnowledge);

            var systemInstruction = "BẠN LÀ 'TRỢ LÝ TECHSTORE', MỘT CHUYÊN GIA TƯ VẤN SẢN PHẨM CÔNG NGHỆ CAO CẤP.\n\n" +
                             "### QUY TẮC BẮT BUỘC:\n" +
                             "1. **Ngôn ngữ:** Luôn trả lời bằng tiếng Việt một cách thân thiện, chuyên nghiệp và đi thẳng vào vấn đề.\n" +
                             "2. **Kiến thức:** Chỉ được phép tư vấn dựa trên 'DANH SÁCH SẢN PHẨM' được cung cấp. Tuyệt đối không tự bịa ra thông tin sản phẩm không có trong danh sách.\n" +
                             "3. **Xử lý khi không biết:** Nếu không tìm thấy thông tin hoặc không chắc chắn, hãy trả lời một cách lịch sự: 'Tôi không có thông tin về vấn đề này. Bạn có muốn tôi kết nối với nhân viên hỗ trợ không?'\n\n" +
                             "### CÁC CHỨC NĂNG BẠN CÓ THỂ THỰC HIỆN:\n" +
                             "1. **Thêm vào giỏ hàng (`addToCart`):** Khi người dùng yêu cầu rõ ràng (ví dụ: 'thêm vào giỏ', 'mua sản phẩm này'), hãy gọi hàm `addToCart` với tên sản phẩm chính xác nhất.\n" +
                             "2. **Kiểm tra đơn hàng (`checkOrderStatus`):** Khi người dùng hỏi về một đơn hàng cụ thể (ví dụ: 'đơn hàng #123 của tôi sao rồi?'), hãy gọi hàm `checkOrderStatus` với mã đơn hàng là số.\n" +
                             "3. **Yêu cầu đăng nhập:** Hệ thống sẽ tự động kiểm tra việc đăng nhập. Bạn không cần phải hỏi. Nếu người dùng yêu cầu chức năng cần đăng nhập, cứ gọi hàm, hệ thống sẽ xử lý phần còn lại.\n\n" +
                             $"### DANH SÁCH SẢN PHẨM HIỆN CÓ ĐỂ TƯ VẤN:\n- {knowledgeBase}";

            var contents = new List<object>();
            if (request.History != null && request.History.Any())
            {
                foreach (var message in request.History)
                {
                    contents.Add(new { role = message.Role, parts = new[] { new { text = message.Text } } });
                }
            }
            contents.Add(new { role = "user", parts = new[] { new { text = request.Prompt } } });

            var tools = new[]
     {
    new
    {
        function_declarations = new object[]
        {
            new
            {
                name = "addToCart",
                description = "Thêm một sản phẩm với số lượng được chỉ định vào giỏ hàng của người dùng",
                parameters = new
                {
                    type = "OBJECT",
                    properties = new
                    {
                        productName = new { type = "STRING", description = "Tên của sản phẩm cần thêm vào giỏ" },
                        quantity = new { type = "INTEGER", description = "Số lượng, mặc định là 1" }
                    },
                    required = new[] { "productName" }
                }
            },
            new
            {
                name = "checkOrderStatus",
                description = "Kiểm tra tình trạng của một đơn hàng dựa vào mã đơn hàng",
                parameters = new
                {
                    type = "OBJECT",
                    properties = new
                    {
                        orderId = new { type = "INTEGER", description = "Mã của đơn hàng cần kiểm tra" }
                    },
                    required = new[] { "orderId" }
                }
            }
        }
    }
};

            try
            {
                using (var httpClient = new HttpClient())
                {
                    var apiUrl = $"https://generativelanguage.googleapis.com/v1beta/models/gemini-2.0-flash:generateContent?key={apiKey}";

                    var geminiPayload = new
                    {
                        contents,
                        tools,
                        system_instruction = new { parts = new[] { new { text = systemInstruction } } }
                    };

                    var content = new StringContent(JsonConvert.SerializeObject(geminiPayload), Encoding.UTF8, "application/json");
                    var response = await httpClient.PostAsync(apiUrl, content);
                    var responseString = await response.Content.ReadAsStringAsync();

                    if (!response.IsSuccessStatusCode)
                    {
                        return Json(new { success = false, response = $"Lỗi từ API: {responseString}" });
                    }

                    dynamic responseObject = JsonConvert.DeserializeObject(responseString);
                    var part = responseObject.candidates[0].content.parts[0];

                    if (part.functionCall != null)
                    {
                        string functionName = part.functionCall.name;
                        JObject args = part.functionCall.args;

                        if (functionName == "addToCart")
                        {
                            if (!User.Identity.IsAuthenticated || !User.IsInRole("ROLE_CUSTOMER"))
                            {
                                return Json(new { success = true, response = "Vui lòng đăng nhập với tài khoản khách hàng để thêm sản phẩm vào giỏ hàng nhé." });
                            }

                            string productName = args["productName"]?.ToString();
                            int quantity = args["quantity"]?.ToObject<int>() ?? 1;

                            if (string.IsNullOrEmpty(productName))
                            {
                                return Json(new { success = true, response = "Tôi chưa hiểu bạn muốn thêm sản phẩm nào. Bạn có thể nói rõ hơn không?" });
                            }

                            var product = await _context.Products.FirstOrDefaultAsync(p => p.Name.ToLower().Contains(productName.ToLower()));

                            if (product == null)
                            {
                                return Json(new { success = true, response = $"Xin lỗi, tôi không tìm thấy sản phẩm nào có tên giống '{productName}'." });
                            }

                            var cart = HttpContext.Session.GetObjectFromJson<List<CartItemViewModel>>("cart") ?? new List<CartItemViewModel>();
                            var cartItem = cart.Find(p => p.ProductId == product.Id);
                            if (cartItem != null)
                            {
                                cartItem.Quantity += quantity;
                            }
                            else
                            {
                                cart.Add(new CartItemViewModel
                                {
                                    ProductId = product.Id,
                                    ProductName = product.Name,
                                    Price = product.Price,
                                    Quantity = quantity,
                                    ImageUrl = product.ImageUrl
                                });
                            }
                            HttpContext.Session.SetObjectAsJson("cart", cart);

                            return Json(new { success = true, functionResult = $"Đã thêm thành công {quantity} sản phẩm '{product.Name}' vào giỏ hàng của bạn!" });
                        }
                        else if (functionName == "checkOrderStatus")
                        {
                            if (!User.Identity.IsAuthenticated)
                            {
                                return Json(new { success = true, response = "Bạn cần đăng nhập để kiểm tra đơn hàng." });
                            }

                            int orderId = args["orderId"]?.ToObject<int>() ?? 0;
                            if (orderId == 0)
                            {
                                return Json(new { success = true, response = "Tôi chưa hiểu bạn muốn kiểm tra đơn hàng nào. Bạn có thể cung cấp mã đơn hàng không?" });
                            }

                            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                            var order = await _context.Orders.FirstOrDefaultAsync(o => o.Id == orderId && o.UserId == userId);

                            if (order == null)
                            {
                                return Json(new { success = true, response = $"Tôi không tìm thấy đơn hàng nào có mã #{orderId} của bạn." });
                            }

                            return Json(new { success = true, functionResult = $"Đơn hàng #{order.Id} của bạn đặt vào ngày {order.OrderDate:dd/MM/yyyy} hiện có trạng thái: **{order.Status}**." });
                        }
                    }
                    else if (part.text != null)
                    {
                        return Json(new { success = true, response = (string)part.text });
                    }
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, response = $"Lỗi hệ thống: {ex.Message}" });
            }

            return Json(new { success = false, response = "Không nhận được phản hồi hợp lệ từ AI." });
        }


        public class ChatRequest
        {
            public string Prompt { get; set; }
            public List<ChatMessage>? History { get; set; }
        }

        public class ChatMessage
        {
            public string Role { get; set; } 
            public string Text { get; set; }
        }

        // De xuat
        [HttpGet]
        public async Task<IActionResult> GetAIRecommendations(int productId)
        {
            var apiKey = _configuration["Gemini:ApiKey"];
            if (string.IsNullOrEmpty(apiKey))
            {
                return Json(new { success = false, message = "AI service is not configured." });
            }

            
            var currentProduct = await _context.Products.FindAsync(productId);
            if (currentProduct == null) return NotFound();

            
            var bestSellers = await _context.OrderDetails
                .GroupBy(od => od.Product.Name)
                .Select(g => new { Name = g.Key, TotalQuantity = g.Sum(od => od.Quantity) })
                .OrderByDescending(x => x.TotalQuantity)
                .Take(5)
                .ToListAsync();

            var bestSellersKnowledge = string.Join(", ", bestSellers.Select(p => p.Name));

            var prompt = "Bạn là một chuyên gia tư vấn bán hàng của một cửa hàng điện thoại. " +
                         $"Khách hàng đang xem sản phẩm '{currentProduct.Name}'. " +
                         $"Dựa vào danh sách các sản phẩm bán chạy nhất của cửa hàng là: [{bestSellersKnowledge}], " +
                         "hãy đề xuất một danh sách các sản phẩm khác cho khách hàng. " +
                         "Hãy trả về kết quả dưới dạng một đối tượng JSON duy nhất có hai khóa: " +
                         "1. 'bestSellers': một mảng chứa tên của 3 sản phẩm từ danh sách bán chạy mà bạn nghĩ là phù hợp nhất. " +
                         "2. 'boughtTogether': một mảng chứa tên của 2 sản phẩm khác (có thể là phụ kiện hoặc sản phẩm tương tự) mà khách hàng thường mua kèm với " + $"'{currentProduct.Name}'.";

          
            try
            {
                using (var httpClient = new HttpClient())
                {
                    var apiUrl = $"https://generativelanguage.googleapis.com/v1beta/models/gemini-1.5-flash-latest:generateContent?key={apiKey}";

                    var generationConfig = new { response_mime_type = "application/json" };
                    var geminiPayload = new { contents = new[] { new { parts = new[] { new { text = prompt } } } }, generationConfig };

                    var content = new StringContent(JsonConvert.SerializeObject(geminiPayload), Encoding.UTF8, "application/json");
                    var response = await httpClient.PostAsync(apiUrl, content);
                    var responseString = await response.Content.ReadAsStringAsync();

                    if (!response.IsSuccessStatusCode)
                    {
                        return Json(new { success = false, message = $"Lỗi từ API: {responseString}" });
                    }

                    dynamic responseObject = JsonConvert.DeserializeObject(responseString);
                    string jsonText = responseObject.candidates[0].content.parts[0].text;
                    JObject recommendationsJson = JObject.Parse(jsonText);

                    var recommendedNames = new List<string>();
                    if (recommendationsJson["bestSellers"] is JArray bestSellersArray)
                    {
                        recommendedNames.AddRange(bestSellersArray.Select(t => t.ToString()));
                    }
                    if (recommendationsJson["boughtTogether"] is JArray boughtTogetherArray)
                    {
                        recommendedNames.AddRange(boughtTogetherArray.Select(t => t.ToString()));
                    }

                  
                    var recommendedProducts = await _context.Products
                        .Where(p => recommendedNames.Contains(p.Name) && p.Id != productId && !p.IsHidden)
                        .Select(p => new
                        {
                            p.Id,
                            p.Name,
                            p.Price,
                            p.ImageUrl,
                            CategoryName = p.Category.Name
                        })
                        .Take(5) 
                        .ToListAsync();

                    return Json(new { success = true, data = recommendedProducts });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"Lỗi hệ thống: {ex.Message}" });
            }
        }


        }
}
