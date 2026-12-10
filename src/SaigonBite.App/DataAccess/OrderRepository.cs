using System.Data;
using Microsoft.Data.SqlClient;
using SaigonBite.Common;
using SaigonBite.Domain;

namespace SaigonBite.DataAccess
{
    public class OrderRepository
    {
        private static readonly string ActiveList = "'Pending', 'Accepted', 'Preparing'";
        private static readonly string UnfinishedList = "'Pending', 'Accepted', 'Preparing', 'Ready', 'PickedUp'";

        private const string Select =
            "SELECT o.OrderId, o.CustomerId, o.HubId, o.PlacedAt, o.Status, o.DeliveryAddress, o.Note, o.Subtotal, o.DeliveryFee, " +
            "o.DiscountAmount, o.TotalAmount, h.Name AS HubName, h.Address AS HubAddress, h.Status AS HubStatus, h.KitchenCapacity " +
            "FROM Orders o JOIN Hubs h ON h.HubId = o.HubId ";

        public List<Order> FindByCustomer(string customerId)
        {
            return Query(Select + "WHERE o.CustomerId = @p ORDER BY o.PlacedAt DESC", ("@p", customerId));
        }

        public Order? FindOwnedById(string orderId, string customerId)
        {
            return Query(Select + "WHERE o.OrderId = @id AND o.CustomerId = @c", ("@id", orderId), ("@c", customerId)).FirstOrDefault();
        }

        public List<Order> FindPendingByHub(string hubId)
        {
            return Query(Select + "WHERE o.HubId = @p AND o.Status = 'Pending' ORDER BY o.PlacedAt", ("@p", hubId));
        }

        public List<Order> FindByHubAndStatus(string hubId, OrderStatus status)
        {
            return Query(Select + "WHERE o.HubId = @p AND o.Status = @s ORDER BY o.PlacedAt", ("@p", hubId), ("@s", status.ToString()));
        }

        public Order? FindById(string orderId)
        {
            return Query(Select + "WHERE o.OrderId = @p", ("@p", orderId)).FirstOrDefault();
        }

        public List<Order> FindByHub(string hubId)
        {
            return Query(Select + "WHERE o.HubId = @p ORDER BY o.PlacedAt DESC", ("@p", hubId));
        }

        public List<Order> FindDecidedByHub(string hubId)
        {
            return Query(Select + "JOIN KitchenDecisions d ON d.OrderId = o.OrderId WHERE o.HubId = @p ORDER BY d.DecidedAt DESC", ("@p", hubId));
        }

        public List<Order> FindByScope(DateTime? start, DateTime? end, string? hubId)
        {
            return Query(Select +
                "WHERE (@start IS NULL OR o.PlacedAt >= @start) AND (@end IS NULL OR o.PlacedAt < @end) AND (@hub IS NULL OR o.HubId = @hub) " +
                "ORDER BY o.PlacedAt",
                ("@start", start?.Date),
                ("@end", end?.Date.AddDays(1)),
                ("@hub", string.IsNullOrWhiteSpace(hubId) ? null : hubId));
        }

        public List<OrderStatusChange> FindRecentChangesByCustomer(string customerId, int top)
        {
            return Db.Run(connection =>
            {
                using SqlCommand command = Db.Command(connection,
                    "SELECT TOP (@top) c.OrderId, c.Status, c.ChangedAt FROM OrderStatusChanges c JOIN Orders o ON o.OrderId = c.OrderId " +
                    "WHERE o.CustomerId = @c ORDER BY c.ChangedAt DESC, c.StatusChangeId DESC",
                    ("@top", top), ("@c", customerId));
                using SqlDataReader reader = command.ExecuteReader();
                List<OrderStatusChange> changes = new List<OrderStatusChange>();

                while (reader.Read())
                {
                    changes.Add(new OrderStatusChange
                    {
                        OrderId = Db.Str(reader, "OrderId"),
                        Status = Db.Enum<OrderStatus>(reader, "Status"),
                        ChangedAt = Db.Date(reader, "ChangedAt")
                    });
                }

                return changes;
            });
        }

