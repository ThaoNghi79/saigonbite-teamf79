using SaigonBite.Domain;

namespace SaigonBite.Services
{
    public class ReportCalculator
    {
        public List<ReportFigure> CalculateSales(List<Order> orders, List<Payment> payments)
        {
            Dictionary<string, Payment> paymentByOrder = payments.ToDictionary(p => p.OrderId);
            List<Order> delivered = orders.Where(o => o.Status == OrderStatus.Delivered).ToList();
            List<ReportFigure> figures = new List<ReportFigure>();

            decimal gross = delivered.Sum(o => o.Subtotal + o.DeliveryFee);
            decimal discounts = delivered.Sum(o => o.DiscountAmount);
            decimal salesRefunds = delivered.Sum(o => RefundOf(o, paymentByOrder));
            decimal otherRefunds = orders.Where(o => o.Status != OrderStatus.Delivered).Sum(o => RefundOf(o, paymentByOrder));

            figures.Add(ReportFigure.Of("gross", gross));
            figures.Add(ReportFigure.Of("discounts", discounts));
            figures.Add(ReportFigure.Of("salesRefunds", salesRefunds));
            figures.Add(ReportFigure.Of("net", gross - discounts - salesRefunds));
            figures.Add(ReportFigure.Of("otherRefunds", otherRefunds));
            figures.Add(ReportFigure.Of("deliveredOrders", delivered.Count));

            foreach (IGrouping<string, Order> hub in delivered.GroupBy(o => o.HubId).OrderBy(g => g.Key))
            {
                decimal hubGross = hub.Sum(o => o.Subtotal + o.DeliveryFee);
                decimal hubNet = hubGross - hub.Sum(o => o.DiscountAmount) - hub.Sum(o => RefundOf(o, paymentByOrder));
                figures.Add(ReportFigure.Of("gross", hubGross, hub.Key));
                figures.Add(ReportFigure.Of("net", hubNet, hub.Key));
            }

            return figures;
        }

        public List<ReportFigure> CalculateHubWorkload(List<Hub> hubs, List<Order> orders, Dictionary<string, int> activeCounts)
        {
            List<ReportFigure> figures = new List<ReportFigure>();

            foreach (Hub hub in hubs.OrderBy(h => h.HubId))
            {
                List<Order> hubOrders = orders.Where(o => o.HubId == hub.HubId).ToList();
                int active = activeCounts.TryGetValue(hub.HubId, out int count) ? count : 0;

                figures.Add(ReportFigure.Of("active", active, hub.HubId, hub.Name));
                figures.Add(ReportFigure.Of("capacity", hub.KitchenCapacity, hub.HubId, hub.Name));
                figures.Add(ReportFigure.Of("utilization", hub.KitchenCapacity > 0 ? Math.Round(active * 100m / hub.KitchenCapacity) : null, hub.HubId, hub.Name));
                figures.Add(ReportFigure.Of("delivered", hubOrders.Count(o => o.Status == OrderStatus.Delivered), hub.HubId, hub.Name));
                figures.Add(ReportFigure.Of("rejected", hubOrders.Count(o => o.Status == OrderStatus.Rejected), hub.HubId, hub.Name));
                figures.Add(ReportFigure.Of("cancelled", hubOrders.Count(o => o.Status == OrderStatus.Cancelled), hub.HubId, hub.Name));
                figures.Add(ReportFigure.Of("failed", hubOrders.Count(o => o.Status == OrderStatus.DeliveryFailed), hub.HubId, hub.Name));
                figures.Add(ReportFigure.Of("total", hubOrders.Count, hub.HubId, hub.Name));
            }

            return figures;
        }

        public List<ReportFigure> CalculateDelivery(List<Delivery> deliveries)
        {
            List<Delivery> delivered = deliveries.Where(d => d.Outcome == DeliveryOutcome.Delivered).ToList();
            int failed = deliveries.Count(d => d.Outcome == DeliveryOutcome.Failed);
            int attempts = delivered.Count + failed;

            List<double> minutes = delivered
                .Where(d => d.CompletedAt.HasValue && d.CompletedAt.Value >= d.PickedUpAt)
                .Select(d => (d.CompletedAt!.Value - d.PickedUpAt).TotalMinutes)
                .ToList();

            return new List<ReportFigure>
            {
                ReportFigure.Of("delivered", delivered.Count),
                ReportFigure.Of("failed", failed),
                ReportFigure.Of("rate", attempts == 0 ? null : Math.Round(delivered.Count * 100m / attempts, 1)),
                ReportFigure.Of("avgMinutes", minutes.Count == 0 ? null : Math.Round((decimal)minutes.Average(), 1)),
                ReportFigure.Of("validPairs", minutes.Count),
                ReportFigure.Of("excludedPairs", delivered.Count - minutes.Count)
            };
        }

        private static decimal RefundOf(Order order, Dictionary<string, Payment> paymentByOrder)
        {
            return paymentByOrder.TryGetValue(order.OrderId, out Payment? payment) && payment.RefundStatus == RefundStatus.Refunded
                ? payment.RefundedAmount ?? 0m
                : 0m;
        }
    }
}
