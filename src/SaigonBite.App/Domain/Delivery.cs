namespace SaigonBite.Domain
{
    public class Delivery
    {
        public string OrderId { get; set; } = string.Empty;
        public DateTime PickedUpAt { get; set; }
        public DateTime? CompletedAt { get; set; }
        public DeliveryOutcome? Outcome { get; set; }
        public string? FailureReason { get; set; }
    }
}
