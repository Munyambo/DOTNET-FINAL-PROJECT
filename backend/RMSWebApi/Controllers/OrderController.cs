using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RMSWebApi.Data;
using RMSWebApi.Models;
using System.Security.Claims;
using Microsoft.AspNetCore.RateLimiting;

namespace RMSWebApi.Controllers
{
    [Route("api/[controller]/[action]")]
    [ApiController]
    public class OrderController : ControllerBase
    {
        private readonly ApiContext _context;

        public OrderController(ApiContext context)
        {
            _context = context;
        }

        // Who is logged in? Read it from the token
        private Guid GetUserId()
        {
            return Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        }

        // Admin sees every branch (branchId = null), staff only their own branch.
        // Returns false for a staff login that has no staff record.
        private bool TryGetBranchScope(out Guid? branchId)
        {
            branchId = null;
            if (User.IsInRole("Admin")) return true;

            var staff = _context.Staffs.FirstOrDefault(s => s.UserId == GetUserId());
            if (staff == null) return false;

            branchId = staff.BranchId;
            return true;
        }

        private IQueryable<Order> OrdersWithDetails()
        {
            return _context.Orders
                .Include(o => o.Customer)
                .Include(o => o.Branch)
                .Include(o => o.Items).ThenInclude(i => i.MenuItem);
        }

        // The shape sent back to the client (no passwords, no login ids)
        private static object ToDto(Order o)
        {
            return new
            {
                o.Id,
                o.OrderDate,
                o.Status,
                o.TotalAmount,
                o.CustomerId,
                CustomerName = o.Customer?.FullName,
                o.BranchId,
                BranchName = o.Branch?.Name,
                Items = o.Items.Select(i => new
                {
                    i.Id,
                    i.MenuItemId,
                    MenuItemName = i.MenuItem?.Name,
                    i.Quantity,
                    i.SpecialInstructions,
                    i.UnitPrice
                })
            };
        }

        // CHECKOUT: the customer places an order
        [Authorize(Roles = "Customer")]
        [EnableRateLimiting("orders")]
        [HttpPost]
        public IActionResult Checkout(CheckoutRequest request)
        {
            var customer = _context.Customers.FirstOrDefault(c => c.UserId == GetUserId());
            if (customer == null) return BadRequest("Customer profile not found.");

            if (request.Items.Count == 0) return BadRequest("The order has no items.");
            if (request.Items.Any(i => i.Quantity <= 0)) return BadRequest("Every quantity must be at least 1.");
            if (!_context.Branches.Any(b => b.Id == request.BranchId)) return BadRequest("This branch does not exist.");

            // read the real prices from the database, never from the client
            var ids = request.Items.Select(i => i.MenuItemId).Distinct().ToList();
            var menuItems = _context.MenuItems.Where(m => ids.Contains(m.Id)).ToDictionary(m => m.Id);

            foreach (var line in request.Items)
            {
                if (!menuItems.TryGetValue(line.MenuItemId, out var menuItem))
                    return BadRequest("A menu item in your order does not exist.");
                if (!menuItem.IsAvailable)
                    return BadRequest($"{menuItem.Name} is not available.");
            }

            // STOCK: how many portions of each dish this order needs
            // (the same dish can be on several lines, so add them up)
            var needed = request.Items
                .GroupBy(i => i.MenuItemId)
                .ToDictionary(g => g.Key, g => g.Sum(i => i.Quantity));

            // the stock rows of this branch for these dishes (no row = 0 portions)
            var stocks = _context.BranchStocks
                .Where(s => s.BranchId == request.BranchId && ids.Contains(s.MenuItemId))
                .ToDictionary(s => s.MenuItemId);

            foreach (var (menuItemId, quantity) in needed)
            {
                int available = stocks.TryGetValue(menuItemId, out var stock) ? stock.Quantity : 0;
                if (available < quantity)
                {
                    var name = menuItems[menuItemId].Name;
                    return BadRequest(available == 0
                        ? $"Sorry, {name} is out of stock at this branch."
                        : $"Sorry, only {available} {name} left at this branch.");
                }
            }

            // enough of everything: take the portions out of the stock
            // (saved together with the order below: all or nothing)
            foreach (var (menuItemId, quantity) in needed)
                stocks[menuItemId].Quantity -= quantity;

            var order = new Order
            {
                CustomerId = customer.Id,
                BranchId = request.BranchId,
                Status = OrderStatus.Pending,
                OrderDate = DateTime.UtcNow
            };
            foreach (var line in request.Items)
            {
                order.Items.Add(new OrderItem
                {
                    MenuItemId = line.MenuItemId,
                    Quantity = line.Quantity,
                    SpecialInstructions = line.SpecialInstructions,
                    UnitPrice = menuItems[line.MenuItemId].Price // price at the time of the order
                });
            }
            order.TotalAmount = order.Items.Sum(i => i.UnitPrice * i.Quantity);

            // one SaveChanges saves the order, its items AND the new stock together (all or nothing)
            _context.Orders.Add(order);
            try
            {
                _context.SaveChanges();
            }
            catch (DbUpdateConcurrencyException)
            {
                // another order changed the same stock between our read and our save
                return Conflict("The stock just changed while you were ordering. Please try again.");
            }

            return Ok(ToDto(OrdersWithDetails().First(o => o.Id == order.Id)));
        }

