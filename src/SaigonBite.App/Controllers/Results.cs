using SaigonBite.DataAccess;
using SaigonBite.Domain;

namespace SaigonBite.Controllers
{
    public record OrderDetails(Order Order, List<OrderItem> Items);

    public record DecisionResult(SaveOutcome Outcome, OrderStatus? NewStatus, bool? NoticeSent, string Message);

    public record HubDetails(Hub Hub, int ActiveOrderCount, int UnfinishedOrderCount);

    public record HubResult(bool Success, string Message, Hub? Hub, List<string> Errors);

    public record KitchenCounts(int Pending, int Preparing, int Ready);

    public record ProfileResult(bool Success, string Message, List<string> Errors);

    public record CustomerNotifications(List<CustomerNotice> Notices, List<OrderStatusChange> Changes);
}
