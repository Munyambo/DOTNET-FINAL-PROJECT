using System.ComponentModel.DataAnnotations;

namespace RMSWebApi.Models
{
    // What a client sends to create a branch. There is no Id: the server generates the Guid.
    public class BranchRequest
    {
        [Required] public string Name { get; set; } = "";
        public string? Address { get; set; }
        public string? Phone { get; set; }
    }
}
