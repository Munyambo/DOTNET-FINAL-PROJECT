namespace RMSWebApi.Models
{
    // The only statuses an order can have. Used by OrderController and ReportsController.
    public static class OrderStatus
    {
        public const string Pending = "Pending";
        public const string Preparing = "Preparing";
        public const string Ready = "Ready";
        public const string Completed = "Completed";
        public const string Cancelled = "Cancelled";

        public static readonly string[] All = { Pending, Preparing, Ready, Completed, Cancelled };

        // an order in one of these statuses can no longer change
        public static readonly string[] Final = { Completed, Cancelled };
    }
}
