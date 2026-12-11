namespace SaigonBite.Domain
{
    public abstract class User
    {
        public string UserId { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string PasswordHash { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public abstract UserRole Role { get; }
    }

    public class Customer : User
    {
        public string? Phone { get; set; }
        public string PreferredLanguage { get; set; } = "vi";
        public override UserRole Role => UserRole.Customer;
    }

    public class KitchenStaff : User
    {
        public string HubId { get; set; } = string.Empty;
        public string HubName { get; set; } = string.Empty;
        public override UserRole Role => UserRole.KitchenStaff;

        public string GetHubId()
        {
            return HubId;
        }
    }

    public class Admin : User
    {
        public override UserRole Role => UserRole.Admin;
    }

    public class Manager : User
    {
        public override UserRole Role => UserRole.Manager;
    }
}
