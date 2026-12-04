using System.ComponentModel.DataAnnotations;

namespace RMSWebApi.Models
{
    // Second step of login for users who turned on MFA: email, password and the 6-digit code
    public class MfaLoginRequest : LoginRequest
    {
        [Required] public string Code { get; set; } = "";
    }
}
