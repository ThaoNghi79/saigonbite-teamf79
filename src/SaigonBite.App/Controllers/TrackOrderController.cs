using SaigonBite.DataAccess;
using SaigonBite.Domain;

namespace SaigonBite.Controllers
{
    public class TrackOrderController
    {
        private readonly string customerId;
        private readonly OrderRepository orderRepository;
        private readonly UserRepository userRepository;
        private readonly CustomerNotificationRepository noticeRepository;

        public TrackOrderController(string customerId, OrderRepository orderRepository, UserRepository userRepository, CustomerNotificationRepository noticeRepository)
        {
            this.customerId = customerId;
            this.orderRepository = orderRepository;
            this.userRepository = userRepository;
            this.noticeRepository = noticeRepository;
        }

        public string CustomerId => customerId;

        public List<Order> ListOrders(string customerId)
        {
            CheckSession(customerId);
            return orderRepository.FindByCustomer(customerId);
        }

        public Order? GetOrderDetails(string customerId, string orderId)
        {
            CheckSession(customerId);

            if (string.IsNullOrWhiteSpace(orderId))
            {
                return null;
            }

            return orderRepository.FindOwnedById(orderId.Trim().ToUpperInvariant(), customerId);
        }

        public Customer GetProfile(string customerId)
        {
            CheckSession(customerId);
            return (Customer)userRepository.FindById(customerId)!;
        }

        public CustomerNotifications GetNotifications(string customerId)
        {
            CheckSession(customerId);
            return new CustomerNotifications(
                noticeRepository.FindRecentByCustomer(customerId, 5),
                orderRepository.FindRecentChangesByCustomer(customerId, 6));
        }

        private bool CheckSession(string customerId)
        {
            AccessGuard.Require(userRepository, customerId, UserRole.Customer);
            return true;
        }
    }
}
