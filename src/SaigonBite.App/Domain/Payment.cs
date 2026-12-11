namespace SaigonBite.Domain
{
    public class Payment
    {
        public string OrderId { get; set; } = string.Empty;
        public PaymentMethod Method { get; set; }
        public PaymentStatus PaymentStatus { get; set; }
        public RefundStatus RefundStatus { get; set; }
        public decimal Amount { get; set; }
        public decimal? RefundedAmount { get; set; }
        public DateTime? RefundedAt { get; set; }
    }
}
