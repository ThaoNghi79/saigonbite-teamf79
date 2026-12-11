using System.Globalization;
using SaigonBite.Common;
using SaigonBite.Domain;
using SaigonBite.Services;

namespace SaigonBite.Views.Controls
{
    public static class Labels
    {
        private static readonly CultureInfo Vietnamese = new CultureInfo("vi-VN");
        private static readonly CultureInfo EnglishCulture = new CultureInfo("en-US");

        public static string Status(OrderStatus status)
        {
            return status switch
            {
                OrderStatus.Pending => Lang.T("Chờ xác nhận", "Pending"),
                OrderStatus.Accepted => Lang.T("Đã nhận đơn", "Accepted"),
                OrderStatus.Preparing => Lang.T("Đang chuẩn bị", "Preparing"),
                OrderStatus.Ready => Lang.T("Sẵn sàng", "Ready"),
                OrderStatus.PickedUp => Lang.T("Đã lấy hàng", "Picked Up"),
                OrderStatus.Delivered => Lang.T("Đã giao", "Delivered"),
                OrderStatus.DeliveryFailed => Lang.T("Giao thất bại", "Delivery Failed"),
                OrderStatus.Rejected => Lang.T("Bị từ chối", "Rejected"),
                _ => Lang.T("Đã hủy", "Cancelled")
            };
        }

        public static string StatusNote(OrderStatus status)
        {
            return status switch
            {
                OrderStatus.Pending => Lang.T("Đơn hàng đã được đặt.", "Order has been placed."),
                OrderStatus.Accepted => Lang.T("Bếp đã nhận đơn.", "Kitchen accepted the order."),
                OrderStatus.Preparing => Lang.T("Đơn hàng đang được chuẩn bị.", "Order is being prepared."),
                OrderStatus.Ready => Lang.T("Món đã sẵn sàng để giao.", "Food is ready for pickup."),
                OrderStatus.PickedUp => Lang.T("Shipper đã lấy hàng.", "Shipper picked up the order."),
                OrderStatus.Delivered => Lang.T("Đơn hàng đã giao thành công.", "Order has been delivered."),
                OrderStatus.DeliveryFailed => Lang.T("Giao hàng không thành công.", "Delivery failed."),
                OrderStatus.Rejected => Lang.T("Bếp đã từ chối đơn.", "Kitchen rejected the order."),
                _ => Lang.T("Đơn hàng đã bị hủy.", "Order was cancelled.")
            };
        }

        public static BadgeColors StatusColors(OrderStatus status)
        {
            return status switch
            {
                OrderStatus.Pending => new BadgeColors(Ui.Hex("#FFF1D6"), Ui.Hex("#E07B00")),
                OrderStatus.Accepted => new BadgeColors(Ui.Hex("#E0EEFD"), Ui.Hex("#1E63B8")),
                OrderStatus.Preparing => new BadgeColors(Ui.Hex("#DDF5DD"), Ui.Hex("#1E7B34")),
                OrderStatus.Ready => new BadgeColors(Ui.Hex("#FFF1D6"), Ui.Hex("#C77700")),
                OrderStatus.PickedUp => new BadgeColors(Ui.Hex("#E0EEFD"), Ui.Hex("#1E63B8")),
                OrderStatus.Delivered => new BadgeColors(Ui.Hex("#E2F6E4"), Ui.Hex("#1E7B34")),
                OrderStatus.DeliveryFailed => new BadgeColors(Ui.Hex("#FDE4E7"), Ui.Hex("#C62828")),
                OrderStatus.Rejected => new BadgeColors(Ui.Hex("#FDE4E7"), Ui.Hex("#C62828")),
                _ => new BadgeColors(Ui.Hex("#ECEFF4"), Ui.Hex("#4B5563"))
            };
        }

        public static string StatusIcon(OrderStatus status)
        {
            return status switch
            {
                OrderStatus.Pending => "st_pending",
                OrderStatus.Accepted => "st_delivered",
                OrderStatus.Preparing => "st_preparing",
                OrderStatus.Ready => "st_ready",
                OrderStatus.PickedUp => "st_pickedup",
                OrderStatus.Delivered => "st_delivered",
                OrderStatus.DeliveryFailed => "st_rejected",
                OrderStatus.Rejected => "st_rejected",
                _ => "st_cancelled"
            };
        }

