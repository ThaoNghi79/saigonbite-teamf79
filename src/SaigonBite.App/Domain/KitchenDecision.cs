namespace SaigonBite.Domain
{
    public class KitchenDecision
    {
        public string OrderId { get; set; } = string.Empty;
        public string StaffId { get; set; } = string.Empty;
        public Decision Decision { get; set; }
        public DateTime DecidedAt { get; set; }
        public string? Reason { get; set; }

        public const int MaxReasonLength = 200;

        public static KitchenDecision Create(Decision decision, DateTime at, string? reason)
        {
            string? text = decision == Decision.Rejected && !string.IsNullOrWhiteSpace(reason) ? reason.Trim() : null;

            if (text != null && text.Length > MaxReasonLength)
            {
                text = text.Substring(0, MaxReasonLength).TrimEnd();
            }

            return new KitchenDecision
            {
                Decision = decision,
                DecidedAt = at,
                Reason = text
            };
        }
    }
}
