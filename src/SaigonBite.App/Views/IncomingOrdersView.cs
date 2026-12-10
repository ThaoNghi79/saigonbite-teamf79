using SaigonBite.Common;
using SaigonBite.Controllers;
using SaigonBite.DataAccess;
using SaigonBite.Domain;
using SaigonBite.Services;
using SaigonBite.Views.Controls;

namespace SaigonBite.Views
{
    public partial class IncomingOrdersView : PortalForm
    {
        private readonly KitchenDecisionController controller;
        private KitchenStaff? staff;
        private List<Order> pending = new List<Order>();
        private List<Order> waiting = new List<Order>();
        private KitchenCounts counts = new KitchenCounts(0, 0, 0);
        private OrderDetails? selected;
        private OrderStatus view = OrderStatus.Pending;
        private string search = string.Empty;
        private int reasonIndex = -1;
        private string otherReason = string.Empty;

        public IncomingOrdersView(string staffId)
        {
            InitializeComponent();
            UserRepository users = new UserRepository();
            controller = new KitchenDecisionController(staffId, new KitchenStaffRepository(), new OrderRepository(),
                new NotificationService(new NotificationLogRepository(), new CustomerNotificationRepository(), users), users);
            LoadPending(null);
        }

        protected override float SideWidth => 268f;
        protected override string SideImage => "side_kitchen.png";
        protected override string SideSubtitle => Lang.T("Nhân viên bếp", "Kitchen Staff");

        protected override IEnumerable<NavItem> NavItems()
        {
            yield return new NavItem("incoming", "nav_incoming", () => Lang.T("Đơn chờ xác nhận", "Incoming Orders"), () => ShowStatus(OrderStatus.Pending));
            yield return new NavItem("history", "nav_history", () => Lang.T("Lịch sử xử lý", "Order History"), OpenHistory);
            yield return new NavItem("items", "nav_items", () => Lang.T("Tình trạng món", "Item Availability"), OpenItems);
        }

        protected override List<BellItem> BellItems()
        {
            return waiting.Take(5)
                .Select(o => new BellItem(Lang.T("Đơn mới ", "New order ") + o.OrderId, Labels.Money(o.TotalAmount), o.PlacedAt))
                .ToList();
        }

        public void ShowPendingOrders(List<Order> orders)
        {
            pending = orders;
            Open(Lang.T("Đơn chờ xác nhận", "Incoming Orders"), "incoming", RenderIncoming);
        }

        public void SelectOrder(string orderId)
        {
            if (!TryGet(() => controller.GetOrderDetails(controller.StaffId, orderId), out OrderDetails? details))
            {
                return;
            }

            if (details == null)
            {
                ShowMessage(Lang.T("Đơn hàng không khả dụng.", "Order not available."));
                LoadPending(null);
                return;
            }

            selected = details;
            ShowOrderDetails(details.Order, details.Items);
        }

        public void ShowOrderDetails(Order order, List<OrderItem> items)
        {
            selected = new OrderDetails(order, items);
            Rebuild();
        }

        public void SubmitDecision(string orderId, Decision decision, string? reason)
        {
            if (!TryGet(() => controller.Decide(controller.StaffId, orderId, decision, reason), out DecisionResult? result) || result == null)
            {
                return;
            }

            ShowResult(result);
        }

        public void ShowMessage(string message)
        {
            Toast.Show(this, message, ToastKind.Warning);
        }

        public void ShowResult(DecisionResult result)
        {
            ToastKind kind = result.Outcome != SaveOutcome.Saved ? ToastKind.Error : result.NoticeSent == false ? ToastKind.Warning : ToastKind.Success;
            reasonIndex = -1;
            otherReason = string.Empty;
            selected = null;
            LoadPending(null);
            Toast.Show(this, result.Message, kind);
        }

        private void ShowStatus(OrderStatus status)
        {
            if (view != status)
            {
                view = status;
                selected = null;
                search = string.Empty;
            }

            LoadPending(null);
        }

        private void LoadPending(string? keepOrderId)
        {
            bool ok = Guard(() =>
            {
                staff = controller.GetStaff(controller.StaffId);
                waiting = controller.GetPendingOrders(controller.StaffId);
                pending = view == OrderStatus.Pending ? waiting : controller.GetOrdersByStatus(controller.StaffId, view);
                counts = controller.GetCounts(controller.StaffId);
            });

            if (!ok)
            {
                return;
            }

            string? targetId = keepOrderId ?? selected?.Order.OrderId;
            Order? target = pending.FirstOrDefault(o => o.OrderId == targetId) ?? pending.FirstOrDefault();
            selected = target == null ? null : new OrderDetails(target, target.GetItems());
            ShowPendingOrders(pending);
        }

