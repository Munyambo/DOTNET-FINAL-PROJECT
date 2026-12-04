using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RMSWebApi.Data;
using RMSWebApi.Models;

namespace RMSWebApi.Controllers
{
    [Route("api/[controller]/[action]")]
    [ApiController]
    public class MenuItemController : ControllerBase
    {
        private readonly ApiContext _context;

        public MenuItemController(ApiContext context)
        {
            _context = context;
        }

        // Checks the parts of a menu item that the [Required] attributes cannot check
        private string? Validate(MenuItem item)
        {
            if (item.Price < 0) return "Price cannot be negative.";
            if (!_context.Categories.Any(c => c.Id == item.CategoryId)) return "This category does not exist.";
            return null;
        }

        // CREATE
        [HttpPost]
        [Authorize(Roles = "Admin")]
        public IActionResult Create(MenuItem item)
        {
            var error = Validate(item);
            if (error != null) return BadRequest(error);

            item.Id = Guid.Empty; // EF makes the Guid, ignore what the client sent
            item.Category = null; // only CategoryId counts, do not create a category from the body
            _context.MenuItems.Add(item);
            _context.SaveChanges();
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

        // READ AVAILABLE ONLY (public, this is the customer menu), optionally for one category
        [HttpGet]
        public IActionResult GetAvailable(Guid? categoryId)
        {
            var items = _context.MenuItems
                .Include(m => m.Category)
                .Where(m => m.IsAvailable && (categoryId == null || m.CategoryId == categoryId))
                .OrderBy(m => m.Name)
                .ToList();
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

            var error = Validate(item);
            if (error != null) return BadRequest(error);

            existing.Name = item.Name;
            existing.Price = item.Price;
            existing.Description = item.Description;
            existing.IsAvailable = item.IsAvailable;
            existing.CategoryId = item.CategoryId;
            _context.SaveChanges();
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
            return Ok(item);
        }
    }
}
