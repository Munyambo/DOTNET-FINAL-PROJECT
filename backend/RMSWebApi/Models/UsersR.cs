namespace RMSWebApi.Models
{
    public class UsersR
    {
        public Guid Id { get; set; }
        public string Email { get; set; } = "";
        public string PasswordHash { get; set; } = "";
        public string Role { get; set; } = "";
        public bool IsActive { get; set; } = true;
        public string? TwoFactorSecret { get; set; }
        public bool TwoFactorEnabled { get; set; }
    }
}

