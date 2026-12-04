using System.ComponentModel.DataAnnotations;

namespace RMSWebApi.Models
{
    // What a client sends to create a category. There is no Id: the server generates the Guid.
    public class CategoryRequest
    {
        [Required] public string Name { get; set; } = "";
    }
}
