    using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RMSWebApi.Data;
using RMSWebApi.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace RMSWebApi.Controllers
{
    [Route("api/[controller]/[action]")]
    [ApiController]
    public class CategoryController : ControllerBase
    {
        private readonly ApiContext _context;
        private readonly IMemoryCache _cache;

        public CategoryController(ApiContext context, IMemoryCache cache)
        {
            _context = context;
             _cache = cache;
        }

        // CREATE
        [HttpPost]
        [Authorize(Roles = "Admin")]
        public IActionResult Create(CategoryRequest request)
        {
            // The Id is not part of the request: EF generates the Guid when the category is saved
            var category = new Category { Name = request.Name };
            _context.Categories.Add(category);
            _context.SaveChanges();
            _cache.Remove(CacheKeys.Categories);
            _cache.Remove(CacheKeys.Menu);   // the menu shows category names too
            return Ok(category);
        }

        // READ ALL (public, customers need it to browse the menu). Cached.
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var categories = await _cache.GetOrCreateAsync(CacheKeys.Categories, async entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = CacheKeys.Duration;
                return await _context.Categories.AsNoTracking().OrderBy(c => c.Name).ToListAsync();
            });
            return Ok(categories);
        }

        // READ ONE
        [HttpGet("{id:guid}")]
        public IActionResult Get(Guid id)
        {
            var category = _context.Categories.Find(id);
            if (category == null) return NotFound();
            return Ok(category);
        }

        // UPDATE
        [Authorize(Roles = "Admin")]
        [HttpPut]
        public IActionResult Update(Category category)
        {
            var existing = _context.Categories.Find(category.Id);
            if (existing == null) return NotFound();

            existing.Name = category.Name;
            _context.SaveChanges();
            _cache.Remove(CacheKeys.Categories);
            _cache.Remove(CacheKeys.Menu);   // the menu shows category names too
            return Ok(existing);
        }

        // DELETE
        [Authorize(Roles = "Admin")]
        [HttpDelete("{id:guid}")]
        public IActionResult Delete(Guid id)
        {
            var category = _context.Categories.Find(id);
            if (category == null) return NotFound();

            // A category that still has menu items cannot be deleted
            if (_context.MenuItems.Any(m => m.CategoryId == id))
            {
                return BadRequest("This category still has menu items, so it cannot be deleted.");
            }

            _context.Categories.Remove(category);
            _context.SaveChanges();
            _cache.Remove(CacheKeys.Categories);
            _cache.Remove(CacheKeys.Menu);   // the menu shows category names too
            return Ok(category);
        }
    }
}