        public SaveOutcome SaveDecision(Order order, KitchenDecision decision, OrderStatusChange change)
        {
            try
            {
                using SqlConnection connection = DbConnectionFactory.Create();
                connection.Open();
                using SqlTransaction transaction = connection.BeginTransaction(IsolationLevel.Serializable);

                try
                {
                    using SqlCommand update = Db.Command(connection,
                        "UPDATE Orders SET Status = @status WHERE OrderId = @id AND Status = 'Pending'",
                        ("@status", order.Status.ToString()), ("@id", order.OrderId));
                    update.Transaction = transaction;

                    if (update.ExecuteNonQuery() == 0)
                    {
                        transaction.Rollback();
                        return SaveOutcome.AlreadyDecided;
                    }

                    using SqlCommand insertDecision = Db.Command(connection,
                        "INSERT INTO KitchenDecisions (OrderId, StaffId, Decision, DecidedAt, Reason) VALUES (@id, @staff, @decision, @at, @reason)",
                        ("@id", order.OrderId), ("@staff", decision.StaffId), ("@decision", decision.Decision.ToString()),
                        ("@at", decision.DecidedAt), ("@reason", decision.Reason));
                    insertDecision.Transaction = transaction;
                    insertDecision.ExecuteNonQuery();

                    using SqlCommand insertChange = Db.Command(connection,
                        "INSERT INTO OrderStatusChanges (OrderId, Status, ChangedAt) VALUES (@id, @status, @at)",
                        ("@id", order.OrderId), ("@status", change.Status.ToString()), ("@at", change.ChangedAt));
                    insertChange.Transaction = transaction;
                    insertChange.ExecuteNonQuery();

                    transaction.Commit();
                    return SaveOutcome.Saved;
                }
                catch (SqlException ex) when (ex.Number == 2627 || ex.Number == 2601)
                {
                    Rollback(transaction);
                    return SaveOutcome.AlreadyDecided;
                }
                catch (SqlException)
                {
                    Rollback(transaction);
                    return SaveOutcome.Failed;
                }
            }
            catch (SqlException)
            {
                return SaveOutcome.Failed;
            }
        }

        private static void Rollback(SqlTransaction transaction)
        {
            try
            {
                transaction.Rollback();
            }
            catch (InvalidOperationException)
            {
            }
            catch (SqlException)
            {
            }
        }

        public bool HasOrderHistory(string hubId)
        {
            return Scalar("SELECT COUNT(*) FROM Orders WHERE HubId = @hub", hubId) > 0;
        }

        public int CountActiveOrders(string hubId)
        {
            return Scalar("SELECT COUNT(*) FROM Orders WHERE HubId = @hub AND Status IN (" + ActiveList + ")", hubId);
        }

        public int CountUnfinishedOrders(string hubId)
        {
            return Scalar("SELECT COUNT(*) FROM Orders WHERE HubId = @hub AND Status IN (" + UnfinishedList + ")", hubId);
        }

        public int CountByStatus(string hubId, OrderStatus status)
        {
            return Db.Run(connection =>
            {
                using SqlCommand command = Db.Command(connection,
                    "SELECT COUNT(*) FROM Orders WHERE HubId = @hub AND Status = @status",
                    ("@hub", hubId), ("@status", status.ToString()));
                return (int)command.ExecuteScalar();
            });
        }

        private static int Scalar(string sql, string hubId)
        {
            return Db.Run(connection =>
            {
                using SqlCommand command = Db.Command(connection, sql, ("@hub", hubId));
                return (int)command.ExecuteScalar();
            });
        }

        private static List<Order> Query(string sql, params (string, object?)[] parameters)
        {
            return Db.Run(connection =>
            {
                List<Order> orders = new List<Order>();

                using (SqlCommand command = Db.Command(connection, sql, parameters))
                using (SqlDataReader reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        orders.Add(Map(reader));
                    }
                }

                LoadChildren(connection, orders);
                return orders;
            });
        }

