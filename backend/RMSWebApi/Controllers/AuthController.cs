using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using OtpNet;
using QRCoder;
using RMSWebApi.Data;
using RMSWebApi.Models;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;


namespace RMSWebApi.Controllers
{
    [Route("api/[controller]/[action]")]
    [ApiController]
    public class AuthController : ControllerBase
    {

   
        private readonly ApiContext _context;
        private readonly IConfiguration _config;
        private readonly IPasswordHasher<UsersR> _hasher;

        public AuthController(ApiContext context, IConfiguration config, IPasswordHasher<UsersR> hasher)
        {
            // comes form the db
            _context = context;

            // comes from appsettings.json
            _config = config;

            // salted password hashing from ASP.NET Core Identity
            _hasher = hasher;
        }

        // Checks a 6-digit code against the user's secret
        private bool CheckCode(string secret, string code)
        {
            var totp = new Totp(Base32Encoding.ToBytes(secret));
            return totp.VerifyTotp(code, out _, new VerificationWindow(1, 1));
        }

        //Login: only email and password. If the user turned MFA on, the answer is
        //{ mfaRequired: true } and the login is finished with LoginMfa.
        [EnableRateLimiting("login")]
        [HttpPost]
        public IActionResult Login(LoginRequest request)
        {
            return SignIn(request.Email, request.Password, null);
        }

        //Login, second step for users with MFA on: email, password and the 6-digit code
        [EnableRateLimiting("login")]
        [HttpPost]
        public IActionResult LoginMfa(MfaLoginRequest request)
        {
            return SignIn(request.Email, request.Password, request.Code);
        }

        // The shared login steps. "code" is only used when the user has MFA on.
        private IActionResult SignIn(string email, string password, string? code)
        {
            // first find the user
            var user = _context.UsersR.FirstOrDefault(u => u.Email == email);
            if (user == null) return Unauthorized("Wrong email or password.");

            // second check the password
            var check = _hasher.VerifyHashedPassword(user, user.PasswordHash, password);
            if (check == PasswordVerificationResult.Failed) return Unauthorized("Wrong email or password.");

            // third check the account is active
            if (!user.IsActive) return Unauthorized("This account is deactivated.");

            // then the Multi-Factor-Authentication: if it is on, a correct code is needed
            if (user.TwoFactorEnabled)
            {
                if (string.IsNullOrEmpty(code))
                    return Ok(new { mfaRequired = true });

                if (!CheckCode(user.TwoFactorSecret!, code))
                    return Unauthorized("Wrong code.");
            }

            // if Identity's hashing settings got stronger, store a fresh hash after a successful login
            if (check == PasswordVerificationResult.SuccessRehashNeeded)
            {
                user.PasswordHash = _hasher.HashPassword(user, password);
                _context.SaveChanges();
            }

            // fourth make the token (the wristband)
            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim(ClaimTypes.Role, user.Role)
            };
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["Jwt:Key"]!));
            var token = new JwtSecurityToken(
                issuer: _config["Jwt:Issuer"],
                audience: _config["Jwt:Audience"],
                claims: claims,
                expires: DateTime.Now.AddHours(3),
                signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));

            // lastly send it back
            return Ok(new
            {
                token = new JwtSecurityTokenHandler().WriteToken(token),
                role = user.Role,
                name = user.Email,
                userId = user.Id
            });
        }

        // Register
        [EnableRateLimiting("login")]
        [HttpPost]
        public IActionResult Register(RegisterRequest request)
        {
            // validation rule: password must be strong enough
            if (request.Password.Length < 6)
                return BadRequest("Password must be at least 6 characters.");

            // first is the email already used?
            if (_context.UsersR.Any(user=> user.Email == request.Email))
                return BadRequest("This email is already registered.");

            // second save the login in UsersR
            var user = new UsersR
            {
                Email = request.Email,
                Role = "Customer",
                IsActive = true
            };
            user.PasswordHash = _hasher.HashPassword(user, request.Password);
            _context.UsersR.Add(user);
            _context.SaveChanges(); // now user.Id has a value

            // third save the customer details, linked to that login
            var customer = new Customer
            {
                FullName = request.FullName,
                Phone = request.Phone,
                Address = request.Address,
                UserId = user.Id
            };
            _context.Customers.Add(customer);
            _context.SaveChanges();

            return Ok("Account created. You can now log in.");
        }

        [Authorize]
        [HttpGet]
        public IActionResult Me()
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var email = User.FindFirst(ClaimTypes.Email)?.Value;
            var role = User.FindFirst(ClaimTypes.Role)?.Value;
            return Ok(new { userId, email, role });
        }

        // make a secret for the logged-in user (MFA is not on yet)
        [Authorize]
        [HttpPost]
        public IActionResult SetupMfa()
        {
            Guid userId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            var user = _context.UsersR.Find(userId);
            if (user == null) return NotFound();

            if (user.TwoFactorEnabled)
                return BadRequest("MFA is already on.");

            var secret = Base32Encoding.ToString(KeyGeneration.GenerateRandomKey(20));
            user.TwoFactorSecret = secret;
            user.TwoFactorEnabled = false;
            _context.SaveChanges();

            var qrUri = $"otpauth://totp/RMS:{user.Email}?secret={secret}&issuer=RMS";
            return Ok(new { secret, qrUri });
        }

        // turn MFA on, after proving the phone app works
        [Authorize]
        [HttpPost]
        public IActionResult EnableMfa(MfaCodeRequest request)
        {
            Guid userId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            var user = _context.UsersR.Find(userId);
            if (user == null || user.TwoFactorSecret == null) return BadRequest("Run SetupMfa first.");

            if (!CheckCode(user.TwoFactorSecret, request.Code))
                return BadRequest("Wrong code. Try again.");

            user.TwoFactorEnabled = true;
            _context.SaveChanges();
            return Ok("MFA is now on.");
        }

        // Shows the QR code for the secret that is already saved 
        [Authorize]
        [HttpGet]
        public IActionResult MfaQrCode()
        {
            Guid userId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            var user = _context.UsersR.Find(userId);
            if (user == null || user.TwoFactorSecret == null) return BadRequest("Run SetupMfa first.");

            var uri = $"otpauth://totp/RMS:{user.Email}?secret={user.TwoFactorSecret}&issuer=RMS";

            var qrData = new QRCodeGenerator().CreateQrCode(uri, QRCodeGenerator.ECCLevel.Q);
            var png = new PngByteQRCode(qrData).GetGraphic(10);

            return File(png, "image/png");
        }
    }
}