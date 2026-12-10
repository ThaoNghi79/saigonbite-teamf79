using Microsoft.Data.SqlClient;
using SaigonBite.Common;

namespace SaigonBite.DataAccess
{
    internal static class Db
    {
        public static T Run<T>(Func<SqlConnection, T> work)
        {
            try
            {
                using SqlConnection connection = DbConnectionFactory.Create();
                connection.Open();
                return work(connection);
            }
            catch (SqlException ex)
            {
                throw new DataAccessException("Database error.", ex);
            }
        }

        public static void Run(Action<SqlConnection> work)
        {
            Run(connection =>
            {
                work(connection);
                return true;
            });
        }

        public static SqlCommand Command(SqlConnection connection, string sql, params (string Name, object? Value)[] parameters)
        {
            SqlCommand command = new SqlCommand(sql, connection);

            foreach ((string name, object? value) in parameters)
            {
                command.Parameters.AddWithValue(name, value ?? DBNull.Value);
            }

            return command;
        }

        public static string InList(SqlCommand command, IEnumerable<string> values, string prefix)
        {
            List<string> names = new List<string>();
            int index = 0;

            foreach (string value in values.Distinct())
            {
                string name = "@" + prefix + index;
                command.Parameters.AddWithValue(name, value);
                names.Add(name);
                index++;
            }

            return names.Count == 0 ? "NULL" : string.Join(", ", names);
        }

        public static string Str(SqlDataReader reader, string column)
        {
            return reader.GetString(reader.GetOrdinal(column));
        }

        public static string? NStr(SqlDataReader reader, string column)
        {
            int ordinal = reader.GetOrdinal(column);
            return reader.IsDBNull(ordinal) ? null : reader.GetString(ordinal);
        }

        public static decimal Dec(SqlDataReader reader, string column)
        {
            return reader.GetDecimal(reader.GetOrdinal(column));
        }

        public static decimal? NDec(SqlDataReader reader, string column)
        {
            int ordinal = reader.GetOrdinal(column);
            return reader.IsDBNull(ordinal) ? null : reader.GetDecimal(ordinal);
        }

        public static int Int(SqlDataReader reader, string column)
        {
            return reader.GetInt32(reader.GetOrdinal(column));
        }

        public static DateTime Date(SqlDataReader reader, string column)
        {
            return reader.GetDateTime(reader.GetOrdinal(column));
        }

        public static DateTime? NDate(SqlDataReader reader, string column)
        {
            int ordinal = reader.GetOrdinal(column);
            return reader.IsDBNull(ordinal) ? null : reader.GetDateTime(ordinal);
        }

        public static bool Bool(SqlDataReader reader, string column)
        {
            return reader.GetBoolean(reader.GetOrdinal(column));
        }

        public static TEnum Enum<TEnum>(SqlDataReader reader, string column) where TEnum : struct
        {
            return System.Enum.Parse<TEnum>(Str(reader, column));
        }
    }
}
