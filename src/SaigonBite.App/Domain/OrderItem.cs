namespace SaigonBite.Domain
{
    public class OrderItem
    {
        public string OrderId { get; set; } = string.Empty;
        public int LineNumber { get; set; }
        public string ItemName { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }

        public decimal GetSubtotal()
        {
            return Quantity * UnitPrice;
        }
    }
}
