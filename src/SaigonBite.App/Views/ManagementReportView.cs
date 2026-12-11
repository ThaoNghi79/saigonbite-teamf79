using SaigonBite.Common;
using SaigonBite.Controllers;
using SaigonBite.DataAccess;
using SaigonBite.Domain;
using SaigonBite.Services;
using SaigonBite.Views.Controls;

namespace SaigonBite.Views
{
    public partial class ManagementReportView : PortalForm
    {
        private readonly ReportController controller;
        private List<string> reportTypes = new List<string>();
        private List<Hub> hubs = new List<Hub>();
        private int typeIndex;
        private DateTime? startDate;
        private DateTime? endDate;
        private int hubIndex;
        private Report? report;

        public ManagementReportView(string managerId)
        {
            InitializeComponent();
            controller = new ReportController(managerId, new OrderRepository(), new PaymentRepository(), new DeliveryRepository(), new HubRepository(), new ReportCalculator(), new UserRepository());
            startDate = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            endDate = DateTime.Today;
            OpenReportsScreen();
        }

        protected override float SideWidth => 280f;
        protected override string SideSubtitle => Lang.T("Cổng quản lý", "Manager Portal");

        protected override IEnumerable<NavItem> NavItems()
        {
            yield return new NavItem("dashboard", "nav_home", () => Lang.T("Tổng quan", "Dashboard"), OpenDashboard);
            yield return new NavItem("reports", "nav_report", () => Lang.T("Báo cáo quản lý", "Management Reports"), OpenReportsScreen);
        }

        public void ShowReportTypes(List<string> types)
        {
            reportTypes = types;
            Open(Lang.T("Cổng quản lý", "Manager Portal"), "reports", RenderReports);
        }

        public void SubmitSelection(ReportRequest request)
        {
            if (!TryGet(() => controller.GenerateReport(controller.ManagerId, request), out Report? result) || result == null)
            {
                return;
            }

            ShowReport(result);
        }

        public void ShowReport(Report generated)
        {
            report = generated;
            Rebuild();

            if (generated.IsEmpty)
            {
                ShowMessage(Lang.T("Không có dữ liệu trong phạm vi đã chọn.", "No data for this scope."));
            }
        }

        public void ShowMessage(string message)
        {
            Toast.Show(this, message, ToastKind.Info);
        }

        public void ShowSignInRequest()
        {
            Dialogs.Message(this, Lang.T("Cần đăng nhập lại", "Sign in required"), Lang.T("Vui lòng đăng nhập lại để tiếp tục.", "Please sign in again to continue."), true, SignOut);
        }

        private void OpenReportsScreen()
        {
            bool ok = Guard(() =>
            {
                reportTypes = controller.OpenReports(controller.ManagerId);
                hubs = controller.ListHubs(controller.ManagerId);
            });

            if (ok)
            {
                ShowReportTypes(reportTypes);
            }
        }

        private void OpenDashboard()
        {
            ReportRequest month = new ReportRequest { ReportType = ReportTypes.Sales, StartDate = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1), EndDate = DateTime.Today };
            Report? sales = Guard(() => controller.GenerateReport(controller.ManagerId, month));
            Report? delivery = sales == null ? null : Guard(() => controller.GenerateReport(controller.ManagerId, new ReportRequest { ReportType = ReportTypes.DeliveryPerformance, StartDate = month.StartDate, EndDate = month.EndDate }));
            Report? workload = delivery == null ? null : Guard(() => controller.GenerateReport(controller.ManagerId, new ReportRequest { ReportType = ReportTypes.HubWorkload }));

            if (sales != null && delivery != null && workload != null)
            {
                Open(Lang.T("Cổng quản lý", "Manager Portal"), "dashboard", c => RenderDashboard(c, sales, delivery, workload));
            }
        }

        private void ReportHeader(Canvas c, bool dashboard = false)
        {
            c.Draw(g =>
            {
                Ui.Picture(g, "c_hdr_report.png", c.R(302, 66, 84, 84));
                Ui.Text(g, dashboard ? Lang.T("Tổng quan", "Dashboard") : Lang.T("Báo cáo quản lý", "Management Reports"), Ui.Bold(37), Ui.Navy, c.R(402, 66, 660, 50));
                Ui.Text(g, dashboard ? Lang.T("Tình hình doanh thu, giao hàng và công suất bếp tháng này.", "This month's sales, deliveries and kitchen workload.") : Lang.T("Tạo và xem các báo cáo vận hành.", "Generate and view operational reports."), Ui.F(21), Ui.Gray, c.R(403, 116, 660, 32));
            });
            UserCluster(c);
        }

