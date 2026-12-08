namespace RMSWebApi.Data
{
    // The names of what we keep in the memory cache, in one place
    public static class CacheKeys
    {
        public const string Menu = "menu:available";
        public const string Categories = "categories";
        public const string Branches = "branches";

        // how long a cached answer is kept, at most
        public static readonly TimeSpan Duration = TimeSpan.FromSeconds(60);
    }
}