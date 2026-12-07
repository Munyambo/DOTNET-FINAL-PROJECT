namespace RMSWebApi.Models
{
    // Turning MFA off needs the password and a current code, not just a login token
    public class DisableMfaRequest
    {
        public string Password { get; set; } = "";
        public string Code { get; set; } = "";
    }
}
