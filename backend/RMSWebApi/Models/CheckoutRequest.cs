namespace RMSWebApi.Models
{
    // What the customer sends to place an order. There is no price here on purpose:
    // prices always come from the database.
    public class CheckoutRequest
    {
        public Guid BranchId { get; set; }
        public List<CheckoutItemRequest> Items { get; set; } = new();
    }

    public class CheckoutItemRequest
    {
        public Guid MenuItemId { get; set; }
        public int Quantity { get; set; }
        public string? SpecialInstructions { get; set; }
    }
}
