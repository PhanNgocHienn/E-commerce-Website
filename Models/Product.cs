using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;


namespace _2280600919_PhanNgocHien_Nhom8.Models
{
    public class Product
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Tên sản phẩm là bắt buộc.")]
        [Display(Name = "Tên Sản phẩm")]
        public string Name { get; set; }



        [Required(ErrorMessage = "Giá sản phẩm là bắt buộc.")]
        [Column(TypeName = "decimal(18, 2)")]
        [Display(Name = "Giá")]
        public decimal Price { get; set; }

        [Display(Name = "Mô tả")]
        public string Description { get; set; }

        public string? ImageUrl { get; set; }
   

        [NotMapped]
        [Display(Name = "Tải lên hình ảnh")]
        public IFormFile? ImageFile { get; set; }

        [Display(Name = "Danh mục")]
        public int? CategoryId { get; set; }
        public Category? Category { get; set; }

        public bool IsHidden { get; set; } = false;

     
        public virtual ICollection<Review> Reviews { get; set; } = new List<Review>();
        public virtual ICollection<OrderDetail> OrderDetails { get; set; } = new List<OrderDetail>();
    }
}
