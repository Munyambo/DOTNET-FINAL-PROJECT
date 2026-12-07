using Npgsql;

namespace RMSWebApi.Data
{
    // Hosting platforms give the database as a URL (postgresql://user:password@host:port/name),
    // but Npgsql needs "Host=...;Username=..." form. This converts one into the other.
    public static class DatabaseUrl
    {
        public static string ToConnectionString(string url)
        {
            var uri = new Uri(url);
            var userInfo = uri.UserInfo.Split(':', 2);

            return new NpgsqlConnectionStringBuilder
            {
                Host = uri.Host,
                Port = uri.Port > 0 ? uri.Port : 5432,
                Database = uri.AbsolutePath.TrimStart('/'),
                Username = Uri.UnescapeDataString(userInfo[0]),
                Password = userInfo.Length > 1 ? Uri.UnescapeDataString(userInfo[1]) : ""
            }.ConnectionString;
        }
    }
}
