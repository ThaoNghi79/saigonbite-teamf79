namespace SaigonBite.Common
{
    public static class AppSettings
    {
        public static string ConnectionString { get; set; } =
            "Server=(localdb)\\MSSQLLocalDB;Database=SaigonBiteDB;Trusted_Connection=True;TrustServerCertificate=True;";
    }
}