        private void RenderReports(Canvas c)
        {
            ReportHeader(c);
            c.Draw(g =>
            {
                Ui.Card(g, c.R(300, 176, 1220, 210), 18f);
                Ui.Icon(g, "sec_doc", c.R(322, 192, 36, 42), Ui.Blue);
                Ui.Text(g, Lang.T("Tiêu chí báo cáo", "Report Criteria"), Ui.Bold(26), Ui.Navy, c.R(377, 190, 500, 44));
                Required(g, c, Lang.T("Loại báo cáo", "Report Type"), 325, 258, true);
                Required(g, c, Lang.T("Ngày bắt đầu", "Start Date"), 628, 258, false);
                Required(g, c, Lang.T("Ngày kết thúc", "End Date"), 847, 258, false);
                Required(g, c, "Hub", 1060, 258, false);
            });

            Select type = c.Add(new Select { FontPx = 20f }, 325, 296, 273, 54);
            type.SetItems(reportTypes.Select(Labels.ReportType), typeIndex);
            type.SelectedIndexChanged += (s, e) => typeIndex = type.SelectedIndex;
            DateBox start = c.Add(new DateBox { Value = startDate, FontPx = 20f }, 628, 296, 190, 54);
            start.ValueChanged += (s, e) => startDate = start.Value;
            DateBox end = c.Add(new DateBox { Value = endDate, FontPx = 20f }, 847, 296, 186, 54);
            end.ValueChanged += (s, e) => endDate = end.Value;
            Select hub = c.Add(new Select { FontPx = 20f }, 1060, 296, 192, 54);
            List<string> hubItems = new List<string> { Lang.T("Tất cả hub", "All Hubs") };
            hubItems.AddRange(hubs.Select(h => h.HubId + " – " + h.Name));
            hub.SetItems(hubItems, hubIndex);
            hub.SelectedIndexChanged += (s, e) => hubIndex = hub.SelectedIndex;
            Btn generate = c.Add(new Btn { Style = BtnStyle.Primary, Text = Lang.T("Tạo báo cáo", "Generate Report"), IconName = "search", IconSize = 28f, FontPx = 21f, IconColor = Color.White }, 1278, 291, 224, 64);
            generate.Click += (s, e) =>
            {
                List<string> errors = new List<string>();

                if (typeIndex < 0 || typeIndex >= reportTypes.Count)
                {
                    type.Error = true;
                    type.Invalidate();
                    errors.Add(Lang.T("Vui lòng chọn loại báo cáo.", "Please select a report type."));
                }

                if (errors.Count > 0)
                {
                    Toast.Show(this, errors[0], ToastKind.Error);
                    return;
                }

                SubmitSelection(new ReportRequest
                {
                    ReportType = reportTypes[typeIndex],
                    StartDate = startDate,
                    EndDate = endDate,
                    HubId = hubIndex > 0 ? hubs[hubIndex - 1].HubId : null
                });
            };

            c.Draw(g => Ui.Card(g, c.R(300, 408, 1220, 560), 18f));

            if (report == null)
            {
                c.Draw(g =>
                {
                    Ui.Icon(g, "sec_doc", c.R(326, 426, 36, 42), Ui.Blue);
                    Ui.Text(g, Lang.T("Kết quả báo cáo", "Report Result"), Ui.Bold(26), Ui.Navy, c.R(380, 424, 500, 44));
                    Ui.Fill(g, c.R(316, 488, 1188, 462), 16f, Ui.Hex("#EEF4FB"));
                    Ui.Picture(g, "c_empty_report.png", c.R(862, 580, 96, 120));
                    Ui.Wrap(g, Lang.T("Chọn tiêu chí và nhấn “Tạo báo cáo” để xem báo cáo.", "Select report criteria and click “Generate Report” to view the report."), Ui.F(23), Ui.Gray, c.R(660, 740, 500, 80), true);
                });
                return;
            }

            Panel host = c.Add(new Panel { AutoScroll = true, BackColor = Ui.CardFill }, 304, 412, 1212, 552);
            float height = report.ReportType == ReportTypes.HubWorkload ? WorkloadHeight(report) : 552f;
            Canvas inner = new Canvas { Origin = new PointF(304, 412), BackColor = Ui.CardFill, Bounds = Ui.R(0, 0, 1212 - (height > 552 ? 22 : 0), height) };
            host.Controls.Add(inner);

            switch (report.ReportType)
            {
                case ReportTypes.Sales:
                    RenderSales(inner, report);
                    break;
                case ReportTypes.HubWorkload:
                    RenderWorkload(inner, report);
                    break;
                default:
                    RenderDelivery(inner, report);
                    break;
            }
        }