        private void OpenDetailsPage(Order order)
        {
            if (!TryGet(() => controller.GetOrderDetails(controller.StaffId, order.OrderId), out OrderDetails? details))
            {
                return;
            }

            if (details == null)
            {
                ShowMessage(Lang.T("Đơn hàng không khả dụng.", "Order not available."));
                LoadPending(null);
                return;
            }

            selected = details;
            Open(Lang.T("Chi tiết đơn chờ xác nhận", "Incoming Order Details"), "incoming", RenderDetailsPage);
        }

        private void OpenHistory()
        {
            List<Order>? history = Guard(() => controller.GetHistory(controller.StaffId));

            if (history != null)
            {
                Open(Lang.T("Lịch sử xử lý", "Order History"), "history", c => RenderHistory(c, history));
            }
        }

        private void OpenItems()
        {
            Open(Lang.T("Tình trạng món", "Item Availability"), "items", c =>
            {
                KitchenHeader(c, Lang.T("Tình trạng món", "Item Availability"), Lang.T("Quản lý món còn/hết tại hub.", "Manage menu item availability at your hub."));
                OutOfScope(c, Lang.T("Quản lý tình trạng món", "Manage menu item availability"), "UC9");
            });
        }

        private void KitchenHeader(Canvas c, string title, string subtitle)
        {
            c.Draw(g =>
            {
                Ui.Picture(g, "c_hdr_kitchen.png", c.R(288, 64, 88, 88));
                Ui.Text(g, title, Ui.Bold(38), Ui.Navy, c.R(390, 64, 500, 50));
                Ui.Text(g, subtitle, Ui.F(21), Ui.Gray, c.R(391, 112, 500, 32), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            });

            UserCluster(c, false, HubChip(staff), 232);
        }

        private ProfileChip HubChip(KitchenStaff? staff)
        {
            ProfileChip chip = new ProfileChip
            {
                IconName = "pin",
                Title = staff == null ? "–" : staff.HubId + " – " + staff.HubName,
                Subtitle = Lang.T("Hub làm việc", "Your hub")
            };
            chip.Click += (s, e) => ShowHubPanel(chip, staff);
            return chip;
        }

        private void ShowHubPanel(Control anchor, KitchenStaff? staff)
        {
            int width = anchor.Width;
            int height = Ui.S(232);
            Canvas panel = new Canvas { Size = new Size(width, height), BackColor = Color.White, Uniform = true };
            (string Icon, string Text, int Count, OrderStatus Status)[] rows =
            {
                ("stat_clock", Lang.T("Chờ xác nhận", "Pending"), counts.Pending, OrderStatus.Pending),
                ("stat_hat", Lang.T("Đang chuẩn bị", "Preparing"), counts.Preparing, OrderStatus.Preparing),
                ("stat_dome", Lang.T("Sẵn sàng", "Ready"), counts.Ready, OrderStatus.Ready)
            };
            panel.Draw(g =>
            {
                Rectangle icon = new Rectangle(Ui.S(18), Ui.S(18), Ui.S(46), Ui.S(46));
                Ui.Dot(g, Ui.Hex("#E3F0FD"), icon);
                Ui.Icon(g, "sec_store", Rectangle.Inflate(icon, -Ui.S(11), -Ui.S(11)), Ui.Blue);
                Ui.Text(g, staff == null ? "–" : staff.HubId + " – " + staff.HubName, Ui.Semi(17), Ui.Ink, new Rectangle(Ui.S(76), Ui.S(16), width - Ui.S(92), Ui.S(26)), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                Ui.Text(g, Lang.T("Hub do Admin phân công", "Assigned by Admin"), Ui.F(14), Ui.Gray, new Rectangle(Ui.S(76), Ui.S(42), width - Ui.S(92), Ui.S(22)), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                Ui.Line(g, Ui.Divider, 0, Ui.S(80), width, Ui.S(80));
            });

            ToolStripDropDown drop = new ToolStripDropDown { Padding = Padding.Empty, BackColor = Color.White };

            for (int i = 0; i < rows.Length; i++)
            {
                (string iconName, string text, int count, OrderStatus status) = rows[i];
                Btn row = new Btn { Style = view == status ? BtnStyle.NavActive : BtnStyle.Nav, Text = text + " (" + count + ")", IconName = iconName, IconSize = 22f, AlignLeft = true, PaddingLeft = 16f, IconGap = 14f, FontPx = 17f, Bold = view == status, Radius = 8f };
                row.Bounds = new Rectangle(Ui.S(8), Ui.S(90) + i * Ui.S(46), width - Ui.S(16), Ui.S(44));
                row.Click += (s, e) =>
                {
                    drop.Close();
                    ShowStatus(status);
                };
                panel.Controls.Add(row);
            }

            ShowPanel(drop, panel, anchor, anchor.Width - width);
        }

        private List<Order> FilteredPending()
        {
            return string.IsNullOrWhiteSpace(search)
                ? pending
                : pending.Where(o => o.OrderId.Contains(search.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
        }

        private void RenderIncoming(Canvas c)
        {
            string heading = view switch
            {
                OrderStatus.Preparing => Lang.T("Đơn đang chuẩn bị", "Preparing Orders"),
                OrderStatus.Ready => Lang.T("Đơn sẵn sàng", "Ready Orders"),
                _ => Lang.T("Đơn chờ xác nhận", "Incoming Orders")
            };
            KitchenHeader(c, heading, view == OrderStatus.Pending
                ? Lang.T("Xem và chấp nhận hoặc từ chối đơn hàng mới của hub.", "Review and confirm or reject incoming orders for your hub.")
                : Lang.T("Đang xem các đơn ", "Viewing ") + Labels.Status(view).ToLowerInvariant() + Lang.T(" của hub (chỉ xem).", " orders of your hub (view only)."));

            (float X, float W, string Icon, string Text, int Count, OrderStatus Status)[] stats =
            {
                (282, 404, "stat_clock", Lang.T("Đơn chờ xác nhận", "Pending Orders"), counts.Pending, OrderStatus.Pending),
                (702, 400, "stat_hat", Lang.T("Đang chuẩn bị", "Preparing"), counts.Preparing, OrderStatus.Preparing),
                (1118, 400, "stat_dome", Lang.T("Sẵn sàng", "Ready"), counts.Ready, OrderStatus.Ready)
            };

            foreach ((float x, float w, string icon, string text, int count, OrderStatus status) in stats)
            {
                Canvas hit = c.Add(new Canvas { Cursor = Cursors.Hand }, x, 180, w, 72);
                hit.Click += (s, e) => ShowStatus(status);
            }

            c.Draw(g =>
            {
                foreach ((float x, float w, string icon, string text, int count, OrderStatus status) in stats)
                {
                    bool active = status == view;
                    Rectangle card = c.R(x, 180, w, 72);
                    Ui.Card(g, card, 14f, active ? Ui.Hex("#DCEBFB") : Color.White, active ? Ui.Hex("#9CC4EE") : Ui.Hex("#DFE8F2"), !active);

                    if (active)
                    {
                        Ui.Fill(g, new Rectangle(card.X + Ui.S(14), card.Bottom - Ui.S(5), card.Width - Ui.S(28), Ui.S(4)), 2f, Ui.Blue);
                    }

                    Ui.Fill(g, c.R(x + 22, 192, 48, 48), 12f, active ? Color.White : Ui.Hex("#EEF4FB"));
                    Ui.Icon(g, icon, c.R(x + 32, 202, 28, 28), active ? Ui.Blue : Ui.Hex("#5B6B82"));
                    Ui.Text(g, text, active ? Ui.Semi(19) : Ui.F(19), Ui.Ink, c.R(x + 86, 180, w - 170, 72));
                    Ui.Right(g, count.ToString(), Ui.Bold(30), Ui.Navy, c.R(x + w - 96, 180, 70, 72));
                }

                Ui.Card(g, c.R(282, 284, 540, 662), 18f);
                Ui.Card(g, c.R(838, 284, 680, 662), 18f);
            });

            Input searchBox = c.Add(new Input("search", fontPx: 17f) { Placeholder = Lang.T("Tìm theo mã đơn...", "Search by Order ID..."), Text = search }, 300, 300, 506, 50);

            Table<Order> cards = c.Add(new Table<Order>
            {
                ShowHeader = false,
                RowHeight = 112f,
                RowGap = 4f,
                CardRows = true,
                SelectionBox = true,
                EmptyText = view == OrderStatus.Pending ? Lang.T("Không có đơn chờ xác nhận.", "No Pending orders.") : Lang.T("Không có đơn ở trạng thái này.", "No orders with this status.")
            }, 298, 372, 508, 506);
            cards.Columns.Add(new Column<Order>("", 508, (g, r, o) =>
            {
                int photo = Math.Min(Ui.S(80), r.Height - Ui.S(28));
                Ui.Photo(g, Ui.Img(Labels.OrderImage(o)), new Rectangle(r.X + Ui.S(16), r.Y + (r.Height - photo) / 2, photo, photo), 12f);
                int left = r.X + Ui.S(16) + photo + Ui.S(16);
                int right = r.Right - Ui.S(18);
                string status = Labels.Status(o.Status);
                int badge = Ui.BadgeWidth(status, 34f, 15f, true);
                Ui.Text(g, o.OrderId, Ui.Bold(22), Ui.Hex("#1453B8"), new Rectangle(left, r.Y + Ui.S(20), right - left - Ui.S(130), Ui.S(32)));
                Ui.Right(g, Labels.Money(o.TotalAmount), Ui.Semi(19), Ui.Ink, new Rectangle(right - Ui.S(160), r.Y + Ui.S(20), Ui.S(160), Ui.S(32)));
                Ui.Text(g, Labels.DateTimeText(o.PlacedAt), Ui.F(16), Ui.Gray, new Rectangle(left, r.Y + Ui.S(60), right - left - badge - Ui.S(10), Ui.S(30)));
                Ui.Badge(g, status, Labels.StatusColors(o.Status), right - badge, r.Y + Ui.S(75), 34f, 15f, Labels.StatusIcon(o.Status));
            }));
            Canvas footer = c.Add(new Canvas { Origin = new PointF(284, 884) }, 284, 884, 528, 56);

            void ApplyFilter()
            {
                List<Order> rows = FilteredPending();
                int index = selected == null ? -1 : rows.FindIndex(o => o.OrderId == selected.Order.OrderId);
                cards.SetRows(rows, index);
                footer.Reset();
                footer.Draw(g => Ui.Text(g, Lang.T("Hiển thị ", "Showing ") + (rows.Count == 0 ? 0 : 1) + " – " + rows.Count + Lang.T(" trong ", " of ") + rows.Count + Lang.T(" đơn", " orders"), Ui.F(19), Ui.Gray, footer.R(300, 894, 480, 40)));
            }

            searchBox.TextChanged += (s, e) =>
            {
                search = searchBox.Text;
                ApplyFilter();
            };
            ApplyFilter();
            cards.RowClick += o =>
            {
                if (o.IsPending())
                {
                    SelectOrder(o.OrderId);
                    return;
                }

                selected = new OrderDetails(o, o.GetItems());
                Rebuild();
            };
            cards.RowDoubleClick += o =>
            {
                if (o.IsPending())
                {
                    OpenDetailsPage(o);
                }
            };

            if (selected == null)
            {
                c.Draw(g =>
                {
                    Ui.Icon(g, "sec_clipboard", c.R(1128, 520, 100, 110), Ui.Hex("#9DB4CF"));
                    Ui.Center(g, view == OrderStatus.Pending ? Lang.T("Không có đơn nào đang chờ xác nhận.", "There are no Pending orders right now.") : Lang.T("Chọn một đơn để xem chi tiết.", "Select an order to view its details."), Ui.F(21), Ui.Gray, c.R(838, 650, 680, 40));
                });
                Btn refresh = c.Add(new Btn { Style = BtnStyle.Outline, Text = Lang.T("Làm mới", "Refresh"), IconName = "refresh", IconSize = 24f }, 1098, 712, 160, 52);
                refresh.Click += (s, e) => LoadPending(null);
                return;
            }

            Order order = selected.Order;
            c.Draw(g =>
            {
                Ui.Icon(g, "sec_clipboard", c.R(858, 302, 36, 40), Ui.Blue);
                Ui.Text(g, Lang.T("Chi tiết đơn hàng", "Order Details"), Ui.Bold(25), Ui.Navy, c.R(912, 300, 400, 42));
                c.HLine(g, Ui.Divider, 852, 1504, 352);
                InfoRow(g, c, "payment", 864, 368, Lang.T("Mã đơn:", "Order ID:"), order.OrderId, true, 105);
                InfoRow(g, c, "cal_small", 864, 408, Lang.T("Ngày đặt:", "Placed date:"), Labels.DateTimeText(order.PlacedAt), false, 107);
                InfoRow(g, c, "user", 864, 444, Lang.T("Khách hàng:", "Customer:"), order.CustomerId, false, 107);
                c.VLine(g, Ui.Divider, 1198, 372, 484);
                Ui.Icon(g, "pin", c.R(1230, 370, 28, 28), Ui.Hex("#4B5A72"));
                Ui.Text(g, Lang.T("Địa chỉ giao:", "Delivery address:"), Ui.F(18), Ui.Ink, c.R(1273, 366, 240, 28));
                Ui.Wrap(g, order.DeliveryAddress, Ui.F(18), Ui.Ink, c.R(1273, 394, 240, 52));
                Ui.Icon(g, "payment", c.R(1230, 456, 30, 30), Ui.Hex("#4B5A72"));
                Ui.Text(g, Lang.T("Thanh toán:  ", "Payment method:  ") + Labels.PaymentMethod(order.Payment?.Method), Ui.F(18), Ui.Ink, c.R(1273, 454, 240, 32), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                Ui.Icon(g, "sec_items", c.R(862, 518, 28, 32), Ui.Blue);
                Ui.Text(g, Lang.T("Món trong đơn", "Order Items"), Ui.Bold(21), Ui.Navy, c.R(904, 514, 400, 38));
                ItemsHeader(g, c, 852, 563, 652, 38, 866, 1150, 1282, 1487);
                Ui.Fill(g, c.R(852, 735, 652, 52), 8f, Ui.Hex("#E7F1FB"));
                Ui.Right(g, Lang.T("Tổng tiền:", "Total Amount:"), Ui.F(20), Ui.Ink, c.R(1050, 735, 222, 52));
                Ui.Right(g, Labels.Money(order.TotalAmount), Ui.Bold(23), Ui.Hex("#1453B8"), c.R(1290, 735, 197, 52));
                c.HLine(g, Ui.Divider, 852, 1504, 838);
            });

            ItemsTable(c, selected.Items, 852, 601, 652, 134, 1150, 1282, 1487);

            if (!order.IsPending())
            {
                c.Draw(g =>
                {
                    Ui.Fill(g, c.R(870, 860, 616, 66), 12f, Ui.Hex("#F3F8FE"), Ui.Hex("#D6E6F6"), 1f);
                    int badge = Ui.Badge(g, Labels.Status(order.Status), Labels.StatusColors(order.Status), c.X(890), c.Y(893), 38f, 16f, Labels.StatusIcon(order.Status));
                    Ui.Text(g, Labels.StatusNote(order.Status), Ui.F(17), Ui.Gray, new Rectangle(c.X(890) + badge + Ui.S(16), c.Y(860), c.X(1470) - c.X(890) - badge - Ui.S(16), c.Y(926) - c.Y(860)));
                });
                return;
            }

            Btn accept = c.Add(new Btn { Style = BtnStyle.Success, Text = Lang.T("Chấp nhận đơn", "Accept Order"), IconName = "check", IconSize = 26f, FontPx = 21f, Radius = 8f, IconColor = Color.White }, 890, 865, 277, 58);
            Btn reject = c.Add(new Btn { Style = BtnStyle.Danger, Text = Lang.T("Từ chối đơn", "Reject Order"), IconName = "xcircle", IconSize = 26f, FontPx = 21f, Radius = 8f }, 1195, 865, 288, 58);
            accept.Click += (s, e) => SubmitDecision(order.OrderId, Decision.Accepted, null);
            reject.Click += (s, e) => OpenDetailsPage(order);
        }

        private void RenderDetailsPage(Canvas c)
        {
            OrderDetails details = selected!;
            Order order = details.Order;
            Header(c, Lang.T("Chi tiết đơn chờ xác nhận", "Incoming Order Details"), Lang.T("Kiểm tra thông tin đơn hàng và quyết định chấp nhận hoặc từ chối.", "Review the order information and decide to accept or reject."), null, () => LoadPending(order.OrderId), -1);

            UserCluster(c, false, HubChip(staff), 232);

            c.Draw(g =>
            {
                Ui.Card(g, c.R(299, 180, 1216, 162), 16f);
                Ui.Photo(g, Ui.Img(Labels.OrderImage(order)), c.R(320, 205, 128, 112), 14f);
                Ui.Text(g, Lang.T("Đơn #", "Order #") + order.OrderId, Ui.Bold(30), Ui.Navy, c.R(470, 200, 300, 46));
                int badgeX = c.X(470) + Ui.Width(Lang.T("Đơn #", "Order #") + order.OrderId, Ui.Bold(30)) + Ui.S(28);
                Ui.Badge(g, Labels.Status(order.Status), Labels.StatusColors(order.Status), badgeX, c.Y(224), 40f, 19f, "st_pending");
                Ui.Text(g, Lang.T("Ngày đặt:  ", "Placed date:  ") + Labels.DateTimeText(order.PlacedAt), Ui.F(20), Ui.Ink, c.R(470, 260, 360, 36));
                c.VLine(g, Ui.Divider, 833, 205, 318);
                InfoRow(g, c, "building", 882, 204, "Hub:", Labels.HubLabel(order.Hub), false, 50);
                InfoRow(g, c, "user", 882, 254, Lang.T("Khách hàng:", "Customer:"), order.CustomerId, false, 112);
                c.VLine(g, Ui.Divider, 1180, 205, 318);
                Ui.Icon(g, "pin", c.R(1226, 200, 30, 30), Ui.Hex("#4B5A72"));
                Ui.Text(g, Lang.T("Địa chỉ giao:", "Delivery address:"), Ui.F(18), Ui.Ink, c.R(1273, 198, 240, 28));
                Ui.Wrap(g, order.DeliveryAddress, Ui.F(18), Ui.Ink, c.R(1273, 226, 236, 56));
                Ui.Icon(g, "payment", c.R(1226, 290, 32, 32), Ui.Hex("#4B5A72"));
                Ui.Text(g, Lang.T("Thanh toán:  ", "Payment method:  ") + Labels.PaymentMethod(order.Payment?.Method), Ui.F(18), Ui.Ink, c.R(1273, 290, 240, 32), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

                Ui.Card(g, c.R(299, 363, 742, 340), 16f);
                Ui.Icon(g, "sec_items", c.R(328, 380, 30, 36), Ui.Blue);
                Ui.Text(g, Lang.T("Món trong đơn", "Order Items"), Ui.Bold(25), Ui.Navy, c.R(376, 376, 400, 44));
                ItemsHeader(g, c, 312, 432, 716, 38, 330, 630, 790, 1007);
                Ui.Fill(g, c.R(312, 627, 716, 60), 10f, Ui.Hex("#E7F1FB"));
                Ui.Right(g, Lang.T("Tổng tiền:", "Total Amount:"), Ui.F(21), Ui.Ink, c.R(560, 627, 192, 60));
                Ui.Right(g, Labels.Money(order.TotalAmount), Ui.Bold(25), Ui.Hex("#1453B8"), c.R(780, 627, 227, 60));

                Ui.Card(g, c.R(1062, 363, 453, 340), 16f);
                Ui.Icon(g, "sec_notes", c.R(1088, 380, 34, 38), Ui.Blue);
                Ui.Text(g, Lang.T("Ghi chú đơn hàng", "Order Notes"), Ui.Bold(25), Ui.Navy, c.R(1135, 376, 360, 44));
                c.HLine(g, Ui.Divider, 1086, 1490, 430);
                Ui.Icon(g, "chat", c.R(1092, 450, 36, 36), Ui.Hex("#4B5A72"));
                Ui.Text(g, Lang.T("Ghi chú của khách:", "Note from customer:"), Ui.F(19), Ui.Ink, c.R(1148, 450, 330, 32));
                Ui.Fill(g, c.R(1148, 483, 338, 54), 10f, Ui.Hex("#E8F1FB"));
                Ui.Text(g, string.IsNullOrWhiteSpace(order.Note) ? Lang.T("Không có ghi chú.", "No note.") : order.Note, Ui.F(19, FontStyle.Italic), Ui.Ink, c.R(1166, 483, 310, 54), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

                Ui.Fill(g, c.R(299, 733, 1216, 150), 14f, Ui.Hex("#FDF0F2"), Ui.Hex("#F6D5DA"), 1.2f);
                Ui.Icon(g, "xcircle", c.R(328, 742, 38, 38), Ui.Red);
                Ui.Text(g, Lang.T("Từ chối đơn – Lý do", "Reject Order – Reason"), Ui.Bold(24), Ui.Navy, c.R(380, 740, 600, 40));
            });

            ItemsTable(c, details.Items, 312, 470, 716, 156, 630, 790, 1007);

            Select reason = c.Add(new Select { Placeholder = Lang.T("Chọn lý do...", "Select a reason..."), FontPx = 20f }, 330, 792, 438, 54);
            reason.SetItems(Reasons(), reasonIndex);
            reason.SelectedIndexChanged += (s, e) => reasonIndex = reason.SelectedIndex;
            Input other = c.Add(new Input(null, false, true, 200, 19f) { Placeholder = Lang.T("Lý do khác (nếu có)...", "Other reason (if any)..."), Text = otherReason }, 799, 775, 688, 95);
            other.TextChanged += (s, e) => otherReason = other.Text;

            Btn cancel = c.Add(new Btn { Style = BtnStyle.Outline, Text = Lang.T("Hủy", "Cancel"), FontPx = 21f, Radius = 8f }, 833, 910, 138, 58);
            Btn reject = c.Add(new Btn { Style = BtnStyle.Danger, Text = Lang.T("Từ chối đơn", "Reject Order"), IconName = "xcircle", IconSize = 30f, FontPx = 21f, Radius = 8f }, 996, 910, 242, 58);
            Btn accept = c.Add(new Btn { Style = BtnStyle.Success, Text = Lang.T("Chấp nhận đơn", "Accept Order"), IconName = "check", IconSize = 26f, FontPx = 21f, Radius = 8f, IconColor = Color.White }, 1262, 910, 246, 58);
            cancel.Click += (s, e) =>
            {
                reasonIndex = -1;
                otherReason = string.Empty;
                LoadPending(order.OrderId);
            };
            reject.Click += (s, e) =>
            {
                string? text = ComposeReason();
                Dialogs.Confirm(this, Lang.T("Từ chối đơn " + order.OrderId + "?", "Reject order " + order.OrderId + "?"),
                    Lang.T("Đơn sẽ chuyển sang Bị từ chối và khách hàng sẽ được thông báo.", "The order will become Rejected and the customer will be notified.")
                        + Environment.NewLine + Lang.T("Lý do: ", "Reason: ") + (text ?? Lang.T("không có", "none")),
                    Lang.T("Từ chối", "Reject"), BtnStyle.Danger, "xcircle", Ui.Red, () => SubmitDecision(order.OrderId, Decision.Rejected, text));
            };
            accept.Click += (s, e) => SubmitDecision(order.OrderId, Decision.Accepted, null);
        }

        private void RenderHistory(Canvas c, List<Order> history)
        {
            KitchenHeader(c, Lang.T("Lịch sử xử lý", "Order History"), Lang.T("Các đơn hàng đã được bếp của hub chấp nhận hoặc từ chối.", "Orders accepted or rejected by your hub's kitchen."));
            c.Draw(g => Ui.Card(g, c.R(282, 184, 1236, 760), 18f));

            Table<Order> table = c.Add(new Table<Order> { HeaderHeight = 58f, RowHeight = 72f, EmptyText = Lang.T("Chưa có quyết định nào.", "No decisions yet.") }, 282, 184, 1236, 760);
            table.Columns.Add(new Column<Order>(Lang.T("Mã đơn", "Order ID"), 150, (g, r, o) => Grid.Cell(g, r, o.OrderId, Ui.Bold(20), Ui.Hex("#1453B8"), HorizontalAlignment.Left, 24)));
            table.Columns.Add(new Column<Order>(Lang.T("Ngày đặt", "Placed"), 190, (g, r, o) => Grid.Cell(g, r, Labels.DateTimeText(o.PlacedAt), Ui.F(18), Ui.Ink)));
            table.Columns.Add(new Column<Order>(Lang.T("Quyết định", "Decision"), 190, (g, r, o) =>
            {
                bool accepted = o.Decision?.Decision == Decision.Accepted;
                Ui.Badge(g, accepted ? Lang.T("Chấp nhận", "Accepted") : Lang.T("Từ chối", "Rejected"),
                    accepted ? Labels.StatusColors(OrderStatus.Preparing) : Labels.StatusColors(OrderStatus.Rejected), r.X + Ui.S(14), r.Y + r.Height / 2, 38f, 17f, accepted ? "st_delivered" : "st_rejected");
            }));
            table.Columns.Add(new Column<Order>(Lang.T("Thời điểm", "Decided at"), 180, (g, r, o) => Grid.Cell(g, r, o.Decision == null ? "–" : Labels.DateTimeText(o.Decision.DecidedAt), Ui.F(18), Ui.Ink)));
            table.Columns.Add(new Column<Order>(Lang.T("Nhân viên", "Staff"), 120, (g, r, o) => Grid.Cell(g, r, o.Decision?.StaffId ?? "–", Ui.F(18), Ui.Ink)));
            table.Columns.Add(new Column<Order>(Lang.T("Lý do", "Reason"), 230, (g, r, o) => Grid.Cell(g, r, o.Decision?.Reason ?? "–", Ui.F(18), Ui.Ink)));
            table.Columns.Add(new Column<Order>(Lang.T("Trạng thái hiện tại", "Current status"), 176, (g, r, o) =>
                Ui.Badge(g, Labels.Status(o.Status), Labels.StatusColors(o.Status), r.X + Ui.S(10), r.Y + r.Height / 2, 38f, 16f, Labels.StatusIcon(o.Status))));
            table.SetRows(history);
        }

        private static void InfoRow(Graphics g, Canvas c, string icon, float x, float y, string label, string value, bool highlight, float valueOffset)
        {
            Ui.Icon(g, icon, c.R(x - 2, y + 4, 26, 26), Ui.Hex("#4B5A72"));
            Ui.Text(g, label, Ui.F(18), Ui.Ink, c.R(x + 36, y, valueOffset + 20, 34));
            Ui.Text(g, value, highlight ? Ui.Semi(20) : Ui.F(19), highlight ? Ui.Hex("#1453B8") : Ui.Ink, c.R(x + 36 + valueOffset, y, 260, 34), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }

        private static void ItemsHeader(Graphics g, Canvas c, float x, float y, float w, float h, float itemX, float qtyX, float priceX, float amountRight)
        {
            Ui.Fill(g, c.R(x, y, w, h), 6f, Ui.Hex("#EAF3FD"));
            Ui.Text(g, Lang.T("Món", "Item"), Ui.F(18), Ui.Ink, c.R(itemX, y, 200, h));
            Ui.Center(g, Lang.T("Số lượng", "Quantity"), Ui.F(18), Ui.Ink, c.R(qtyX - 60, y, 120, h));
            Ui.Center(g, Lang.T("Đơn giá", "Unit Price"), Ui.F(18), Ui.Ink, c.R(priceX - 75, y, 150, h));
            Ui.Right(g, Lang.T("Thành tiền", "Amount"), Ui.F(18), Ui.Ink, c.R(amountRight - 160, y, 160, h));
        }

        private static void ItemsTable(Canvas c, List<OrderItem> items, float x, float y, float w, float h, float qtyX, float priceX, float amountRight)
        {
            float rowHeight = items.Count <= 2 ? Math.Min(76f, h / 2f) : h / items.Count;
            Table<OrderItem> table = c.Add(new Table<OrderItem> { ShowHeader = false, RowHeight = rowHeight, HoverHighlight = false, LinePadding = 14f }, x, y, w, h);
            float nameWidth = qtyX - 60 - x;
            float qtyWidth = 120;
            float priceWidth = priceX + 75 - (qtyX + 60);
            float amountWidth = w - nameWidth - qtyWidth - priceWidth;
            table.Columns.Add(new Column<OrderItem>("", nameWidth, (g, r, i) =>
            {
                int size = (int)Math.Min(r.Height - Ui.S(10), Ui.S(62));
                Ui.Photo(g, Ui.Img(Labels.FoodImage(i.ItemName)), new Rectangle(r.X + Ui.S(14), r.Y + (r.Height - size) / 2, (int)(size * 1.1f), size), 10f);
                Ui.Text(g, i.ItemName, Ui.F(19), Ui.Ink, new Rectangle(r.X + Ui.S(14) + (int)(size * 1.1f) + Ui.S(16), r.Y, r.Width, r.Height), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            }));
            table.Columns.Add(new Column<OrderItem>("", qtyWidth, (g, r, i) => Grid.Cell(g, r, i.Quantity.ToString(), Ui.F(19), Ui.Ink, HorizontalAlignment.Center)));
            table.Columns.Add(new Column<OrderItem>("", priceWidth, (g, r, i) => Grid.Cell(g, r, Labels.Money(i.UnitPrice), Ui.F(19), Ui.Ink, HorizontalAlignment.Center, 4)));
            table.Columns.Add(new Column<OrderItem>("", amountWidth, (g, r, i) => Grid.Cell(g, r, Labels.Money(i.GetSubtotal()), Ui.F(19), Ui.Ink, HorizontalAlignment.Right, 17)));
            table.SetRows(items);
        }

        private static List<string> Reasons()
        {
            return new List<string>
            {
                Lang.T("Hết nguyên liệu", "Out of ingredients"),
                Lang.T("Bếp đang quá tải", "Kitchen overloaded"),
                Lang.T("Món tạm ngưng phục vụ", "Item temporarily unavailable"),
                Lang.T("Ngoài giờ phục vụ", "Outside service hours"),
                Lang.T("Lý do khác", "Other reason")
            };
        }

        private string? ComposeReason()
        {
            List<string> reasons = Reasons();
            string? chosen = reasonIndex >= 0 && reasonIndex < reasons.Count - 1 ? reasons[reasonIndex] : null;
            string extra = otherReason.Trim();

            if (chosen != null && extra.Length > 0)
            {
                return chosen + ": " + extra;
            }

            return chosen ?? (extra.Length > 0 ? extra : null);
        }
    }
}
