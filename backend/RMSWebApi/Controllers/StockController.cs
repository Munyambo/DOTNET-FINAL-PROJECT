using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RMSWebApi.Data;
using RMSWebApi.Models;

namespace RMSWebApi.Controllers
{
    [Route("api/[controller]/[action]")]
    [ApiController]
    public class StockController : ControllerBase
    {
        private readonly ApiContext _context;

        public StockController(ApiContext context)
        {
            _context = context;
        }

        // How many portions of each available dish one branch has (public: the checkout shows "X left").
        // A dish with no stock row at this branch shows 0.
        [HttpGet("{branchId:guid}")]
        public async Task<IActionResult> GetForBranch(Guid branchId)
        {
            if (!await _context.Branches.AnyAsync(b => b.Id == branchId)) return NotFound("This branch does not exist.");

            var stock = await _context.BranchStocks
                .AsNoTracking()
                .Where(s => s.BranchId == branchId)
                .ToDictionaryAsync(s => s.MenuItemId, s => s.Quantity);

            var items = await _context.MenuItems
                .AsNoTracking()
                .Where(m => m.IsAvailable)
                .OrderBy(m => m.Name)
                .Select(m => new { m.Id, m.Name })
                .ToListAsync();

            return Ok(items.Select(m => new
            {
                menuItemId = m.Id,
                menuItemName = m.Name,
                quantity = stock.GetValueOrDefault(m.Id)   // no row = 0
            }));
        }

        // The admin sets the portions of a dish at a branch (creates the row the first time)
        [Authorize(Roles = "Admin")]
        [HttpPut]
        public async Task<IActionResult> Set(StockRequest request)
        {
            if (!await _context.Branches.AnyAsync(b => b.Id == request.BranchId)) return BadRequest("This branch does not exist.");
            if (!await _context.MenuItems.AnyAsync(m => m.Id == request.MenuItemId)) return BadRequest("This menu item does not exist.");

            var stock = await _context.BranchStocks
                .FirstOrDefaultAsync(s => s.BranchId == request.BranchId && s.MenuItemId == request.MenuItemId);

            if (stock == null)
            {
                stock = new BranchStock { BranchId = request.BranchId, MenuItemId = request.MenuItemId };
                _context.BranchStocks.Add(stock);
            }
            stock.Quantity = request.Quantity;

            await _context.SaveChangesAsync();
            return Ok(new { stock.BranchId, stock.MenuItemId, stock.Quantity });
        }
    }
}