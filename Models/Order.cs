using System.ComponentModel.DataAnnotations.Schema;

namespace _2280600919_PhanNgocHien_Nhom8.Models
{
    public class Order
    {
        public int Id { get; set; }
        public string UserId { get; set; }
        [ForeignKey("UserId")]
        public AppUser User { get; set; }
        public DateTime OrderDate { get; set; }
        [Column(TypeName = "decimal(18, 2)")]
        public decimal TotalAmount { get; set; }

        [Column(TypeName = "decimal(18, 2)")]
        public decimal SubTotal { get; set; }

        public string? AppliedVoucherCode { get; set; }
        public string Status { get; set; } 
        public List<OrderDetail> OrderDetails { get; set; }
    }
}
