using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace _2280600919_PhanNgocHien_Nhom8.Models {  
    public class Category
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Tên danh mục là bắt buộc")]
        [Display(Name = "Tên Danh mục")]
        public string Name { get; set; }

      
        [Display(Name = "Danh mục cha")]
        public int? ParentCategoryId { get; set; }
        [ForeignKey("ParentCategoryId")]
        public virtual Category ParentCategory { get; set; }

       
        public virtual ICollection<Category> SubCategories { get; set; } = new List<Category>();

        
        public virtual ICollection<Product> Products { get; set; } = new List<Product>();
    }
}
