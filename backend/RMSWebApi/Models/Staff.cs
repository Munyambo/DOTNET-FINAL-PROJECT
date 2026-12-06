using System.ComponentModel.DataAnnotations;

namespace RMSWebApi.Models
{
    public class Staff
    {
        public Guid Id { get; set; }
        [Required] public string FullName { get; set; } = "";
        public string? Phone { get; set; }
        public string? Position { get; set; }
        public bool IsManager { get; set; }
        public Guid BranchId { get; set; }
        public Branch? Branch { get; set; }
        public Guid? UserId { get; set; }
    }
}
