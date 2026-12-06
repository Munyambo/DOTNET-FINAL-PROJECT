    using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RMSWebApi.Data;
using RMSWebApi.Models;

namespace RMSWebApi.Controllers
{
    [Route("api/[controller]/[action]")]
    [ApiController]
    public class CategoryController : ControllerBase
    {
        private readonly ApiContext _context;

        public CategoryController(ApiContext context)
        {
            _context = context;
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
            return Ok(category);
        }

        // READ ALL (public, customers need it to browse the menu)
        [HttpGet]
        public IActionResult GetAll()
        {
            return Ok(_context.Categories.OrderBy(c => c.Name).ToList());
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
            return Ok(category);
        }
    }
}
