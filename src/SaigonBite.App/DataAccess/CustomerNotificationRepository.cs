using Microsoft.Data.SqlClient;

namespace SaigonBite.DataAccess
{
    public record CustomerNotice(string OrderId, string? Reason, DateTime CreatedAt);

    public class CustomerNotificationRepository
    {
        public void Insert(string customerId, string orderId, string? reason, DateTime createdAt)
        {
            Db.Run(connection =>
            {
                using SqlCommand command = Db.Command(connection,
                    "INSERT INTO CustomerNotifications (CustomerId, OrderId, Reason, CreatedAt) VALUES (@c, @id, @reason, @at)",
                    ("@c", customerId), ("@id", orderId), ("@reason", reason), ("@at", createdAt));
                command.ExecuteNonQuery();
            });
        }

        public List<CustomerNotice> FindRecentByCustomer(string customerId, int top)
        {
            return Db.Run(connection =>
            {
                using SqlCommand command = Db.Command(connection,
                    "SELECT TOP (@top) OrderId, Reason, CreatedAt FROM CustomerNotifications WHERE CustomerId = @c ORDER BY CreatedAt DESC, NotificationId DESC",
                    ("@top", top), ("@c", customerId));
                using SqlDataReader reader = command.ExecuteReader();
                List<CustomerNotice> notices = new List<CustomerNotice>();

                while (reader.Read())
                {
                    notices.Add(new CustomerNotice(Db.Str(reader, "OrderId"), Db.NStr(reader, "Reason"), Db.Date(reader, "CreatedAt")));
                }

                return notices;
            });
        }
    }
}
