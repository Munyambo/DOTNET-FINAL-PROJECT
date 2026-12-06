using System.ComponentModel.DataAnnotations;

namespace RMSWebApi.Models
{
    // What a client sends to create a menu item. There is no Id: the server generates the Guid.
    public class MenuItemRequest
    {
        [Required] public string Name { get; set; } = "";
        public decimal Price { get; set; }
        public string? Description { get; set; }
        public bool IsAvailable { get; set; } = true;
        public Guid CategoryId { get; set; }
    }
}
