namespace SaigonBite.Domain
{
    public class Hub
    {
        public string HubId { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
        public HubStatus Status { get; set; }
        public int KitchenCapacity { get; set; }
        public string? Phone { get; set; }
        public string? Email { get; set; }
        public string? Description { get; set; }
        public string? ImagePath { get; set; }
        public int ActiveOrderCount { get; set; }
        public int UnfinishedOrderCount { get; set; }

        public static Hub Create(HubData data)
        {
            return new Hub
            {
                HubId = data.HubId?.Trim().ToUpperInvariant() ?? string.Empty,
                Name = data.Name.Trim(),
                Address = data.Address.Trim(),
                KitchenCapacity = data.KitchenCapacity,
                Phone = string.IsNullOrWhiteSpace(data.Phone) ? null : data.Phone.Trim(),
                Email = string.IsNullOrWhiteSpace(data.Email) ? null : data.Email.Trim(),
                Description = string.IsNullOrWhiteSpace(data.Description) ? null : data.Description.Trim(),
                ImagePath = string.IsNullOrWhiteSpace(data.ImagePath) ? null : data.ImagePath,
                Status = HubStatus.Active
            };
        }

        public bool AllowsUpdate(HubData data)
        {
            return Status switch
            {
                HubStatus.Active => true,
                HubStatus.Closing => data.KitchenCapacity == KitchenCapacity,
                _ => false
            };
        }

        public void Update(HubData data)
        {
            if (!AllowsUpdate(data))
            {
                throw new InvalidOperationException("Update is not allowed for a hub with status " + Status + ".");
            }

            Name = data.Name.Trim();
            Address = data.Address.Trim();

            if (Status == HubStatus.Active)
            {
                KitchenCapacity = data.KitchenCapacity;
            }
        }

        public void StartClosing()
        {
            if (Status != HubStatus.Active)
            {
                throw new InvalidOperationException("Only an Active hub can start closing.");
            }

            Status = HubStatus.Closing;
        }

        public void Archive()
        {
            if (Status != HubStatus.Closing)
            {
                throw new InvalidOperationException("Only a Closing hub can be archived.");
            }

            Status = HubStatus.Archived;
        }
    }
}
