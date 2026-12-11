namespace SaigonBite.Domain
{
    public class OrderStatusChange
    {
        public string OrderId { get; set; } = string.Empty;
        public OrderStatus Status { get; set; }
        public DateTime ChangedAt { get; set; }

        public static OrderStatusChange Create(OrderStatus status, DateTime at)
        {
            return new OrderStatusChange
            {
                Status = status,
                ChangedAt = at
            };
        }
    }
}
