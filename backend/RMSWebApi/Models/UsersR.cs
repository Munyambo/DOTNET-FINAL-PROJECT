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

        // The 30-second time step of the last accepted code, so a code works only once
        public long? LastUsedTotpStep { get; set; }

        public void TurnOffMfa()
        {
            TwoFactorEnabled = false;
            TwoFactorSecret = null;
            LastUsedTotpStep = null;
        }
    }
}

