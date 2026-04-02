using System.ComponentModel.DataAnnotations;

namespace _2280600919_PhanNgocHien_Nhom8.Models
{
    public class Review
    {
        public int Id { get; set; }

        [Required]
        [Range(1, 5, ErrorMessage = "Vui lòng cho điểm từ 1 đến 5 sao.")]
        public int Rating { get; set; } 

        [StringLength(500, ErrorMessage = "Bình luận không được vượt quá 500 ký tự.")]
        public string? Comment { get; set; } 

        public DateTime ReviewDate { get; set; }

       
        public int ProductId { get; set; }
        public Product Product { get; set; }

       
        public string UserId { get; set; }
        public AppUser User { get; set; }
    }
}
