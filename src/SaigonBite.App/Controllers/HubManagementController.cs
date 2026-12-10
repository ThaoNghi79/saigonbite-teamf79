using System.Net.Mail;
using System.Text.RegularExpressions;
using SaigonBite.Common;
using SaigonBite.DataAccess;
using SaigonBite.Domain;

namespace SaigonBite.Controllers
{
    public class HubManagementController
    {
        private static readonly Regex HubIdPattern = new Regex("^H\\d{2,8}$");
        private static readonly Regex PhonePattern = new Regex("^[0-9+][0-9 .-]{7,18}$");

        private readonly string adminId;
        private readonly HubRepository hubRepository;
        private readonly OrderRepository orderRepository;
        private readonly KitchenStaffRepository kitchenStaffRepository;
        private readonly UserRepository userRepository;

        public HubManagementController(
            string adminId,
            HubRepository hubRepository,
            OrderRepository orderRepository,
            KitchenStaffRepository kitchenStaffRepository,
            UserRepository userRepository)
        {
            this.adminId = adminId;
            this.hubRepository = hubRepository;
            this.orderRepository = orderRepository;
            this.kitchenStaffRepository = kitchenStaffRepository;
            this.userRepository = userRepository;
        }

        public string AdminId => adminId;

        public List<Hub> ListHubs()
        {
            CheckAccess(adminId);
            List<Hub> hubs = hubRepository.FindAll();

            foreach (Hub hub in hubs)
            {
                hub.ActiveOrderCount = orderRepository.CountActiveOrders(hub.HubId);
                hub.UnfinishedOrderCount = orderRepository.CountUnfinishedOrders(hub.HubId);
            }

            return hubs;
        }

        public HubDetails? ViewHub(string hubId)
        {
            CheckAccess(adminId);
            Hub? hub = hubRepository.FindById(hubId);

            if (hub == null)
            {
                return null;
            }

            hub.ActiveOrderCount = orderRepository.CountActiveOrders(hubId);
            hub.UnfinishedOrderCount = orderRepository.CountUnfinishedOrders(hubId);
            return new HubDetails(hub, hub.ActiveOrderCount, hub.UnfinishedOrderCount);
        }

        public List<Order> GetHubOrders(string hubId)
        {
            CheckAccess(adminId);
            return orderRepository.FindByHub(hubId);
        }

        public string SuggestHubId()
        {
            CheckAccess(adminId);
            return hubRepository.NextHubId();
        }

        public List<User> ListUsers()
        {
            CheckAccess(adminId);
            return userRepository.FindAll();
        }

        public HubResult CreateHub(HubData data)
        {
            CheckAccess(adminId);
            List<string> errors = Validate(data);
            errors.AddRange(ValidateNewHub(data));

            if (errors.Count > 0)
            {
                return Refused(Lang.T("Dữ liệu không hợp lệ. Chưa lưu thay đổi.", "Invalid data. No changes made."), null, errors);
            }

            Hub hub = Hub.Create(data);

            try
            {
                hubRepository.Insert(hub);
            }
            catch (DataAccessException)
            {
                return Refused(Lang.T("Không lưu được hub. Chưa có thay đổi nào.", "The hub could not be saved. No changes made."), null);
            }

            return new HubResult(true, Lang.T("Đã tạo hub " + hub.HubId + ".", "Hub " + hub.HubId + " has been created."), hub, new List<string>());
        }

        public HubResult UpdateHub(string hubId, HubData data)
        {
            CheckAccess(adminId);
            Hub? hub = hubRepository.FindById(hubId);

            if (hub == null)
            {
                return NotFound();
            }

            List<string> errors = Validate(data);

            if (errors.Count > 0)
            {
                return Refused(Lang.T("Dữ liệu không hợp lệ. Chưa lưu thay đổi.", "Invalid data. No changes made."), hub, errors);
            }

            if (!hub.AllowsUpdate(data))
            {
                string message = hub.Status == HubStatus.Archived
                    ? Lang.T("Hub đã lưu trữ chỉ được xem, không được chỉnh sửa.", "An archived hub is read-only.")
                    : Lang.T("Hub đang đóng chỉ được sửa tên và địa chỉ.", "A closing hub allows name and address changes only.");
                return Refused(message, hub, new List<string> { message });
            }

            hub.Update(data);

            try
            {
                hubRepository.Update(hub);
            }
            catch (DataAccessException)
            {
                return Refused(Lang.T("Không lưu được thay đổi. Chưa có thay đổi nào.", "The changes could not be saved. No changes made."), hub);
            }

            return new HubResult(true, Lang.T("Đã cập nhật hub " + hub.HubId + ".", "Hub " + hub.HubId + " has been updated."), hub, new List<string>());
        }

        public HubResult DeleteHub(string hubId)
        {
            CheckAccess(adminId);
            Hub? hub = hubRepository.FindById(hubId);

            if (hub == null)
            {
                return NotFound();
            }

            if (hub.Status == HubStatus.Archived)
            {
                return Refused(Lang.T("Không thể xóa hub đã lưu trữ.", "An archived hub cannot be deleted."), hub);
            }

            if (orderRepository.HasOrderHistory(hubId))
            {
                return Refused(Lang.T("Không thể xóa hub đã có lịch sử đơn hàng. Hãy dùng Đóng hub / Lưu trữ hub.",
                    "A hub with order history cannot be deleted. Use Close Hub / Archive Hub instead."), hub);
            }

            if (kitchenStaffRepository.CountByHub(hubId) > 0)
            {
                return Refused(Lang.T("Không thể xóa hub còn nhân viên bếp. Hãy điều chuyển nhân viên trước.",
                    "A hub with assigned kitchen staff cannot be deleted. Reassign the staff first."), hub);
            }

            try
            {
                hubRepository.Delete(hubId);
            }
            catch (DataAccessException)
            {
                return Refused(Lang.T("Không xóa được hub. Chưa có thay đổi nào.", "The hub could not be deleted. No changes made."), hub);
            }

            return new HubResult(true, Lang.T("Đã xóa hub " + hubId + ".", "Hub " + hubId + " has been deleted."), null, new List<string>());
        }

