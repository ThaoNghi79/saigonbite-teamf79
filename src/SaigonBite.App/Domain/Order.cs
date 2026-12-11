namespace SaigonBite.Domain
{
    public class Order
    {
        public string OrderId { get; set; } = string.Empty;
        public string CustomerId { get; set; } = string.Empty;
        public string HubId { get; set; } = string.Empty;
        public DateTime PlacedAt { get; set; }
        public OrderStatus Status { get; set; }
        public string DeliveryAddress { get; set; } = string.Empty;
        public string? Note { get; set; }
        public decimal Subtotal { get; set; }
        public decimal DeliveryFee { get; set; }
        public decimal DiscountAmount { get; set; }
        public decimal TotalAmount { get; set; }
        public Hub? Hub { get; set; }
        public KitchenDecision? Decision { get; set; }
        public Payment? Payment { get; set; }
        public List<OrderItem> Items { get; } = new List<OrderItem>();
        public List<OrderStatusChange> StatusHistory { get; } = new List<OrderStatusChange>();

        public OrderStatus CurrentStatus()
        {
            return Status;
        }

        public bool IsPending()
        {
            return Status == OrderStatus.Pending;
        }

        public bool IsFinal()
        {
            return Status == OrderStatus.Delivered
                || Status == OrderStatus.DeliveryFailed
                || Status == OrderStatus.Rejected
                || Status == OrderStatus.Cancelled;
        }

        public List<OrderItem> GetItems()
        {
            return Items.ToList();
        }

        public List<OrderStatusChange> GetStatusHistory()
        {
            return StatusHistory.OrderBy(change => change.ChangedAt).ToList();
        }

        public string? GetRejectionReason()
        {
            return Status == OrderStatus.Rejected ? Decision?.Reason : null;
        }

        public string GetHubName()
        {
            return Hub?.Name ?? string.Empty;
        }

        public OrderStatusChange ChangeStatus(OrderStatus newStatus, DateTime at)
        {
            OrderStatusChange change = OrderStatusChange.Create(newStatus, at);
            change.OrderId = OrderId;
            Status = newStatus;
            StatusHistory.Add(change);
            return change;
        }
    }
}
