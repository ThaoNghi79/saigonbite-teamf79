using SaigonBite.Common;
using SaigonBite.DataAccess;
using SaigonBite.Domain;
using SaigonBite.Services;

namespace SaigonBite.Controllers
{
    public class KitchenDecisionController
    {
        private readonly string staffId;
        private readonly KitchenStaffRepository kitchenStaffRepository;
        private readonly OrderRepository orderRepository;
        private readonly NotificationService notificationService;
        private readonly UserRepository userRepository;

        public KitchenDecisionController(
            string staffId,
            KitchenStaffRepository kitchenStaffRepository,
            OrderRepository orderRepository,
            NotificationService notificationService,
            UserRepository userRepository)
        {
            this.staffId = staffId;
            this.kitchenStaffRepository = kitchenStaffRepository;
            this.orderRepository = orderRepository;
            this.notificationService = notificationService;
            this.userRepository = userRepository;
        }

        public string StaffId => staffId;

        public KitchenStaff GetStaff(string staffId)
        {
            return CheckAccess(staffId);
        }

        public List<Order> GetPendingOrders(string staffId)
        {
            KitchenStaff staff = CheckAccess(staffId);
            return orderRepository.FindPendingByHub(staff.GetHubId());
        }

        public List<Order> GetOrdersByStatus(string staffId, OrderStatus status)
        {
            KitchenStaff staff = CheckAccess(staffId);
            return status == OrderStatus.Pending
                ? orderRepository.FindPendingByHub(staff.GetHubId())
                : orderRepository.FindByHubAndStatus(staff.GetHubId(), status);
        }

        public KitchenCounts GetCounts(string staffId)
        {
            KitchenStaff staff = CheckAccess(staffId);
            return new KitchenCounts(
                orderRepository.CountByStatus(staff.GetHubId(), OrderStatus.Pending),
                orderRepository.CountByStatus(staff.GetHubId(), OrderStatus.Preparing),
                orderRepository.CountByStatus(staff.GetHubId(), OrderStatus.Ready));
        }

        public List<Order> GetHistory(string staffId)
        {
            KitchenStaff staff = CheckAccess(staffId);
            return orderRepository.FindDecidedByHub(staff.GetHubId());
        }

        public OrderDetails? GetOrderDetails(string staffId, string orderId)
        {
            KitchenStaff staff = CheckAccess(staffId);
            Order? order = orderRepository.FindById(orderId);

            if (order == null || order.HubId != staff.GetHubId() || !order.IsPending())
            {
                return null;
            }

            return new OrderDetails(order, order.GetItems());
        }

        public DecisionResult Decide(string staffId, string orderId, Decision decision, string? reason)
        {
            KitchenStaff staff = CheckAccess(staffId);
            Order? order = orderRepository.FindById(orderId);

            if (order == null || order.HubId != staff.GetHubId() || !order.IsPending())
            {
                return new DecisionResult(SaveOutcome.AlreadyDecided, null, null,
                    Lang.T("Đơn hàng không còn ở trạng thái chờ xác nhận. Quyết định không được lưu.", "The order is no longer pending. The decision was not saved."));
            }

            DateTime now = DateTime.Now;
            KitchenDecision kitchenDecision = KitchenDecision.Create(decision, now, reason);
            kitchenDecision.OrderId = order.OrderId;
            kitchenDecision.StaffId = staff.UserId;
            OrderStatus newStatus = decision == Decision.Accepted ? OrderStatus.Accepted : OrderStatus.Rejected;
            OrderStatusChange change = order.ChangeStatus(newStatus, now);

            SaveOutcome outcome = orderRepository.SaveDecision(order, kitchenDecision, change);

            if (outcome == SaveOutcome.AlreadyDecided)
            {
                return new DecisionResult(outcome, null, null,
                    Lang.T("Đơn hàng vừa được xử lý bởi người khác. Quyết định không được lưu.", "The order was just decided by someone else. The decision was not saved."));
            }

            if (outcome == SaveOutcome.Failed)
            {
                return new DecisionResult(outcome, null, null,
                    Lang.T("Không lưu được quyết định. Vui lòng thử lại.", "Decision not saved. Please try again."));
            }

            if (newStatus == OrderStatus.Accepted)
            {
                return new DecisionResult(outcome, newStatus, null,
                    Lang.T("Đã chấp nhận đơn " + order.OrderId + ".", "Order " + order.OrderId + " has been accepted."));
            }

            bool sent = notificationService.SendRejectionNotice(order.CustomerId, order.OrderId, kitchenDecision.Reason);

            if (!sent)
            {
                bool logged = notificationService.LogFailure(order.OrderId, "Rejection notice could not be delivered to customer " + order.CustomerId + ".");

                if (!logged)
                {
                    return new DecisionResult(outcome, newStatus, false,
                        Lang.T("Đã từ chối đơn " + order.OrderId + ". Không gửi được thông báo cho khách và cũng không ghi được lỗi. Vui lòng báo Office Staff liên hệ khách.",
                            "Order " + order.OrderId + " has been rejected. The notice was not sent and the failure could not be logged. Please tell Office Staff to contact the customer."));
                }

                return new DecisionResult(outcome, newStatus, false,
                    Lang.T("Đã từ chối đơn " + order.OrderId + ". Không gửi được thông báo cho khách, lỗi đã được ghi nhận để Office Staff xử lý.",
                        "Order " + order.OrderId + " has been rejected. Notice not sent; the failure has been logged for Office Staff follow-up."));
            }

            return new DecisionResult(outcome, newStatus, true,
                Lang.T("Đã từ chối đơn " + order.OrderId + " và gửi thông báo cho khách.", "Order " + order.OrderId + " has been rejected and the customer has been notified."));
        }

        private KitchenStaff CheckAccess(string staffId)
        {
            AccessGuard.Require(userRepository, staffId, UserRole.KitchenStaff);
            KitchenStaff? staff = kitchenStaffRepository.FindById(staffId);

            if (!CheckAccess(staff))
            {
                throw new AccessDeniedException(Lang.T("Bạn không có quyền truy cập chức năng này.", "You are not allowed to access this function."));
            }

            return staff!;
        }

        private bool CheckAccess(KitchenStaff? staff)
        {
            return staff != null && staff.IsActive && !string.IsNullOrEmpty(staff.GetHubId());
        }
    }
}
