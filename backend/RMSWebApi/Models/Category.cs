using System.ComponentModel.DataAnnotations;

namespace RMSWebApi.Models
{
    public class Category
    {
        public Guid Id { get; set; }
        [Required] public string Name { get; set; } = "";
    }
}
