using System.ComponentModel.DataAnnotations;

namespace RMSWebApi.Models
{
    // What the admin sends to set how many portions of a dish a branch has
    public class StockRequest
    {
        public Guid BranchId { get; set; }
        public Guid MenuItemId { get; set; }

        [Range(0, 100000, ErrorMessage = "Quantity must be between 0 and 100000.")]
        public int Quantity { get; set; }
    }
}