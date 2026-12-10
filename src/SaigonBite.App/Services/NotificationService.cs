using SaigonBite.Common;
using SaigonBite.DataAccess;
using SaigonBite.Domain;

namespace SaigonBite.Services
{
    public class NotificationService
    {
        private readonly NotificationLogRepository logRepository;
        private readonly CustomerNotificationRepository noticeRepository;
        private readonly UserRepository userRepository;

        public NotificationService(NotificationLogRepository logRepository, CustomerNotificationRepository noticeRepository, UserRepository userRepository)
        {
            this.logRepository = logRepository;
            this.noticeRepository = noticeRepository;
            this.userRepository = userRepository;
        }

        public bool SendRejectionNotice(string customerId, string orderId, string? reason)
        {
            try
            {
                User? customer = userRepository.FindById(customerId);

                if (customer == null || !customer.IsActive)
                {
                    return false;
                }

                noticeRepository.Insert(customerId, orderId, reason, DateTime.Now);
                return true;
            }
            catch (DataAccessException)
            {
                return false;
            }
        }

        public bool LogFailure(string orderId, string? reason)
        {
            try
            {
                logRepository.Insert(orderId, DateTime.Now, reason);
                return true;
            }
            catch (DataAccessException)
            {
                return false;
            }
        }
    }
}
