using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RMSWebApi.Data;
using RMSWebApi.Models;

namespace RMSWebApi.Controllers
{
    // Sales figures only count Completed orders (Cancelled, Pending, Preparing and Ready
    // orders are not sales yet). Dates are whole days in UTC, because OrderDate is stored in UTC.
    [Authorize(Roles = "Admin")]
    [Route("api/[controller]/[action]")]
    [ApiController]
    public class ReportsController : ControllerBase
    {
        private readonly ApiContext _context;

        public ReportsController(ApiContext context)
        {
            _context = context;
        }

        // Orders placed from the start of "from" up to and including the whole day "to".
        // Either one can be left out. Returns null when the range is not valid.
        private IQueryable<Order>? OrdersInRange(DateOnly? from, DateOnly? to)
        {
            if (from != null && to != null && from > to) return null;

            var orders = _context.Orders.AsQueryable();
            if (from != null)
            {
                var start = from.Value.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
                orders = orders.Where(o => o.OrderDate >= start);
            }
            if (to != null)
            {
                var end = to.Value.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
                orders = orders.Where(o => o.OrderDate < end);
            }
            return orders;
        }

        private const string BadRange = "'from' must not be after 'to'.";

        // DASHBOARD: the numbers for the home page of the admin
        [HttpGet]
        public IActionResult Dashboard()
        {
            return Ok(new
            {
                TotalOrders = _context.Orders.Count(),
                PendingOrders = _context.Orders.Count(o => o.Status == OrderStatus.Pending),
                TotalSales = _context.Orders
                    .Where(o => o.Status == OrderStatus.Completed)
                    .Sum(o => (decimal?)o.TotalAmount) ?? 0m
            });
        }

        // SALES PER BRANCH: every branch (also those with no sales), A to Z
        [HttpGet]
        public IActionResult SalesPerBranch([FromQuery(Name = "from")] DateOnly? fromDate, [FromQuery(Name = "to")] DateOnly? toDate)
        {
            var orders = OrdersInRange(fromDate, toDate);
            if (orders == null) return BadRequest(BadRange);

            var sales = orders
                .Where(o => o.Status == OrderStatus.Completed)
                .GroupBy(o => o.BranchId)
                .Select(g => new { BranchId = g.Key, Orders = g.Count(), Sales = g.Sum(o => o.TotalAmount) })
                .ToList();

            var result = _context.Branches
                .OrderBy(b => b.Name)
                .ToList()
                .Select(b =>
                {
                    var s = sales.FirstOrDefault(x => x.BranchId == b.Id);
                    return new
                    {
                        BranchId = b.Id,
                        BranchName = b.Name,
                        Orders = s?.Orders ?? 0,
                        Sales = s?.Sales ?? 0m
                    };
                });
            return Ok(result);
        }

        // TOP ITEMS: the 5 menu items sold most (by quantity), best first
        [HttpGet]
        public IActionResult TopItems([FromQuery(Name = "from")] DateOnly? fromDate, [FromQuery(Name = "to")] DateOnly? toDate)
        {
            var orders = OrdersInRange(fromDate, toDate);
            if (orders == null) return BadRequest(BadRange);

            var top = orders
                .Where(o => o.Status == OrderStatus.Completed)
                .SelectMany(o => o.Items)
                .GroupBy(i => i.MenuItemId)
                .Select(g => new
                {
                    MenuItemId = g.Key,
                    QuantitySold = g.Sum(i => i.Quantity),
                    Revenue = g.Sum(i => i.UnitPrice * i.Quantity)
                })
                .OrderByDescending(x => x.QuantitySold)
                .ThenByDescending(x => x.Revenue)
                .ThenBy(x => x.MenuItemId)
                .Take(5)
                .ToList();

            var ids = top.Select(t => t.MenuItemId).ToList();
            var names = _context.MenuItems.Where(m => ids.Contains(m.Id)).ToDictionary(m => m.Id, m => m.Name);

            return Ok(top.Select(t => new
            {
                t.MenuItemId,
                MenuItemName = names.GetValueOrDefault(t.MenuItemId),
                t.QuantitySold,
                t.Revenue
            }));
        }

        // ORDERS BY STATUS: every status, also those with 0 orders
        [HttpGet]
        public IActionResult OrdersByStatus([FromQuery(Name = "from")] DateOnly? fromDate, [FromQuery(Name = "to")] DateOnly? toDate)
        {
            var orders = OrdersInRange(fromDate, toDate);
            if (orders == null) return BadRequest(BadRange);

            var counts = orders
                .GroupBy(o => o.Status)
                .Select(g => new { Status = g.Key, Count = g.Count() })
                .ToList();

            return Ok(OrderStatus.All.Select(status => new
            {
                Status = status,
                Count = counts.FirstOrDefault(c => c.Status == status)?.Count ?? 0
            }));
        }
    }
}
