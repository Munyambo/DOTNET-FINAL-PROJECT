using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RMSWebApi.Data;
using RMSWebApi.Models;
using Microsoft.Extensions.Caching.Memory;

namespace RMSWebApi.Controllers
{
    [Route("api/[controller]/[action]")]
    [ApiController]
    public class MenuItemController : ControllerBase
    {
        private readonly ApiContext _context;
        private readonly IMemoryCache _cache;

        public MenuItemController(ApiContext context, IMemoryCache cache)
        {
            _context = context;
            _cache = cache;
        }

        // Checks the parts of a menu item that the [Required] attributes cannot check
        private string? Validate(decimal price, Guid categoryId)
        {
            if (price < 0) return "Price cannot be negative.";
            if (!_context.Categories.Any(c => c.Id == categoryId)) return "This category does not exist.";
            return null;
        }

        // CREATE
        [HttpPost]
        [Authorize(Roles = "Admin")]
        public IActionResult Create(MenuItemRequest request)
        {
            var error = Validate(request.Price, request.CategoryId);
            if (error != null) return BadRequest(error);

            // The Id is not part of the request: EF generates the Guid when the item is saved.
            // Only CategoryId counts, so no category can be created from the body.
            var item = new MenuItem
            {
                Name = request.Name,
                Price = request.Price,
                Description = request.Description,
                IsAvailable = request.IsAvailable,
                CategoryId = request.CategoryId
            };
            _context.MenuItems.Add(item);
            _context.SaveChanges();
            _cache.Remove(CacheKeys.Menu);   // the menu changed: the next visitor gets the fresh one
            return Ok(item);
        }

        // READ ALL, including items that are not available (for managing the menu)
        [HttpGet]
        [Authorize(Roles = "Admin,Staff")]
        public IActionResult GetAll()
        {
            var items = _context.MenuItems
                .Include(m => m.Category)
                .OrderBy(m => m.Name)
                .ToList();
            return Ok(items);
        }

        // READ AVAILABLE ONLY (public, this is the customer menu), optionally for one category.
        // Cached: the database is asked at most once a minute, or right after the menu changes.
        [HttpGet]
        public async Task<IActionResult> GetAvailable(Guid? categoryId)
        {
            var menu = await _cache.GetOrCreateAsync(CacheKeys.Menu, async entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = CacheKeys.Duration;
                return await _context.MenuItems
                    .AsNoTracking()
                    .Include(m => m.Category)
                    .Where(m => m.IsAvailable)
                    .OrderBy(m => m.Name)
                    .ToListAsync();
            });

            var items = categoryId == null ? menu! : menu!.Where(m => m.CategoryId == categoryId).ToList();
            return Ok(items);
        }

        // READ ONE
        [HttpGet("{id:guid}")]
        public IActionResult Get(Guid id)
        {
            var item = _context.MenuItems.Include(m => m.Category).FirstOrDefault(m => m.Id == id);
            if (item == null) return NotFound();
            return Ok(item);
        }

        // UPDATE
        [Authorize(Roles = "Admin")]
        [HttpPut]
        public IActionResult Update(MenuItem item)
        {
            var existing = _context.MenuItems.Find(item.Id);
            if (existing == null) return NotFound();

            var error = Validate(item.Price, item.CategoryId);
            if (error != null) return BadRequest(error);

            existing.Name = item.Name;
            existing.Price = item.Price;
            existing.Description = item.Description;
            existing.IsAvailable = item.IsAvailable;
            existing.CategoryId = item.CategoryId;
            _context.SaveChanges();
            _cache.Remove(CacheKeys.Menu);   // the menu changed: the next visitor gets the fresh one
            return Ok(existing);
        }

        // DELETE
        [Authorize(Roles = "Admin")]
        [HttpDelete("{id:guid}")]
        public IActionResult Delete(Guid id)
        {
            var item = _context.MenuItems.Find(id);
            if (item == null) return NotFound();

            // An item that is in past orders cannot be deleted (the orders would lose their history).
            // Mark it as not available instead.
            if (_context.OrderItems.Any(o => o.MenuItemId == id))
            {
                return BadRequest("This menu item is in past orders, so it cannot be deleted. Set it as not available instead.");
            }

            _context.MenuItems.Remove(item);
            _context.SaveChanges();
            _cache.Remove(CacheKeys.Menu);   // the menu changed: the next visitor gets the fresh one
            return Ok(item);
        }
    }
}