        public HubResult CloseHub(string hubId)
        {
            CheckAccess(adminId);
            Hub? hub = hubRepository.FindById(hubId);

            if (hub == null)
            {
                return NotFound();
            }

            if (hub.Status == HubStatus.Archived)
            {
                return Refused(Lang.T("Hub đã được lưu trữ.", "The hub is already archived."), hub);
            }

            string message;

            if (hub.Status == HubStatus.Active)
            {
                hub.StartClosing();
                message = Lang.T("Hub " + hubId + " đã chuyển sang Đang đóng và ngừng nhận đơn mới.", "Hub " + hubId + " is now Closing and stops accepting new orders.");
            }
            else
            {
                int unfinished = orderRepository.CountUnfinishedOrders(hubId);

                if (unfinished > 0)
                {
                    return Refused(Lang.T("Hub vẫn còn " + unfinished + " đơn chưa hoàn tất nên vẫn ở trạng thái Đang đóng. Hãy thử lưu trữ lại sau.",
                        "The hub still has " + unfinished + " unfinished order(s) and stays Closing. Try archiving again later."), hub);
                }

                hub.Archive();
                message = Lang.T("Hub " + hubId + " đã được lưu trữ. Lịch sử đơn hàng được giữ lại.", "Hub " + hubId + " has been archived. Its order history is retained.");
            }

            try
            {
                hubRepository.Update(hub);
            }
            catch (DataAccessException)
            {
                return Refused(Lang.T("Không lưu được thay đổi. Chưa có thay đổi nào.", "The change could not be saved. No changes made."), hub);
            }

            return new HubResult(true, message, hub, new List<string>());
        }

        private List<string> Validate(HubData data)
        {
            List<string> errors = new List<string>();

            if (string.IsNullOrWhiteSpace(data.Name))
            {
                errors.Add(Lang.T("Tên hub không được để trống.", "Hub name is required."));
            }
            else if (data.Name.Trim().Length > 100)
            {
                errors.Add(Lang.T("Tên hub tối đa 100 ký tự.", "Hub name must be at most 100 characters."));
            }

            if (string.IsNullOrWhiteSpace(data.Address))
            {
                errors.Add(Lang.T("Địa chỉ không được để trống.", "Address is required."));
            }
            else if (data.Address.Trim().Length > 200)
            {
                errors.Add(Lang.T("Địa chỉ tối đa 200 ký tự.", "Address must be at most 200 characters."));
            }

            if (data.KitchenCapacity <= 0)
            {
                errors.Add(Lang.T("Công suất bếp phải là số nguyên lớn hơn 0.", "Kitchen capacity must be a whole number greater than zero."));
            }

            return errors;
        }

        private List<string> ValidateNewHub(HubData data)
        {
            List<string> errors = new List<string>();
            string hubId = data.HubId?.Trim().ToUpperInvariant() ?? string.Empty;

            if (!HubIdPattern.IsMatch(hubId))
            {
                errors.Add(Lang.T("Mã hub phải có dạng H01, H02, ...", "Hub ID must follow the format H01, H02, ..."));
            }
            else if (hubRepository.FindById(hubId) != null)
            {
                errors.Add(Lang.T("Mã hub " + hubId + " đã tồn tại.", "Hub ID " + hubId + " already exists."));
            }

            if (string.IsNullOrWhiteSpace(data.Phone) || !PhonePattern.IsMatch(data.Phone.Trim()))
            {
                errors.Add(Lang.T("Số điện thoại không hợp lệ.", "Phone number is invalid."));
            }

            if (string.IsNullOrWhiteSpace(data.Email) || !IsEmail(data.Email.Trim()))
            {
                errors.Add(Lang.T("Email không hợp lệ.", "Email is invalid."));
            }
            else if (data.Email.Trim().Length > 100)
            {
                errors.Add(Lang.T("Email tối đa 100 ký tự.", "Email must be at most 100 characters."));
            }

            if (data.Description != null && data.Description.Trim().Length > 200)
            {
                errors.Add(Lang.T("Mô tả tối đa 200 ký tự.", "Description must be at most 200 characters."));
            }

            return errors;
        }

        private static bool IsEmail(string value)
        {
            return MailAddress.TryCreate(value, out MailAddress? address) && address.Address == value && value.Contains('.');
        }

        private bool CheckAccess(string adminId)
        {
            AccessGuard.Require(userRepository, adminId, UserRole.Admin);
            return true;
        }

        private static HubResult NotFound()
        {
            string message = Lang.T("Không tìm thấy hub. Chưa có thay đổi nào.", "Hub not found. No changes made.");
            return new HubResult(false, message, null, new List<string> { message });
        }

        private static HubResult Refused(string message, Hub? hub, List<string>? errors = null)
        {
            return new HubResult(false, message, hub, errors ?? new List<string> { message });
        }
    }
}