        public static string HubStatus(HubStatus status)
        {
            return status switch
            {
                Domain.HubStatus.Active => Lang.T("Hoạt động", "Active"),
                Domain.HubStatus.Closing => Lang.T("Đang đóng", "Closing"),
                _ => Lang.T("Đã lưu trữ", "Archived")
            };
        }

        public static BadgeColors HubColors(HubStatus status)
        {
            return status switch
            {
                Domain.HubStatus.Active => new BadgeColors(Ui.Hex("#DFF5E3"), Ui.Hex("#15803D"), Ui.Hex("#16A34A")),
                Domain.HubStatus.Closing => new BadgeColors(Ui.Hex("#FFF2CC"), Ui.Hex("#C07A00"), Ui.Hex("#F59E0B")),
                _ => new BadgeColors(Ui.Hex("#ECEEF2"), Ui.Hex("#374151"), Ui.Hex("#6B7280"))
            };
        }

        public static string ReportType(string type)
        {
            return type switch
            {
                ReportTypes.Sales => Lang.T("Báo cáo doanh thu", "Sales Report"),
                ReportTypes.HubWorkload => Lang.T("Khối lượng hub", "Hub Workload"),
                _ => Lang.T("Hiệu suất giao hàng", "Delivery Performance")
            };
        }

        public static string Role(UserRole role)
        {
            return role switch
            {
                UserRole.Customer => Lang.T("Khách hàng", "Customer"),
                UserRole.KitchenStaff => Lang.T("Nhân viên bếp", "Kitchen Staff"),
                UserRole.Admin => Lang.T("Quản trị viên", "Admin"),
                _ => Lang.T("Quản lý", "Manager")
            };
        }

        public static string PaymentMethod(PaymentMethod? method)
        {
            return method switch
            {
                Domain.PaymentMethod.OnlinePayment => Lang.T("Trực tuyến", "Online"),
                Domain.PaymentMethod.COD => Lang.T("Tiền mặt (COD)", "Cash (COD)"),
                _ => "–"
            };
        }

        public static string Money(decimal amount)
        {
            return Lang.English
                ? amount.ToString("#,##0", EnglishCulture) + " VND"
                : amount.ToString("#,##0", Vietnamese) + " đ";
        }

        public static string Number(decimal value, int decimals = 0)
        {
            string format = decimals == 0 ? "#,##0" : "#,##0." + new string('#', decimals);
            return value.ToString(format, Lang.English ? EnglishCulture : Vietnamese);
        }

        public static string Date(DateTime value)
        {
            return value.ToString("dd/MM/yyyy");
        }

        public static string DateTimeText(DateTime value)
        {
            return value.ToString("dd/MM/yyyy HH:mm");
        }

        public static string Time(DateTime value)
        {
            return value.ToString("HH:mm");
        }

        public static string FoodImage(string itemName)
        {
            string name = itemName.ToLowerInvariant();
            (string Image, string[] Words)[] groups =
            {
                ("food_banhmi.png", new[] { "bánh mì" }),
                ("food_hotpot.png", new[] { "lẩu" }),
                ("food_dessert.png", new[] { "chè" }),
                ("food_smoothie.png", new[] { "sinh tố", "nước ép", "trà sữa" }),
                ("food_coffee.png", new[] { "cà phê", "trà", "nước" }),
                ("food_roll.png", new[] { "gỏi cuốn", "gỏi", "salad" }),
                ("food_pancake.png", new[] { "bánh xèo" }),
                ("food_rice.png", new[] { "cơm", "cá kho", "lúc lắc", "sườn" }),
                ("food_noodle.png", new[] { "phở", "bún", "hủ tiếu", "mì", "bánh canh", "miến" })
            };

            foreach ((string image, string[] words) in groups)
            {
                if (words.Any(name.Contains))
                {
                    return image;
                }
            }

            return "food_noodle.png";
        }

        public static string OrderImage(Order order)
        {
            OrderItem? first = order.Items.OrderBy(i => i.LineNumber).FirstOrDefault();
            return first == null ? "food_noodle.png" : FoodImage(first.ItemName);
        }

        public static string HubLabel(Hub? hub)
        {
            return hub == null ? "–" : hub.HubId + " – " + hub.Name;
        }
    }
}
