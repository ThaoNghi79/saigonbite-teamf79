namespace SaigonBite.Domain
{
    public record HubData(
        string Name,
        string Address,
        int KitchenCapacity,
        string? HubId = null,
        string? Phone = null,
        string? Email = null,
        string? Description = null,
        string? ImagePath = null);
}
