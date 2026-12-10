using Microsoft.Data.SqlClient;
using SaigonBite.Common;

namespace SaigonBite.DataAccess
{
    public static class DbConnectionFactory
    {
        public static SqlConnection Create()
        {
            return new SqlConnection(AppSettings.ConnectionString);
        }
    }
}
