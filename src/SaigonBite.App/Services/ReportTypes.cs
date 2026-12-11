namespace SaigonBite.Services
{
    public static class ReportTypes
    {
        public const string Sales = "Sales";
        public const string HubWorkload = "Hub workload";
        public const string DeliveryPerformance = "Delivery performance";

        public static List<string> All()
        {
            return new List<string> { Sales, HubWorkload, DeliveryPerformance };
        }
    }
}
