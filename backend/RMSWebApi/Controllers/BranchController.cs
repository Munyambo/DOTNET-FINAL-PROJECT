using Microsoft.AspNetCore.Mvc;
using RMSWebApi.Data;
using RMSWebApi.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace RMSWebApi.Controllers
{
    [Route("api/[controller]/[action]")]
    [ApiController]
    public class BranchController : ControllerBase
    {
        private readonly ApiContext _context;
        private readonly IMemoryCache _cache;

        public BranchController(ApiContext context, IMemoryCache cache)
        {
            _context = context;
            _cache = cache;
        }

        //CREATE
        [HttpPost]
        [Authorize(Roles = "Admin")]
        public IActionResult Create(BranchRequest request)
        {
            // The Id is not part of the request: EF generates the Guid when the branch is saved
            var branch = new Branch
            {
                Name = request.Name,
                Address = request.Address,
                Phone = request.Phone
            };
            _context.Branches.Add(branch);
            _context.SaveChanges();
            _cache.Remove(CacheKeys.Branches);
            return Ok(branch);
        }

        //VIEW ALL (public: customers choose a branch at checkout). Cached.
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var branches = await _cache.GetOrCreateAsync(CacheKeys.Branches, async entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = CacheKeys.Duration;
                return await _context.Branches.AsNoTracking().ToListAsync();
            });
            return Ok(branches);
        }

        //VIEW ONE

        [HttpGet("{id:guid}")]
        public IActionResult Get(Guid id)
        {
            var branch = _context.Branches.Find(id);
            if (branch == null)
            {
                return NotFound();
            }
            return Ok(branch);
        }

        //UPDATE
        [Authorize(Roles = "Admin")]
        [HttpPut]
        public IActionResult Update(Branch branch)
        {
            _context.Branches.Update(branch);
            _context.SaveChanges();
            _cache.Remove(CacheKeys.Branches);
            return Ok(branch);
        }

        //DELETE
        [Authorize(Roles = "Admin")]
        [HttpDelete("{id:guid}")]
        public IActionResult Delete(Guid id)
        {
            var branch = _context.Branches.Find(id);
            if (branch == null)
            {
                return NotFound();
            }

            // A branch that still has staff or orders cannot be deleted
            if (_context.Staffs.Any(s => s.BranchId == id) || _context.Orders.Any(o => o.BranchId == id))
            {
                return BadRequest("This branch still has staff or orders, so it cannot be deleted.");
            }

            _context.Branches.Remove(branch);
            _context.SaveChanges();
            _cache.Remove(CacheKeys.Branches);
            return Ok(branch);
        }
    }
}