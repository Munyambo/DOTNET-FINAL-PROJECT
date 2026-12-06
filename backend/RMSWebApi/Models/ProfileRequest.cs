namespace RMSWebApi.Models
{
    public class ProfileRequest
    {
        public string FullName { get; set; } = "";
        public string? Phone { get; set; }
        public string? Address { get; set; }
    }
}