        private static void Required(Graphics g, Canvas c, string text, float x, float y, bool required)
        {
            Font font = Ui.F(20);
            Ui.Text(g, text, font, Ui.Ink, c.R(x, y, 260, 32));

            if (required)
            {
                Ui.Text(g, "*", Ui.Bold(20), Ui.Red, new Rectangle(c.X(x) + Ui.Width(text, font) + Ui.S(6), c.Y(y - 2), Ui.S(20), Ui.S(32)));
            }
        }

        private void ResultTitle(Graphics g, Canvas c, Report r, string title)
        {
            Ui.Icon(g, "sec_doc", c.R(322, 424, 36, 42), Ui.Blue);
            Font titleFont = Ui.Bold(27);
            Ui.Text(g, title, titleFont, Ui.Navy, c.R(377, 422, 400, 46));
            float x = 377 + Ui.Width(title, titleFont) / Ui.K + 30;
            c.VLine(g, Ui.Divider, x, 430, 462);
            Ui.Icon(g, "cal_report", c.R(x + 28, 428, 34, 34), Ui.Hex("#2C4A7A"));
            string period = r.StartDate.HasValue && r.EndDate.HasValue ? Labels.Date(r.StartDate.Value) + " – " + Labels.Date(r.EndDate.Value) : Lang.T("Toàn bộ thời gian", "All time");
            Font font = Ui.F(21);
            Ui.Text(g, period, font, Ui.Ink, c.R(x + 74, 424, 360, 44));
            float x2 = x + 74 + Ui.Width(period, font) / Ui.K + 34;
            c.VLine(g, Ui.Divider, x2, 430, 462);
            Ui.Icon(g, "hubs", c.R(x2 + 28, 428, 36, 36), Ui.Hex("#2C4A7A"));
            Hub? hub = hubs.FirstOrDefault(h => h.HubId == r.HubId);
            Ui.Text(g, hub == null ? Lang.T("Tất cả hub", "All Hubs") : hub.HubId + " – " + hub.Name, font, Ui.Ink, c.R(x2 + 74, 424, 320, 44));
        }

