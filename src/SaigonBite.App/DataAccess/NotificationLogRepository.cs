using Microsoft.Data.SqlClient;

namespace SaigonBite.DataAccess
{
    public class NotificationLogRepository
    {
        public void Insert(string orderId, DateTime failedAt, string? reason)
        {
            Db.Run(connection =>
            {
                using SqlCommand command = Db.Command(connection,
                    "INSERT INTO NotificationFailures (OrderId, FailedAt, Reason) VALUES (@id, @at, @reason)",
                    ("@id", orderId), ("@at", failedAt), ("@reason", reason));
                command.ExecuteNonQuery();
            });
        }
    }
}
