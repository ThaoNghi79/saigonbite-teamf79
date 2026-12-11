using SaigonBite.Common;
using SaigonBite.DataAccess;
using SaigonBite.Domain;
using SaigonBite.Services;

namespace SaigonBite.Controllers
{
    public class ReportController
    {
        private readonly string managerId;
        private readonly OrderRepository orderRepository;
        private readonly PaymentRepository paymentRepository;
        private readonly DeliveryRepository deliveryRepository;
        private readonly HubRepository hubRepository;
        private readonly ReportCalculator reportCalculator;
        private readonly UserRepository userRepository;

        public ReportController(
            string managerId,
            OrderRepository orderRepository,
            PaymentRepository paymentRepository,
            DeliveryRepository deliveryRepository,
            HubRepository hubRepository,
            ReportCalculator reportCalculator,
            UserRepository userRepository)
        {
            this.managerId = managerId;
            this.orderRepository = orderRepository;
            this.paymentRepository = paymentRepository;
            this.deliveryRepository = deliveryRepository;
            this.hubRepository = hubRepository;
            this.reportCalculator = reportCalculator;
            this.userRepository = userRepository;
        }

        public string ManagerId => managerId;

        public List<string> OpenReports(string managerId)
        {
            CheckAccess(managerId);
            return ReportTypes.All();
        }

        public List<Hub> ListHubs(string managerId)
        {
            CheckAccess(managerId);
            return hubRepository.FindAll();
        }

        public Report GenerateReport(string managerId, ReportRequest request)
        {
            CheckAccess(managerId);
            List<string> errors = Validate(request);

            if (errors.Count > 0)
            {
                throw new InputValidationException(errors);
            }

            List<Hub> hubs;

            if (request.HasHubFilter())
            {
                Hub? hub = hubRepository.FindById(request.HubId!);

                if (hub == null)
                {
                    throw new InputValidationException(new List<string> { Lang.T("Không tìm thấy hub đã chọn.", "The selected hub was not found.") });
                }

                hubs = new List<Hub> { hub };
            }
            else
            {
                hubs = hubRepository.FindAll();
            }

            List<Order> orders = orderRepository.FindByScope(request.StartDate, request.EndDate, request.HasHubFilter() ? request.HubId : null);

            Report report = new Report
            {
                ReportType = request.ReportType,
                StartDate = request.StartDate,
                EndDate = request.EndDate,
                HubId = request.HasHubFilter() ? request.HubId : null,
                Scope = DescribeScope(request, hubs),
                IsEmpty = orders.Count == 0
            };

            switch (request.ReportType)
            {
                case ReportTypes.Sales:
                    report.Figures.AddRange(reportCalculator.CalculateSales(orders, paymentRepository.FindByOrders(orders)));
                    break;
                case ReportTypes.HubWorkload:
                    Dictionary<string, int> activeCounts = hubs.ToDictionary(h => h.HubId, h => orderRepository.CountActiveOrders(h.HubId));
                    report.Figures.AddRange(reportCalculator.CalculateHubWorkload(hubs, orders, activeCounts));
                    break;
                default:
                    report.Figures.AddRange(reportCalculator.CalculateDelivery(deliveryRepository.FindByOrders(orders)));
                    break;
            }

            return report;
        }

        private bool CheckAccess(string managerId)
        {
            AccessGuard.Require(userRepository, managerId, UserRole.Manager);
            return true;
        }

        private List<string> Validate(ReportRequest request)
        {
            List<string> errors = new List<string>();

            if (!ReportTypes.All().Contains(request.ReportType))
            {
                errors.Add(Lang.T("Vui lòng chọn loại báo cáo.", "Please select a report type."));
            }

            if (request.StartDate.HasValue != request.EndDate.HasValue)
            {
                errors.Add(Lang.T("Vui lòng nhập đủ ngày bắt đầu và ngày kết thúc, hoặc để trống cả hai.", "Enter both start and end dates, or leave both empty."));
            }
            else if (request.StartDate.HasValue && request.EndDate.HasValue)
            {
                if (request.EndDate.Value.Date < request.StartDate.Value.Date)
                {
                    errors.Add(Lang.T("Ngày kết thúc không được trước ngày bắt đầu.", "The end date cannot be before the start date."));
                }

                if (request.EndDate.Value.Date > DateTime.Today)
                {
                    errors.Add(Lang.T("Ngày kết thúc không được sau hôm nay.", "The end date cannot be after today."));
                }
            }

            return errors;
        }

        private static string DescribeScope(ReportRequest request, List<Hub> hubs)
        {
            string period = request.HasPeriod()
                ? request.StartDate!.Value.ToString("dd/MM/yyyy") + " – " + request.EndDate!.Value.ToString("dd/MM/yyyy")
                : Lang.T("Toàn bộ thời gian", "All time");
            string hub = request.HasHubFilter() && hubs.Count == 1
                ? hubs[0].HubId + " – " + hubs[0].Name
                : Lang.T("Tất cả hub", "All Hubs");
            return period + " | " + hub;
        }
    }
}
