using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RMSWebApi.Data;
using RMSWebApi.Models;
using System.Security.Claims;

namespace RMSWebApi.Controllers
{
    [Authorize(Roles = "Customer")]  // only customers have a profile that's why we limit access to this controller to customers only
    [Route("api/[controller]/[action]")]
    [ApiController]
    public class ProfileController : ControllerBase
    {
        private readonly ApiContext _context;

        public ProfileController(ApiContext context)
        {
            _context = context;
        }

        // Who is logged in? Read it from the token
        private Guid GetUserId()
        {
            return Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        }

        // READ ONE
        [HttpGet]
        public IActionResult GetMine()
        {
            Guid userId = GetUserId();

            var customer = _context.Customers.FirstOrDefault(c => c.UserId == userId);
            if (customer == null) return NotFound("Profile not found.");

            var user = _context.UsersR.Find(userId);

            return Ok(new
            {
                customer.FullName,
                Email = user?.Email,
                customer.Phone,
                customer.Address
            });
        }

        // UPDATE
        [HttpPut]
        public IActionResult UpdateMine(ProfileRequest request)
        {
            Guid userId = GetUserId();

            var customer = _context.Customers.FirstOrDefault(c => c.UserId == userId);
            if (customer == null) return NotFound("Profile not found.");

            customer.FullName = request.FullName;
            customer.Phone = request.Phone;
            customer.Address = request.Address;
            _context.SaveChanges();

            return Ok("Profile updated.");
        }
    }
}