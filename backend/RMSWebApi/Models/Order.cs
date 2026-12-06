using System.ComponentModel.DataAnnotations.Schema;

namespace RMSWebApi.Models
{
    public class Order
    {
        public Guid Id { get; set; }
        public DateTime OrderDate { get; set; } = DateTime.UtcNow;
        public string Status { get; set; } = "Pending";
        [Column(TypeName = "decimal(18,2)")] public decimal TotalAmount { get; set; }
        public Guid CustomerId { get; set; }
        public Customer? Customer { get; set; }
        public Guid BranchId { get; set; }
        public Branch? Branch { get; set; }
        public List<OrderItem> Items { get; set; } = new();
    }
}
