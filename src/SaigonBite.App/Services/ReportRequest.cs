namespace SaigonBite.Services
{
    public class ReportRequest
    {
        public string ReportType { get; set; } = string.Empty;
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public string? HubId { get; set; }

        public bool HasPeriod()
        {
            return StartDate.HasValue || EndDate.HasValue;
        }

        public bool HasHubFilter()
        {
            return !string.IsNullOrWhiteSpace(HubId);
        }
    }
}
