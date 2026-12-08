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

        // How many wrong MFA codes in a row, and until when MFA is locked
        public int FailedMfaAttempts { get; set; }
        public DateTime? MfaLockedUntil { get; set; }

        public void TurnOffMfa()
        {
            TwoFactorEnabled = false;
            TwoFactorSecret = null;
            LastUsedTotpStep = null;
            FailedMfaAttempts = 0;
            MfaLockedUntil = null;
        }
    }
}

