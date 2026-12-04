using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RMSWebApi.Data;
using RMSWebApi.Models;
using Microsoft.AspNetCore.Identity;

namespace RMSWebApi.Controllers
{
    [Authorize(Roles = "Admin")]
    [Route("api/[controller]/[action]")]
    [ApiController]
    public class StaffController : ControllerBase
    {
        private readonly ApiContext _context;
        private readonly IPasswordHasher<UsersR> _hasher;

        public StaffController(ApiContext context, IPasswordHasher<UsersR> hasher)
        {
            _context = context;
            _hasher = hasher;
        }

        // READ ALL
        [HttpGet]
        public IActionResult GetAll()
        {
            return Ok(_context.Staffs.Include(staff => staff.Branch).ToList());
        }

        // READ ONE 
        [HttpGet("{id:guid}")]
        public IActionResult Get(Guid id)
        {
            var staff = _context.Staffs.Include(staff => staff.Branch).FirstOrDefault(staff => staff.Id == id);
            if (staff == null) return NotFound();
            return Ok(staff);
        }

        // CREATE
        [HttpPost]
        public IActionResult Create(StaffRequest request)
        {
            
            if (_context.UsersR.Any(user => user.Email == request.Email))
                return BadRequest("This email is already used.");

            // create the login with role Staff
            var user = new UsersR
            {
                Email = request.Email,
                Role = "Staff",
                IsActive = true
            };
            user.PasswordHash = _hasher.HashPassword(user, request.Password);
            _context.UsersR.Add(user);
            _context.SaveChanges(); 

            // create the staff details, linked to that login
            var staff = new Staff
            {
                FullName = request.FullName,
                Phone = request.Phone,
                Position = request.Position,
                IsManager = request.IsManager,
                BranchId = request.BranchId,
                UserId = user.Id
            };
            _context.Staffs.Add(staff);
            _context.SaveChanges();

            return Ok(staff);
        }

        // UPDATE
        [HttpPut]
        public IActionResult Update(Staff staff)
        {
            _context.Staffs.Update(staff);
            _context.SaveChanges();
            return Ok(staff);
        }

        // DELETE
        [HttpDelete("{id:guid}")]
        public IActionResult Delete(Guid id)
        {
            var staff = _context.Staffs.Find(id);
            if (staff == null) return NotFound();

            // delete the staff first (it points to the login)
            _context.Staffs.Remove(staff);

            // delete their login
            var user = _context.UsersR.Find(staff.UserId);
            if (user != null) _context.UsersR.Remove(user);

            _context.SaveChanges();
            return Ok(staff);
        }
    }
}