        private void RenderSales(Canvas c, Report r)
        {
            List<string> groups = r.Groups();
            decimal maxValue = groups.Select(gid => r.Number("gross", gid)).DefaultIfEmpty(0m).Max();
            bool millions = maxValue >= 1_000_000m;
            bool small = maxValue < 1_000m;
            decimal unit = millions ? 1_000_000m : small ? 1m : 1_000m;

            c.Draw(g =>
            {
                ResultTitle(g, c, r, Lang.T("Báo cáo doanh thu", "Sales Report"));

                (string Key, string Icon, string Title, string Caption, Color Back, Color Border)[] cards =
                {
                    ("gross", "c_r_gross.png", Lang.T("Doanh thu gộp", "Gross Sales"), Lang.T("Doanh thu gộp", "Gross sales"), Ui.Hex("#EEF6FE"), Ui.Hex("#CFE3F8")),
                    ("discounts", "c_r_disc.png", Lang.T("Giảm giá", "Discounts"), Lang.T("Khoản giảm giá", "Discount amount"), Ui.Hex("#FFF7EA"), Ui.Hex("#F6DFB8")),
                    ("salesRefunds", "c_r_refund.png", Lang.T("Hoàn tiền bán hàng", "Sales Refunds"), Lang.T("Hoàn tiền đơn đã giao", "Refunds of delivered orders"), Ui.Hex("#FEF1F2"), Ui.Hex("#F5D1D5")),
                    ("net", "c_r_net.png", Lang.T("Doanh thu thuần", "Net Sales"), Lang.T("Doanh thu thuần", "Net sales"), Ui.Hex("#EEF8EF"), Ui.Hex("#CDE9D2")),
                    ("otherRefunds", "c_r_other.png", Lang.T("Hoàn tiền khác", "Other Refunds"), Lang.T("Các khoản hoàn tiền khác", "Other refunds"), Ui.Hex("#F4F1FC"), Ui.Hex("#DDD6F3"))
                };

                float width = (1184f - 4 * 14f) / 5f;

                for (int i = 0; i < cards.Length; i++)
                {
                    float x = 318 + i * (width + 14);
                    Ui.Fill(g, c.R(x, 482, width, 124), 14f, cards[i].Back, cards[i].Border, 1.2f);
                    Ui.Picture(g, cards[i].Icon, c.R(x + 16, 496, 42, 42));
                    Ui.Text(g, cards[i].Title, Ui.Semi(19), Ui.Ink, c.R(x + 68, 496, width - 74, 30), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                    Ui.Text(g, Labels.Money(r.Number(cards[i].Key)), Ui.Bold(24), Ui.Navy, c.R(x + 14, 530, width - 20, 40), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                    Ui.Text(g, cards[i].Caption, Ui.F(16), Ui.Gray, c.R(x + 8, 570, width - 16, 28), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                }

                Ui.Fill(g, c.R(318, 620, 1184, 40), 8f, Ui.Hex("#E7F0FB"));
                Ui.Icon(g, "info", c.R(334, 628, 26, 26), Ui.Hex("#2C4A7A"));
                Ui.Text(g, Lang.T("Doanh thu thuần = Doanh thu gộp – Giảm giá – Hoàn tiền bán hàng (chỉ tính đơn Đã giao)", "Net Sales = Gross Sales – Discounts – Sales Refunds (Delivered orders only)"), Ui.F(18, FontStyle.Italic), Ui.Ink, c.R(374, 620, 1100, 40));

                Ui.Fill(g, c.R(318, 674, 1184, 280), 14f, Color.White, Ui.Hex("#DCE6F1"), 1.2f);
                Ui.Icon(g, "sec_chart", c.R(336, 688, 34, 32), Ui.Blue);
                Ui.Text(g, Lang.T("Doanh thu theo hub", "Sales by Hub"), Ui.Bold(24), Ui.Navy, c.R(380, 684, 400, 40));

                if (groups.Count == 0)
                {
                    Ui.Center(g, Lang.T("Không có đơn Đã giao trong phạm vi này.", "No delivered orders in this scope."), Ui.F(20), Ui.Muted, c.R(318, 780, 1184, 60));
                    return;
                }

                List<decimal> gross = groups.Select(gid => r.Number("gross", gid) / unit).ToList();
                List<decimal> net = groups.Select(gid => r.Number("net", gid) / unit).ToList();
                Charts.Bars(g, c.R(336, 726, 960, 222), groups,
                    new List<(string, Color, List<decimal>)>
                    {
                        (Lang.T("Doanh thu gộp", "Gross Sales"), Ui.Hex("#1A7FE8"), gross),
                        (Lang.T("Doanh thu thuần", "Net Sales"), Ui.Hex("#9CCFF8"), net)
                    },
                    millions ? Lang.T("triệu đ", "million đ") : small ? "đ" : Lang.T("nghìn đ", "thousand đ"),
                    v => Labels.Number(v, 1));

                Ui.Fill(g, c.R(1318, 770, 168, 92), 10f, Color.White, Ui.Hex("#DCE6F1"), 1.2f);
                Ui.Fill(g, c.R(1334, 790, 20, 20), 4f, Ui.Hex("#1A7FE8"));
                Ui.Text(g, Lang.T("Gộp", "Gross Sales"), Ui.F(18), Ui.Ink, c.R(1364, 784, 120, 32));
                Ui.Fill(g, c.R(1334, 826, 20, 20), 4f, Ui.Hex("#9CCFF8"));
                Ui.Text(g, Lang.T("Thuần", "Net Sales"), Ui.F(18), Ui.Ink, c.R(1364, 820, 120, 32));
            });
        }

        private static float WorkloadHeight(Report r)
        {
            int count = r.Groups().Count;
            int cardRows = (int)Math.Ceiling(count / 3.0);
            return Math.Max(552f, 154 + cardRows * 156 + 130 + count * 47 + 50);
        }

        private void RenderWorkload(Canvas c, Report r)
        {
            List<string> groups = r.Groups();
            int cardRows = (int)Math.Ceiling(groups.Count / 3.0);
            float historyTop = 524 + cardRows * 156;

            c.Draw(g =>
            {
                Ui.Text(g, Lang.T("Báo cáo khối lượng hub", "Hub Workload Report"), Ui.Bold(27), Ui.Navy, c.R(323, 420, 600, 44));
                Ui.Right(g, (r.StartDate.HasValue ? Labels.Date(r.StartDate.Value) + " – " + Labels.Date(r.EndDate!.Value) : Lang.T("Toàn bộ thời gian", "All time")) + " | " + (r.HubId ?? Lang.T("Tất cả hub", "All Hubs")), Ui.F(19), Ui.Gray, c.R(880, 420, 600, 44));
                c.HLine(g, Ui.Divider, 320, 1480, 468);
                Ui.Text(g, Lang.T("Khối lượng bếp hiện tại", "Current Kitchen Workload"), Ui.Bold(22), Ui.Navy, c.R(323, 472, 500, 36));
                Ui.Right(g, Lang.T("Ảnh chụp hiện tại • không phụ thuộc bộ lọc ngày", "Current snapshot • independent of date filters"), Ui.F(16), Ui.Gray, c.R(880, 472, 600, 36));

                float width = (1164f - 2 * 16f) / 3f;

                for (int i = 0; i < groups.Count; i++)
                {
                    string id = groups[i];
                    decimal active = r.Number("active", id);
                    decimal capacity = r.Number("capacity", id);
                    decimal ratio = capacity > 0 ? active / capacity : 0m;
                    bool full = capacity > 0 && active >= capacity;
                    float x = 318 + (i % 3) * (width + 16);
                    float y = 516 + (i / 3) * 156;
                    Ui.Fill(g, c.R(x, y, width, 142), 14f, full ? Ui.Hex("#FFFBEE") : Color.White, full ? Ui.Hex("#F1D89B") : Ui.Hex("#DCE6F1"), 1.3f);
                    Ui.Text(g, id, Ui.Bold(22), Ui.Navy, c.R(x + 18, y + 8, 120, 34));
                    Ui.Right(g, full ? Lang.T("Đầy công suất", "At capacity") : Lang.T("Trong công suất", "Within capacity"), Ui.Semi(17), full ? Ui.Hex("#B7791F") : Ui.Hex("#1E7FD0"), c.R(x + 150, y + 8, width - 168, 34));
                    Font big = Ui.Bold(32);
                    string load = Labels.Number(active) + " / " + Labels.Number(capacity);
                    Ui.Text(g, load, big, Ui.Navy, c.R(x + 18, y + 40, 200, 46));
                    Ui.Text(g, Lang.T("đơn đang xử lý", "active orders"), Ui.F(17), Ui.Gray, c.R(x + 18 + Ui.Width(load, big) / Ui.K + 18, y + 52, 160, 30));
                    Ui.Right(g, Labels.Number(ratio * 100m) + "%", Ui.Bold(30), full ? Ui.Hex("#B7791F") : Ui.Hex("#1E7FD0"), c.R(x + width - 140, y + 40, 122, 46));
                    Charts.Progress(g, c.R(x + 18, y + 92, width - 36, 8), ratio, full ? Ui.Hex("#B07C29") : Ui.Hex("#1E7FD0"));
                    Ui.Text(g, Lang.T("Công suất bếp: ", "Kitchen capacity: ") + Labels.Number(capacity) + Lang.T(" đơn", " orders"), Ui.F(16), Ui.Gray, c.R(x + 18, y + 106, 260, 28));
                    Ui.Right(g, Lang.T("Mức sử dụng", "Utilization"), Ui.F(16), Ui.Gray, c.R(x + width - 160, y + 106, 142, 28));
                }

                float tableHeight = 130 + groups.Count * 47 + 34;
                Ui.Fill(g, c.R(318, historyTop, 1164, tableHeight), 14f, Color.White, Ui.Hex("#DCE6F1"), 1.2f);
                Ui.Text(g, Lang.T("Kết quả đơn hàng theo kỳ", "Historical Order Outcomes"), Ui.Bold(22), Ui.Navy, c.R(338, historyTop + 12, 500, 34));
                Ui.Text(g, Lang.T("Đơn đặt trong kỳ đã chọn", "Orders placed within the selected period"), Ui.F(16), Ui.Gray, c.R(338, historyTop + 44, 500, 26));

                (string Key, string Label, Color Color)[] outcomes =
                {
                    ("delivered", Labels.Status(OrderStatus.Delivered), Ui.Hex("#2E8FDB")),
                    ("rejected", Labels.Status(OrderStatus.Rejected), Ui.Hex("#E9A84A")),
                    ("cancelled", Labels.Status(OrderStatus.Cancelled), Ui.Hex("#E07E8C")),
                    ("failed", Labels.Status(OrderStatus.DeliveryFailed), Ui.Hex("#9D94D0"))
                };

                float legendX = 900;

                foreach ((string _, string label, Color color) in outcomes)
                {
                    Ui.Fill(g, c.R(legendX, historyTop + 22, 14, 14), 3f, color);
                    Ui.Text(g, label, Ui.F(16), Ui.Ink, c.R(legendX + 22, historyTop + 14, 140, 30));
                    legendX += 32 + Ui.Width(label, Ui.F(16)) / Ui.K + 18;
                }

                float head = historyTop + 78;
                Ui.Fill(g, c.R(334, head, 1132, 36), 6f, Ui.Hex("#EEF4FB"));
                Ui.Text(g, "Hub", Ui.Semi(16), Ui.Ink, c.R(348, head, 100, 36));
                Ui.Text(g, Lang.T("Đơn theo kết quả", "Orders by outcome"), Ui.Semi(16), Ui.Ink, c.R(456, head, 300, 36));
                float[] columns = { 1030, 1130, 1230, 1330, 1422 };
                string[] headers = { outcomes[0].Label, outcomes[1].Label, outcomes[2].Label, outcomes[3].Label, Lang.T("Tổng đơn", "Total orders") };

                for (int k = 0; k < columns.Length; k++)
                {
                    Ui.Center(g, headers[k], Ui.Semi(16), Ui.Ink, c.R(columns[k] - 50, head, 100, 36));
                }

                decimal maxTotal = groups.Select(id => r.Number("total", id)).DefaultIfEmpty(0m).Max();

                for (int i = 0; i < groups.Count; i++)
                {
                    string id = groups[i];
                    float y = head + 40 + i * 47;
                    Ui.Text(g, id, Ui.Bold(19), Ui.Navy, c.R(348, y, 100, 47));
                    decimal total = r.Number("total", id);
                    Rectangle track = c.R(456, y + 12, 490, 22);
                    int filled = maxTotal > 0 ? (int)Math.Round(track.Width * (double)(total / maxTotal)) : 0;
                    Ui.Fill(g, track, 2f, Ui.Hex("#EEF3F9"));
                    Charts.Stacked(g, new Rectangle(track.X, track.Y, Math.Max(1, filled), track.Height), outcomes.Select(o => (r.Number(o.Key, id), o.Color)).ToList(), Math.Max(1m, outcomes.Sum(o => r.Number(o.Key, id))));

                    for (int k = 0; k < 4; k++)
                    {
                        Ui.Center(g, Labels.Number(r.Number(outcomes[k].Key, id)), Ui.F(19), Ui.Ink, c.R(columns[k] - 60, y, 120, 47));
                    }

                    Ui.Center(g, Labels.Number(total), Ui.Bold(19), Ui.Navy, c.R(columns[4] - 60, y, 120, 47));

                    if (i < groups.Count - 1)
                    {
                        c.HLine(g, Ui.Divider, 334, 1466, y + 47);
                    }
                }

                Ui.Right(g, Lang.T("Đơn bếp đang xử lý = Chờ xác nhận + Đã nhận đơn + Đang chuẩn bị", "Active kitchen orders = Pending + Accepted + Preparing"), Ui.F(15), Ui.Gray, c.R(780, historyTop + tableHeight - 34, 682, 28));
            });
        }

        private void RenderDelivery(Canvas c, Report r)
        {
            decimal delivered = r.Number("delivered");
            decimal failed = r.Number("failed");
            ReportFigure? rate = r.Find("rate");
            ReportFigure? average = r.Find("avgMinutes");
            decimal total = delivered + failed;

            c.Draw(g =>
            {
                Ui.Text(g, Lang.T("Báo cáo hiệu suất giao hàng", "Delivery Performance Report"), Ui.Bold(27), Ui.Navy, c.R(323, 420, 700, 44));
                Ui.Right(g, (r.StartDate.HasValue ? Labels.Date(r.StartDate.Value) + " – " + Labels.Date(r.EndDate!.Value) : Lang.T("Toàn bộ thời gian", "All time")) + " | " + (r.HubId ?? Lang.T("Tất cả hub", "All Hubs")), Ui.F(19), Ui.Gray, c.R(900, 420, 600, 44));
                c.HLine(g, Ui.Divider, 320, 1500, 468);

                (string Title, string Value, string Caption, Color Back, Color Fore)[] cards =
                {
                    (Lang.T("Giao thành công", "Successful deliveries"), Labels.Number(delivered), Lang.T("Đơn đã giao", "Delivered orders"), Ui.Hex("#E8F6FE"), Ui.Hex("#2F7FB8")),
                    (Lang.T("Giao thất bại", "Failed deliveries"), Labels.Number(failed), Lang.T("Đơn giao thất bại", "Delivery Failed orders"), Ui.Hex("#FFF0F1"), Ui.Hex("#C0485D")),
                    (Lang.T("Tỷ lệ thành công", "Success rate"), rate?.Available == true ? Labels.Number(rate.Number ?? 0m, 1) + "%" : "N/A", Lang.T("Đã giao / số lần giao hoàn tất", "Delivered / completed attempts"), Ui.Hex("#E9F6ED"), Ui.Hex("#2E8A57")),
                    (Lang.T("Thời gian giao TB", "Average delivery time"), average?.Available == true ? Labels.Number(average.Number ?? 0m, 1) + Lang.T(" phút", " min") : "N/A", Lang.T("Đơn giao thành công hợp lệ", "Valid successful deliveries"), Ui.Hex("#F2F1FA"), Ui.Hex("#5B5A9E"))
                };

                float width = (1184f - 3 * 16f) / 4f;

                for (int i = 0; i < cards.Length; i++)
                {
                    float x = 318 + i * (width + 16);
                    Ui.Fill(g, c.R(x, 482, width, 124), 14f, cards[i].Back);
                    Ui.Text(g, cards[i].Title, Ui.Semi(20), Ui.Ink, c.R(x + 18, 490, width - 30, 34));
                    Ui.Text(g, cards[i].Value, Ui.Bold(36), cards[i].Fore, c.R(x + 18, 522, width - 30, 50));
                    Ui.Text(g, cards[i].Caption, Ui.F(16), Ui.Gray, c.R(x + 18, 572, width - 30, 26));
                }

                Ui.Fill(g, c.R(318, 622, 770, 330), 14f, Color.White, Ui.Hex("#DCE6F1"), 1.2f);
                Ui.Text(g, Lang.T("Kết quả giao hàng", "Delivery Outcomes"), Ui.Bold(24), Ui.Navy, c.R(340, 634, 500, 36));
                Ui.Text(g, Lang.T("Số lần giao thành công và thất bại trong kỳ", "Successful and failed deliveries in the selected period"), Ui.F(16), Ui.Gray, c.R(340, 668, 600, 26));
                Charts.Donut(g, c.R(390, 710, 220, 220), new List<(decimal, Color)> { (delivered, Ui.Hex("#2B89D3")), (failed, Ui.Hex("#DD8794")) }, 28f);
                Ui.Center(g, Labels.Number(total), Ui.Bold(40), Ui.Navy, c.R(390, 776, 220, 56));
                Ui.Center(g, Lang.T("Lần giao", "Deliveries"), Ui.F(17), Ui.Gray, c.R(390, 830, 220, 28));

                (string Label, decimal Value, Color Color)[] legend =
                {
                    (Labels.Status(OrderStatus.Delivered), delivered, Ui.Hex("#2B89D3")),
                    (Labels.Status(OrderStatus.DeliveryFailed), failed, Ui.Hex("#DD8794"))
                };

                for (int i = 0; i < legend.Length; i++)
                {
                    float y = 730 + i * 80;
                    Ui.Fill(g, c.R(668, y + 8, 16, 16), 3f, legend[i].Color);
                    Ui.Text(g, legend[i].Label, Ui.Semi(21), Ui.Ink, c.R(696, y, 300, 32));
                    Ui.Right(g, Labels.Number(legend[i].Value), Ui.Semi(21), Ui.Ink, c.R(960, y, 100, 32));
                    string share = total > 0 ? Labels.Number(legend[i].Value * 100m / total, 1) + "%" : "N/A";
                    Ui.Text(g, share + Lang.T(" kết quả giao hàng", " of delivery outcomes"), Ui.F(16), Ui.Gray, c.R(696, y + 32, 360, 26));
                }

                Ui.Fill(g, c.R(1104, 622, 398, 330), 14f, Color.White, Ui.Hex("#DCE6F1"), 1.2f);
                Ui.Text(g, Lang.T("Ghi chú cách tính", "Calculation Notes"), Ui.Bold(24), Ui.Navy, c.R(1124, 634, 360, 36));
                Ui.Text(g, Lang.T("Tỷ lệ thành công", "Success Rate"), Ui.Semi(20), Ui.Ink, c.R(1124, 676, 360, 30));
                Ui.Text(g, Lang.T("Đã giao / (Đã giao + Giao thất bại)", "Delivered / (Delivered + Delivery Failed)"), Ui.F(17), Ui.Ink, c.R(1124, 706, 370, 28));
                Ui.Text(g, total > 0 ? Labels.Number(delivered) + " / (" + Labels.Number(delivered) + " + " + Labels.Number(failed) + ") = " + Labels.Number(delivered * 100m / total, 1) + "%" : "N/A", Ui.Semi(17), Ui.Hex("#1A73D9"), c.R(1124, 734, 370, 28));
                c.HLine(g, Ui.Divider, 1124, 1482, 772);
                Ui.Text(g, Lang.T("Thời gian giao trung bình", "Average Delivery Time"), Ui.Semi(20), Ui.Ink, c.R(1124, 782, 360, 30));
                Ui.Text(g, Lang.T("Trung bình completedAt − pickedUpAt", "Mean of completedAt − pickedUpAt"), Ui.F(17), Ui.Ink, c.R(1124, 812, 370, 28));
                Ui.Wrap(g, Lang.T("với các đơn giao thành công có mốc thời gian hợp lệ. Đã loại ", "for successful deliveries with valid timestamps. Excluded pairs: ") + Labels.Number(r.Number("excludedPairs")) + ".", Ui.F(16), Ui.Gray, c.R(1124, 840, 370, 50));
                Ui.Text(g, Lang.T("Chỉ số không tính được hiển thị N/A.", "Unavailable measures are shown as N/A."), Ui.F(16), Ui.Gray, c.R(1124, 902, 370, 28));
            });
        }

        private void RenderDashboard(Canvas c, Report sales, Report delivery, Report workload)
        {
            ReportHeader(c, true);
            c.Draw(g =>
            {
                Ui.Text(g, Lang.T("Tháng này", "This month") + " · " + Labels.Date(sales.StartDate!.Value) + " – " + Labels.Date(sales.EndDate!.Value), Ui.Semi(21), Ui.Ink, c.R(302, 180, 700, 36));
                ReportFigure? rate = delivery.Find("rate");
                ReportFigure? average = delivery.Find("avgMinutes");

                (string Label, string Value, Color Back, Color Fore)[] cards =
                {
                    (Lang.T("Doanh thu gộp", "Gross Sales"), Labels.Money(sales.Number("gross")), Ui.Hex("#EEF6FE"), Ui.Hex("#1462B8")),
                    (Lang.T("Doanh thu thuần", "Net Sales"), Labels.Money(sales.Number("net")), Ui.Hex("#EEF8EF"), Ui.Hex("#1E7B34")),
                    (Lang.T("Đơn đã giao", "Delivered orders"), Labels.Number(sales.Number("deliveredOrders")), Ui.Hex("#FFF7EA"), Ui.Hex("#B7791F")),
                    (Lang.T("Tỷ lệ giao thành công", "Delivery success rate"), rate?.Available == true ? Labels.Number(rate.Number ?? 0m, 1) + "%" : "N/A", Ui.Hex("#F4F1FC"), Ui.Hex("#5B5A9E"))
                };

                for (int i = 0; i < cards.Length; i++)
                {
                    float x = 300 + i * 305;
                    Ui.Card(g, c.R(x, 228, 290, 140), 16f, cards[i].Back, Ui.Hex("#DCE8F4"));
                    Ui.Text(g, cards[i].Label, Ui.Semi(20), Ui.Ink, c.R(x + 22, 244, 260, 30));
                    Ui.Text(g, cards[i].Value, Ui.Bold(32), cards[i].Fore, c.R(x + 22, 284, 262, 60), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                }

                Ui.Card(g, c.R(300, 392, 1215, 520), 16f);
                Ui.Icon(g, "tab_capacity", c.R(326, 410, 38, 36), Ui.Blue);
                Ui.Text(g, Lang.T("Khối lượng bếp hiện tại", "Current kitchen workload"), Ui.Bold(24), Ui.Navy, c.R(378, 406, 700, 42));
                Ui.Right(g, Lang.T("Thời gian giao TB tháng này: ", "Average delivery time this month: ") + (average?.Available == true ? Labels.Number(average.Number ?? 0m, 1) + Lang.T(" phút", " min") : "N/A"), Ui.F(19), Ui.Gray, c.R(900, 406, 590, 42));

                List<string> groups = workload.Groups().Where(id => hubs.FirstOrDefault(h => h.HubId == id)?.Status != HubStatus.Archived).ToList();

                for (int i = 0; i < groups.Count; i++)
                {
                    string id = groups[i];
                    decimal active = workload.Number("active", id);
                    decimal capacity = workload.Number("capacity", id);
                    decimal ratio = capacity > 0 ? active / capacity : 0m;
                    float y = 466 + i * 74;
                    Hub? hub = hubs.FirstOrDefault(h => h.HubId == id);
                    Ui.Text(g, Labels.HubLabel(hub), Ui.Semi(20), Ui.Ink, c.R(330, y, 400, 34));
                    Ui.Right(g, Labels.Number(active) + " / " + Labels.Number(capacity) + "  (" + Labels.Number(ratio * 100m) + "%)", Ui.F(19), Ui.Ink, c.R(1200, y, 290, 34));
                    Charts.Progress(g, c.R(330, y + 42, 1160, 14), ratio, ratio >= 1m ? Ui.Hex("#D98A1C") : Ui.Hex("#1E88E5"));
                }
            });

            Btn open = c.Add(new Btn { Style = BtnStyle.Primary, Text = Lang.T("Mở báo cáo quản lý", "Open Management Reports"), IconName = "search", IconSize = 26f, FontPx = 20f, IconColor = Color.White }, 1210, 928, 305, 56);
            open.Click += (s, e) => OpenReportsScreen();
        }
    }
}
