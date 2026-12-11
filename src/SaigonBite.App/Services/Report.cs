namespace SaigonBite.Services
{
    public class Report
    {
        public string ReportType { get; set; } = string.Empty;
        public string Scope { get; set; } = string.Empty;
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public string? HubId { get; set; }
        public bool IsEmpty { get; set; }
        public List<ReportFigure> Figures { get; } = new List<ReportFigure>();

        public List<ReportFigure> GetFigures()
        {
            return Figures.ToList();
        }

        public ReportFigure? Find(string key, string? group = null)
        {
            return Figures.FirstOrDefault(f => f.Key == key && f.Group == group);
        }

        public decimal Number(string key, string? group = null)
        {
            return Find(key, group)?.Number ?? 0m;
        }

        public List<string> Groups()
        {
            return Figures.Where(f => f.Group != null).Select(f => f.Group!).Distinct().ToList();
        }
    }

    public class ReportFigure
    {
        public string Name { get; set; } = string.Empty;
        public string Key { get; set; } = string.Empty;
        public string? Group { get; set; }
        public decimal? Number { get; set; }
        public string? Value { get; set; }
        public bool Available { get; set; }

        public static ReportFigure Of(string key, decimal? number, string? group = null, string? name = null)
        {
            return new ReportFigure
            {
                Key = key,
                Name = name ?? key,
                Group = group,
                Number = number,
                Value = number?.ToString(System.Globalization.CultureInfo.InvariantCulture),
                Available = number.HasValue
            };
        }
    }
}
