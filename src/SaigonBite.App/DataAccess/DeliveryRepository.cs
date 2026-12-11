using Microsoft.Data.SqlClient;
using SaigonBite.Domain;

namespace SaigonBite.DataAccess
{
    public class DeliveryRepository
    {
        public List<Delivery> FindByOrders(List<Order> orders)
        {
            if (orders.Count == 0)
            {
                return new List<Delivery>();
            }

            return Db.Run(connection =>
            {
                using SqlCommand command = new SqlCommand { Connection = connection };
                string list = Db.InList(command, orders.Select(o => o.OrderId), "o");
                command.CommandText = "SELECT OrderId, PickedUpAt, CompletedAt, Outcome, FailureReason FROM Deliveries WHERE OrderId IN (" + list + ")";
                using SqlDataReader reader = command.ExecuteReader();
                List<Delivery> deliveries = new List<Delivery>();

                while (reader.Read())
                {
                    string? outcome = Db.NStr(reader, "Outcome");
                    deliveries.Add(new Delivery
                    {
                        OrderId = Db.Str(reader, "OrderId"),
                        PickedUpAt = Db.Date(reader, "PickedUpAt"),
                        CompletedAt = Db.NDate(reader, "CompletedAt"),
                        Outcome = outcome == null ? null : Enum.Parse<DeliveryOutcome>(outcome),
                        FailureReason = Db.NStr(reader, "FailureReason")
                    });
                }

                return deliveries;
            });
        }
    }
}
