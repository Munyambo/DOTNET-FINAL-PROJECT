using System.ComponentModel.DataAnnotations;

namespace RMSWebApi.Models
{
    public class Customer
    {
        public Guid Id { get; set; }
        [Required] public string FullName { get; set; } = "";
        public string? Phone { get; set; }
        public string? Address { get; set; }
        public Guid? UserId { get; set; }
    }
}
