using Microsoft.Data.SqlClient;
using SaigonBite.Domain;

namespace SaigonBite.DataAccess
{
    public class PaymentRepository
    {
        public List<Payment> FindByOrders(List<Order> orders)
        {
            if (orders.Count == 0)
            {
                return new List<Payment>();
            }

            return Db.Run(connection =>
            {
                using SqlCommand command = new SqlCommand { Connection = connection };
                string list = Db.InList(command, orders.Select(o => o.OrderId), "o");
                command.CommandText = "SELECT OrderId, Method, PaymentStatus, RefundStatus, Amount, RefundedAmount, RefundedAt FROM Payments WHERE OrderId IN (" + list + ")";
                using SqlDataReader reader = command.ExecuteReader();
                List<Payment> payments = new List<Payment>();

                while (reader.Read())
                {
                    payments.Add(Map(reader));
                }

                return payments;
            });
        }

        internal static Payment Map(SqlDataReader reader)
        {
            return new Payment
            {
                OrderId = Db.Str(reader, "OrderId"),
                Method = Db.Enum<PaymentMethod>(reader, "Method"),
                PaymentStatus = Db.Enum<PaymentStatus>(reader, "PaymentStatus"),
                RefundStatus = Db.Enum<RefundStatus>(reader, "RefundStatus"),
                Amount = Db.Dec(reader, "Amount"),
                RefundedAmount = Db.NDec(reader, "RefundedAmount"),
                RefundedAt = Db.NDate(reader, "RefundedAt")
            };
        }
    }
}