        private static Order Map(SqlDataReader reader)
        {
            Order order = new Order
            {
                OrderId = Db.Str(reader, "OrderId"),
                CustomerId = Db.Str(reader, "CustomerId"),
                HubId = Db.Str(reader, "HubId"),
                PlacedAt = Db.Date(reader, "PlacedAt"),
                Status = Db.Enum<OrderStatus>(reader, "Status"),
                DeliveryAddress = Db.Str(reader, "DeliveryAddress"),
                Note = Db.NStr(reader, "Note"),
                Subtotal = Db.Dec(reader, "Subtotal"),
                DeliveryFee = Db.Dec(reader, "DeliveryFee"),
                DiscountAmount = Db.Dec(reader, "DiscountAmount"),
                TotalAmount = Db.Dec(reader, "TotalAmount")
            };

            order.Hub = new Hub
            {
                HubId = order.HubId,
                Name = Db.Str(reader, "HubName"),
                Address = Db.Str(reader, "HubAddress"),
                Status = Db.Enum<HubStatus>(reader, "HubStatus"),
                KitchenCapacity = Db.Int(reader, "KitchenCapacity")
            };

            return order;
        }

        private static void LoadChildren(SqlConnection connection, List<Order> orders)
        {
            if (orders.Count == 0)
            {
                return;
            }

            Dictionary<string, Order> byId = orders.ToDictionary(o => o.OrderId);

            using (SqlCommand command = new SqlCommand { Connection = connection })
            {
                string list = Db.InList(command, byId.Keys, "o");
                command.CommandText = "SELECT OrderId, LineNumber, ItemName, Quantity, UnitPrice FROM OrderItems WHERE OrderId IN (" + list + ") ORDER BY OrderId, LineNumber";
                using SqlDataReader reader = command.ExecuteReader();

                while (reader.Read())
                {
                    byId[Db.Str(reader, "OrderId")].Items.Add(new OrderItem
                    {
                        OrderId = Db.Str(reader, "OrderId"),
                        LineNumber = Db.Int(reader, "LineNumber"),
                        ItemName = Db.Str(reader, "ItemName"),
                        Quantity = Db.Int(reader, "Quantity"),
                        UnitPrice = Db.Dec(reader, "UnitPrice")
                    });
                }
            }

            using (SqlCommand command = new SqlCommand { Connection = connection })
            {
                string list = Db.InList(command, byId.Keys, "o");
                command.CommandText = "SELECT OrderId, Status, ChangedAt FROM OrderStatusChanges WHERE OrderId IN (" + list + ") ORDER BY ChangedAt, StatusChangeId";
                using SqlDataReader reader = command.ExecuteReader();

                while (reader.Read())
                {
                    byId[Db.Str(reader, "OrderId")].StatusHistory.Add(new OrderStatusChange
                    {
                        OrderId = Db.Str(reader, "OrderId"),
                        Status = Db.Enum<OrderStatus>(reader, "Status"),
                        ChangedAt = Db.Date(reader, "ChangedAt")
                    });
                }
            }

            using (SqlCommand command = new SqlCommand { Connection = connection })
            {
                string list = Db.InList(command, byId.Keys, "o");
                command.CommandText = "SELECT OrderId, StaffId, Decision, DecidedAt, Reason FROM KitchenDecisions WHERE OrderId IN (" + list + ")";
                using SqlDataReader reader = command.ExecuteReader();

                while (reader.Read())
                {
                    byId[Db.Str(reader, "OrderId")].Decision = new KitchenDecision
                    {
                        OrderId = Db.Str(reader, "OrderId"),
                        StaffId = Db.Str(reader, "StaffId"),
                        Decision = Db.Enum<Decision>(reader, "Decision"),
                        DecidedAt = Db.Date(reader, "DecidedAt"),
                        Reason = Db.NStr(reader, "Reason")
                    };
                }
            }

            using (SqlCommand command = new SqlCommand { Connection = connection })
            {
                string list = Db.InList(command, byId.Keys, "o");
                command.CommandText = "SELECT OrderId, Method, PaymentStatus, RefundStatus, Amount, RefundedAmount, RefundedAt FROM Payments WHERE OrderId IN (" + list + ")";
                using SqlDataReader reader = command.ExecuteReader();

                while (reader.Read())
                {
                    byId[Db.Str(reader, "OrderId")].Payment = PaymentRepository.Map(reader);
                }
            }
        }
    }
}