        // GET MINE: the logged-in customer's orders, newest first
        [Authorize(Roles = "Customer")]
        [HttpGet]
        public IActionResult GetMine()
        {
            var customer = _context.Customers.FirstOrDefault(c => c.UserId == GetUserId());
            if (customer == null) return NotFound("Profile not found.");

            var orders = OrdersWithDetails()
                .Where(o => o.CustomerId == customer.Id)
                .OrderByDescending(o => o.OrderDate)
                .ToList();
            return Ok(orders.Select(ToDto));
        }

        // GET MINE BY ID: one of the logged-in customer's own orders
        [Authorize(Roles = "Customer")]
        [HttpGet("{id:guid}")]
        public IActionResult GetMineById(Guid id)
        {
            var customer = _context.Customers.FirstOrDefault(c => c.UserId == GetUserId());
            if (customer == null) return NotFound("Profile not found.");

            // someone else's order is reported as "not found", not "forbidden"
            var order = OrdersWithDetails().FirstOrDefault(o => o.Id == id && o.CustomerId == customer.Id);
            if (order == null) return NotFound();
            return Ok(ToDto(order));
        }

        // GET ALL: staff see their own branch, admin sees all branches
        [Authorize(Roles = "Admin,Staff")]
        [HttpGet]
        public IActionResult GetAll()
        {
            if (!TryGetBranchScope(out var branchId)) return Forbid();

            var orders = OrdersWithDetails()
                .Where(o => branchId == null || o.BranchId == branchId)
                .OrderByDescending(o => o.OrderDate)
                .ToList();
            return Ok(orders.Select(ToDto));
        }

        // GET ONE: staff only for their own branch
        [Authorize(Roles = "Admin,Staff")]
        [HttpGet("{id:guid}")]
        public IActionResult Get(Guid id)
        {
            if (!TryGetBranchScope(out var branchId)) return Forbid();

            var order = OrdersWithDetails().FirstOrDefault(o => o.Id == id && (branchId == null || o.BranchId == branchId));
            if (order == null) return NotFound();
            return Ok(ToDto(order));
        }

        // UPDATE STATUS: staff only for their own branch. Completed and Cancelled orders are final.
        [Authorize(Roles = "Admin,Staff")]
        [HttpPut("{id:guid}")]
        public IActionResult UpdateStatus(Guid id, UpdateStatusRequest request)
        {
            var status = OrderStatus.All.FirstOrDefault(s => s.Equals(request.Status?.Trim(), StringComparison.OrdinalIgnoreCase));
            if (status == null) return BadRequest($"Status must be one of: {string.Join(", ", OrderStatus.All)}.");

            if (!TryGetBranchScope(out var branchId)) return Forbid();

            var order = _context.Orders.FirstOrDefault(o => o.Id == id && (branchId == null || o.BranchId == branchId));
            if (order == null) return NotFound();

            if (OrderStatus.Final.Contains(order.Status))
                return BadRequest($"This order is {order.Status} and can no longer be changed.");

            order.Status = status;
            _context.SaveChanges();

            return Ok(ToDto(OrdersWithDetails().First(o => o.Id == id)));
        }
    }
}
