using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace RMSWebApi.Models
{
    // How many portions of one dish one branch can still sell.
    // No row for a dish at a branch = 0 portions (not available there).
    [Index(nameof(BranchId), nameof(MenuItemId), IsUnique = true)]
    public class BranchStock
    {
        public Guid Id { get; set; }

        public Guid BranchId { get; set; }
        public Branch? Branch { get; set; }

        public Guid MenuItemId { get; set; }
        public MenuItem? MenuItem { get; set; }

        public int Quantity { get; set; }

        // PostgreSQL's row version (xmin): if two orders change the same stock row
        // at the same time, the second one is refused instead of overselling
        [Timestamp]
        public uint Version { get; set; }
    }
}