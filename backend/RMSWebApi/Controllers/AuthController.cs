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

        // Checks a 6-digit code against the user's secret and marks it as used.
        // The caller must call SaveChanges() when this returns true.
        private bool UseCode(UsersR user, string code)
        {
            var totp = new Totp(Base32Encoding.ToBytes(user.TwoFactorSecret!));
            if (!totp.VerifyTotp(code, out long step, new VerificationWindow(1, 1))) return false;

            // this code (or a newer one) was already used
            if (user.LastUsedTotpStep != null && step <= user.LastUsedTotpStep) return false;

            user.LastUsedTotpStep = step;
            return true;
        }

        // Is MFA locked for this user? (after too many wrong codes)
        private bool IsMfaLocked(UsersR user, out int secondsLeft)
        {
            secondsLeft = 0;
            if (user.MfaLockedUntil == null || user.MfaLockedUntil <= DateTime.UtcNow) return false;

            secondsLeft = (int)Math.Ceiling((user.MfaLockedUntil.Value - DateTime.UtcNow).TotalSeconds);
            return true;
        }

        // Checks the code AND counts wrong ones: after too many, MFA is locked for a while.
        // The caller must call SaveChanges() in both cases (right or wrong).
        private bool CheckCodeWithLockout(UsersR user, string code)
        {
            if (UseCode(user, code))
            {
                user.FailedMfaAttempts = 0;
                user.MfaLockedUntil = null;
                return true;
            }

            user.FailedMfaAttempts++;
            int maxWrong = _config.GetValue("RateLimits:MfaMaxWrongCodes", 5);
            if (user.FailedMfaAttempts >= maxWrong)
            {
                int minutes = _config.GetValue("RateLimits:MfaLockoutMinutes", 1);
                user.MfaLockedUntil = DateTime.UtcNow.AddMinutes(minutes);
                user.FailedMfaAttempts = 0;
            }
            return false;
        }




        //Login
        [EnableRateLimiting("login")]
        [HttpPost]
        public IActionResult Login(LoginRequest request)
        {
            // first find the user
            var user = _context.UsersR.FirstOrDefault(u => u.Email == request.Email);
            if (user == null) return Unauthorized("Wrong email or password.");

            // second check the password
            var check = _hasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);
            if (check == PasswordVerificationResult.Failed) return Unauthorized("Wrong email or password.");

            // third check the account is active
            if (!user.IsActive) return Unauthorized("This account is deactivated.");

            // then the Multi-Factor-Authentication: if it is on, a correct code is needed
            if (user.TwoFactorEnabled)
            {
                if (string.IsNullOrEmpty(request.Code))
                    return Ok(new { mfaRequired = true });

                if (!UseCode(user, request.Code))
                    return Unauthorized("Wrong code.");
                _context.SaveChanges();
            }

            // if Identity's hashing settings got stronger, store a fresh hash after a successful login
            if (check == PasswordVerificationResult.SuccessRehashNeeded)
            {
                user.PasswordHash = _hasher.HashPassword(user, request.Password);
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
            var mfaEnabled = Guid.TryParse(userId, out var id) && _context.UsersR.Any(u => u.Id == id && u.TwoFactorEnabled);
            return Ok(new { userId, email, role, mfaEnabled });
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

            if (IsMfaLocked(user, out int wait))
                return StatusCode(429, $"Too many wrong codes. Try again in {wait} seconds.");

            if (!CheckCodeWithLockout(user, request.Code))
            {
                _context.SaveChanges();   // save the wrong-code counter (and the lock)
                return BadRequest("Wrong code. Try again.");
            }

            user.TwoFactorEnabled = true;
            _context.SaveChanges();
            return Ok("MFA is now on.");
        }

        // turn your own MFA off
        [Authorize]
        [EnableRateLimiting("login")]
        [HttpPost]
        public IActionResult DisableMfa(DisableMfaRequest request)
        {
            Guid userId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            var user = _context.UsersR.Find(userId);
            if (user == null) return NotFound();
            if (!user.TwoFactorEnabled) return BadRequest("MFA is not on.");

            var passwordOk = _hasher.VerifyHashedPassword(user, user.PasswordHash, request.Password) != PasswordVerificationResult.Failed;
            if (!passwordOk || !UseCode(user, request.Code))
                return BadRequest("Wrong password or code.");

            user.TurnOffMfa();
            _context.SaveChanges();
            return Ok("MFA is now off.");
        }

        // an Admin turns off MFA for a customer or staff member who lost their phone
        [Authorize(Roles = "Admin")]
        [HttpPut("{userId:guid}")]
        public IActionResult ResetMfa(Guid userId)
        {
            var user = _context.UsersR.Find(userId);
            if (user == null) return NotFound("This user has no login.");

            // admin accounts are only reset from the command line (reset-mfa)
            if (user.Role == "Admin") return BadRequest("An admin's MFA cannot be reset here.");

            user.TurnOffMfa();
            _context.SaveChanges();
            return Ok($"MFA is now off for {user.Email}.");
        }

        // Shows the QR code for the secret that is already saved 
        [Authorize]
        [HttpGet]
        public IActionResult MfaQrCode()
        {
            Guid userId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            var user = _context.UsersR.Find(userId);
            if (user == null || user.TwoFactorSecret == null) return BadRequest("Run SetupMfa first.");

            // once MFA is on, the secret must not be shown again
            if (user.TwoFactorEnabled) return BadRequest("MFA is already on.");

            var uri = $"otpauth://totp/RMS:{user.Email}?secret={user.TwoFactorSecret}&issuer=RMS";

            var qrData = new QRCodeGenerator().CreateQrCode(uri, QRCodeGenerator.ECCLevel.Q);
            var png = new PngByteQRCode(qrData).GetGraphic(10);

            return File(png, "image/png");
        }
    }
}