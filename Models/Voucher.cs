using System.ComponentModel.DataAnnotations;

using System.ComponentModel.DataAnnotations.Schema;
namespace _2280600919_PhanNgocHien_Nhom8.Models
{
    public class Voucher
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Mã voucher là bắt buộc.")]
        [Display(Name = "Mã Voucher")]  
        public string Code { get; set; }

        [Required]
        [Display(Name = "Loại giảm giá")] 
        public DiscountType DiscountType { get; set; }

        [Required(ErrorMessage = "Giá trị giảm giá là bắt buộc.")]
        [Range(0.01, double.MaxValue, ErrorMessage = "Giá trị phải lớn hơn 0.")]
        [Display(Name = "Giá trị giảm")] 
        [Column(TypeName = "decimal(18, 2)")]
        public decimal DiscountValue { get; set; }

        [Required(ErrorMessage = "Giá trị đơn hàng tối thiểu là bắt buộc.")]
        [Display(Name = "Đơn hàng tối thiểu")] 
        [Column(TypeName = "decimal(18, 2)")]
        public decimal MinAmount { get; set; } = 0;

        [Required]
        [Display(Name = "Ngày bắt đầu")]
        public DateTime StartDate { get; set; }

        [Required]
        [Display(Name = "Ngày kết thúc")] 
        public DateTime EndDate { get; set; }

        [Required(ErrorMessage = "Số lần sử dụng tối đa là bắt buộc.")]
        [Range(1, int.MaxValue, ErrorMessage = "Số lần sử dụng phải ít nhất là 1.")]
        [Display(Name = "Số lần sử dụng tối đa")] 
        public int MaxUsage { get; set; }

        public int UsageCount { get; set; } = 0;

        [Display(Name = "Kích hoạt")] 
        public bool IsActive { get; set; } = true;
    }
}
