using SaigonBite.Common;
using SaigonBite.Controllers;
using SaigonBite.DataAccess;
using SaigonBite.Domain;
using SaigonBite.Views.Controls;

namespace SaigonBite.Views
{
    public partial class MyOrdersView : PortalForm
    {
        private const int PageSize = 5;

        private readonly TrackOrderController controller;
        private List<Order> orders = new List<Order>();
        private string search = string.Empty;
        private int statusFilter;
        private DateTime? fromDate;
        private DateTime? toDate;
        private int pageIndex;
        private Order? current;
        private string trackInput = string.Empty;

        public MyOrdersView(string customerId)
        {
            InitializeComponent();
            controller = new TrackOrderController(customerId, new OrderRepository(), new UserRepository(), new CustomerNotificationRepository());
            OpenOrderList();
        }

        protected override string SideSubtitle => "Online Food Delivery Hub Platform";

        protected override IEnumerable<NavItem> NavItems()
        {
            yield return new NavItem("orders", "nav_orders", () => Lang.T("Đơn hàng của tôi", "My Orders"), OpenOrderList);
            yield return new NavItem("track", "nav_track", () => Lang.T("Theo dõi đơn hàng", "Track an Order"), OpenTrack);
            yield return new NavItem("profile", "nav_profile", () => Lang.T("Hồ sơ của tôi", "My Profile"), OpenProfile);
        }

        protected override List<BellItem> BellItems()
        {
            CustomerNotifications data = controller.GetNotifications(controller.CustomerId);
            List<BellItem> items = data.Notices
                .Select(n => new BellItem(Lang.T("Đơn " + n.OrderId + " bị từ chối", "Order " + n.OrderId + " was rejected"),
                    string.IsNullOrEmpty(n.Reason) ? Lang.T("Không có lý do", "No reason given") : n.Reason!, n.CreatedAt))
                .ToList();
            items.AddRange(data.Changes
                .Where(c => c.Status != OrderStatus.Rejected)
                .Take(5 - Math.Min(items.Count, 4))
                .Select(c => new BellItem(Lang.T("Đơn ", "Order ") + c.OrderId + ": " + Labels.Status(c.Status), Labels.StatusNote(c.Status), c.ChangedAt)));
            return items;
        }

        public void ShowOrders(List<Order> orderList)
        {
            orders = orderList;

            if (!fromDate.HasValue && orders.Count > 0)
            {
                fromDate = orders.Min(o => o.PlacedAt).Date;
                toDate = DateTime.Today > orders.Max(o => o.PlacedAt).Date ? DateTime.Today : orders.Max(o => o.PlacedAt).Date;
            }

            Open(Lang.T("Đơn hàng của tôi", "My Orders"), "orders", RenderOrders);
        }

        public void ShowNoOrders()
        {
            orders = new List<Order>();
            Open(Lang.T("Đơn hàng của tôi", "My Orders"), "orders", RenderOrders);
        }

        public void SelectOrder(string orderId)
        {
            if (!TryGet(() => controller.GetOrderDetails(controller.CustomerId, orderId), out Order? order))
            {
                return;
            }

            if (order == null)
            {
                ShowMessage(Lang.T("Không tìm thấy đơn hàng hoặc đơn hàng không khả dụng.", "The order is not available."));
                return;
            }

            ShowOrderDetails(order);
        }

        public void ShowOrderDetails(Order order)
        {
            current = order;
            Open(Lang.T("Chi tiết theo dõi đơn hàng", "Order Tracking Details"), "track", RenderDetails);
        }

        public void ShowMessage(string message)
        {
            Toast.Show(this, message, ToastKind.Warning);
        }

        public void ShowSignInRequest()
        {
            Dialogs.Message(this, Lang.T("Cần đăng nhập lại", "Sign in required"), Lang.T("Vui lòng đăng nhập lại để tiếp tục.", "Please sign in again to continue."), true, SignOut);
        }

        private void OpenOrderList()
        {
            List<Order>? list = Guard(() => controller.ListOrders(controller.CustomerId));

            if (list == null)
            {
                return;
            }

            if (list.Count == 0)
            {
                ShowNoOrders();
            }
            else
            {
                ShowOrders(list);
            }
        }

        private void OpenTrack()
        {
            if (orders.Count == 0)
            {
                orders = Guard(() => controller.ListOrders(controller.CustomerId)) ?? new List<Order>();
            }

            Open(Lang.T("Theo dõi đơn hàng", "Track an Order"), "track", RenderTrack);
        }

        private void OpenProfile()
        {
            Customer? profile = Guard(() => controller.GetProfile(controller.CustomerId));

            if (profile != null)
            {
                Open(Lang.T("Hồ sơ của tôi", "My Profile"), "profile", c => RenderProfile(c, profile));
            }
        }

        private List<Order> Filtered()
        {
            IEnumerable<Order> query = orders;

            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(o => o.OrderId.Contains(search.Trim(), StringComparison.OrdinalIgnoreCase));
            }

            if (statusFilter > 0)
            {
                OrderStatus status = (OrderStatus)(statusFilter - 1);
                query = query.Where(o => o.Status == status);
            }

            if (fromDate.HasValue && toDate.HasValue)
            {
                query = query.Where(o => o.PlacedAt.Date >= fromDate.Value && o.PlacedAt.Date <= toDate.Value);
            }

            return query.ToList();
        }

        private void RenderOrders(Canvas c)
        {
            Header(c, Lang.T("Đơn hàng của tôi", "My Orders"), Lang.T("Xem và theo dõi các đơn hàng của bạn tại SaigonBite.", "View and track your orders from SaigonBite."), "c_hdr_orders.png", null);
            c.Draw(g =>
            {
                Ui.Text(g, Lang.T("Trạng thái:", "Status:"), Ui.Semi(20), Ui.Ink, c.R(818, 220, 112, 55), TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
            });
            UserCluster(c);

            Input searchBox = c.Add(new Input("search") { Placeholder = Lang.T("Tìm theo mã đơn hàng...", "Search by Order ID..."), Text = search }, 320, 220, 463, 55);
            searchBox.TextChanged += (s, e) =>
            {
                search = searchBox.Text;
                pageIndex = 0;
                RefreshTable();
            };

            Select status = c.Add(new Select(), 936, 220, 198, 55);
            List<string> statusItems = new List<string> { Lang.T("Tất cả", "All") };
            statusItems.AddRange(Enum.GetValues<OrderStatus>().Select(Labels.Status));
            status.SetItems(statusItems, statusFilter);
            status.SelectedIndexChanged += (s, e) =>
            {
                statusFilter = status.SelectedIndex;
                pageIndex = 0;
                RefreshTable();
            };

            DateRangeBox range = c.Add(new DateRangeBox(), 1172, 220, 333, 55);
            range.SetRange(fromDate, toDate);
            range.RangeChanged += (s, e) =>
            {
                fromDate = range.From;
                toDate = range.To;
                pageIndex = 0;
                RefreshTable();
            };

            c.Draw(g => Ui.Card(g, c.R(315, 315, 1196, 585), 18f));

            Table<Order> table = c.Add(new Table<Order>
            {
                HeaderHeight = 62f,
                RowHeight = 84.5f,
                HeaderRadius = 18f,
                EmptyText = orders.Count == 0 ? Lang.T("Bạn chưa có đơn hàng nào.", "No orders yet.") : Lang.T("Không có đơn hàng phù hợp.", "No matching orders.")
            }, 315, 315, 1196, 485);

            table.Columns.Add(new Column<Order>(Lang.T("Mã đơn", "Order ID"), 230, (g, r, o) =>
            {
                Ui.Photo(g, Ui.Img(Labels.OrderImage(o)), new Rectangle(r.X + Ui.S(25), r.Y + Ui.S(12), Ui.S(80), Ui.S(62)), 10f);
                Ui.Text(g, o.OrderId, Ui.Bold(22), Ui.Hex("#1453B8"), new Rectangle(r.X + Ui.S(128), r.Y, r.Width, r.Height));
            }, HorizontalAlignment.Right));
            table.Columns.Add(new Column<Order>(Lang.T("Ngày đặt", "Placed Date"), 200, (g, r, o) => Grid.Cell(g, r, Labels.DateTimeText(o.PlacedAt), Ui.F(19), Ui.Ink, HorizontalAlignment.Left, 23)));
            table.Columns.Add(new Column<Order>("Hub", 160, (g, r, o) => Grid.Cell(g, r, Labels.HubLabel(o.Hub), Ui.F(19), Ui.Ink, HorizontalAlignment.Left, 23)));
            table.Columns.Add(new Column<Order>(Lang.T("Tổng tiền", "Total Amount"), 185, (g, r, o) => Grid.Cell(g, r, Labels.Money(o.TotalAmount), Ui.F(19), Ui.Ink, HorizontalAlignment.Right, 20), HorizontalAlignment.Right));
            table.Columns.Add(new Column<Order>(Lang.T("Trạng thái", "Current Status"), 220, (g, r, o) =>
            {
                BadgeColors colors = Labels.StatusColors(o.Status);
                Ui.Badge(g, Labels.Status(o.Status), colors, r.X + Ui.S(30), r.Y + r.Height / 2, 44f, 19f, Labels.StatusIcon(o.Status), false, 160f);
            }, HorizontalAlignment.Center));
            table.Columns.Add(new Column<Order>(Lang.T("Thao tác", "Action"), 201, (g, r, o) =>
            {
                Rectangle button = new Rectangle(r.X + Ui.S(22), r.Y + r.Height / 2 - Ui.S(24), Ui.S(160), Ui.S(48));
                Ui.Fill(g, button, 8f, Color.White, Ui.Hex("#8DBBEA"), 1.4f);
                Ui.Text(g, Lang.T("Xem chi tiết", "View Details"), Ui.Semi(19), Ui.Hex("#1462B8"), new Rectangle(button.X + Ui.S(16), button.Y, button.Width, button.Height));
                Ui.Chevron(g, new Rectangle(button.Right - Ui.S(30), button.Y + Ui.S(16), Ui.S(16), Ui.S(16)), Ui.Hex("#1462B8"), 2f, false);
            }, HorizontalAlignment.Center) { Clickable = true });

            table.CellClick += (o, col) => SelectOrder(o.OrderId);
            table.RowDoubleClick += o => SelectOrder(o.OrderId);

            Canvas footer = c.Add(new Canvas { Origin = new PointF(315, 800) }, 315, 800, 1196, 100);

            void RefreshTableImpl()
            {
                List<Order> filtered = Filtered();
                int pages = Math.Max(1, (int)Math.Ceiling(filtered.Count / (double)PageSize));
                pageIndex = Math.Min(pageIndex, pages - 1);
                table.SetRows(filtered.Skip(pageIndex * PageSize).Take(PageSize).ToList());
                footer.Reset();
                int first = filtered.Count == 0 ? 0 : pageIndex * PageSize + 1;
                int last = Math.Min(filtered.Count, (pageIndex + 1) * PageSize);
                footer.Draw(g => Ui.Text(g, Lang.T("Hiển thị " + first + " – " + last + " trong " + filtered.Count + " đơn hàng", "Showing " + first + " – " + last + " of " + filtered.Count + " orders"), Ui.F(19), Ui.Gray, footer.R(338, 830, 600, 54)));
                Pager(footer, pages, 1494, 832);
            }

            refreshTable = RefreshTableImpl;
            RefreshTableImpl();
        }

        private Action? refreshTable;

        private void RefreshTable()
        {
            refreshTable?.Invoke();
        }

        private void Pager(Canvas footer, int pages, float right, float y)
        {
            (Glyph Glyph, int Target)[] buttons =
            {
                (Glyph.First, 0),
                (Glyph.ChevronLeft, Math.Max(0, pageIndex - 1))
            };

            int start = Math.Max(0, Math.Min(pageIndex - 1, pages - 3));
            int numbers = Math.Min(pages, start + 3) - start;
            float left = right - (4 + numbers) * 50 - (3 + numbers) * 6;

            foreach ((Glyph glyph, int target) in buttons)
            {
                Btn b = footer.Add(new Btn { Style = BtnStyle.Page, Glyph = glyph, Radius = 8f, Enabled = pageIndex > 0 }, left, y, 46, 46);
                b.Click += (s, e) => { pageIndex = target; RefreshTable(); };
                left += 56;
            }

            for (int p = start; p < start + numbers; p++)
            {
                int target = p;
                Btn b = footer.Add(new Btn { Style = p == pageIndex ? BtnStyle.PageActive : BtnStyle.Page, Text = (p + 1).ToString(), FontPx = 18f, Radius = 8f }, left, y, 46, 46);
                b.Click += (s, e) => { pageIndex = target; RefreshTable(); };
                left += 56;
            }

            (Glyph Glyph, int Target)[] tail =
            {
                (Glyph.ChevronRight, Math.Min(pages - 1, pageIndex + 1)),
                (Glyph.Last, pages - 1)
            };

            foreach ((Glyph glyph, int target) in tail)
            {
                Btn b = footer.Add(new Btn { Style = BtnStyle.Page, Glyph = glyph, Radius = 8f, Enabled = pageIndex < pages - 1 }, left, y, 46, 46);
                b.Click += (s, e) => { pageIndex = target; RefreshTable(); };
                left += 56;
            }
        }

        private void RenderDetails(Canvas c)
        {
            Order order = current!;
            Header(c, Lang.T("Chi tiết theo dõi đơn hàng", "Order Tracking Details"), Lang.T("Xem chi tiết và lịch sử xử lý đơn hàng của bạn.", "View the details and processing history of your order."), null, OpenOrderList, -10);
            UserCluster(c);

            List<OrderStatus> flow = Flow(order);
            Dictionary<OrderStatus, DateTime> times = order.GetStatusHistory().GroupBy(h => h.Status).ToDictionary(g => g.Key, g => g.Max(h => h.ChangedAt));
            int currentIndex = flow.IndexOf(order.Status);

            c.Draw(g =>
            {
                Ui.Card(g, c.R(312, 178, 1201, 128), 16f);
                Ui.Photo(g, Ui.Img(Labels.OrderImage(order)), c.R(330, 196, 107, 92), 12f);
                Ui.Text(g, Lang.T("Đơn #", "Order #") + order.OrderId, Ui.Bold(27), Ui.Navy, c.R(457, 196, 330, 42));
                Ui.Badge(g, Labels.Status(order.Status), Labels.StatusColors(order.Status), c.X(458), c.Y(263), 44f, 20f, Labels.StatusIcon(order.Status));
                c.VLine(g, Ui.Divider, 802, 205, 280);
                Ui.Icon(g, "cal_small", c.R(836, 202, 30, 30), Ui.Hex("#4B5A72"));
                Ui.Text(g, Lang.T("Ngày đặt:", "Placed date:"), Ui.F(20), Ui.Gray, c.R(882, 200, 140, 36));
                Ui.Text(g, Labels.DateTimeText(order.PlacedAt), Ui.F(20), Ui.Ink, c.R(1022, 200, 250, 36));
                Ui.Icon(g, "building", c.R(836, 250, 30, 30), Ui.Hex("#4B5A72"));
                Ui.Text(g, "Hub:", Ui.F(20), Ui.Gray, c.R(882, 248, 60, 36));
                Ui.Text(g, Labels.HubLabel(order.Hub), Ui.F(20), Ui.Ink, c.R(940, 248, 330, 36), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                Ui.Fill(g, c.R(1278, 196, 221, 92), 12f, Ui.Hex("#E6F1FC"));
                Ui.Center(g, Lang.T("Tổng tiền", "Total amount"), Ui.F(19), Ui.Gray, c.R(1278, 204, 221, 30));
                Ui.Center(g, Labels.Money(order.TotalAmount), Ui.Bold(25), Ui.Navy, c.R(1278, 238, 221, 40));

                float[] xs = StepPositions(flow.Count);

                for (int i = 0; i < flow.Count - 1; i++)
                {
                    bool done = i < currentIndex;
                    Rectangle a = c.R(xs[i] + 28, 353, xs[i + 1] - xs[i] - 56, 3);
                    using SolidBrush brush = new SolidBrush(done ? Ui.Hex("#2F8FE5") : Ui.Hex("#D2DCE8"));
                    g.FillRectangle(brush, a);
                }

                for (int i = 0; i < flow.Count; i++)
                {
                    OrderStatus step = flow[i];
                    bool isBad = step == OrderStatus.Rejected || step == OrderStatus.Cancelled || step == OrderStatus.DeliveryFailed;
                    Rectangle circle = c.R(xs[i] - 26, 329, 52, 52);
                    Color accent = isBad ? Ui.Hex("#D93030") : Ui.Hex("#2F95EA");

                    if (i < currentIndex)
                    {
                        Ui.Dot(g, Ui.Hex("#2F95EA"), circle);
                        Ui.Check(g, Rectangle.Inflate(circle, -Ui.S(9), -Ui.S(9)), Color.White, 3f);
                    }
                    else if (i == currentIndex)
                    {
                        Ui.Dot(g, Ui.Alpha(accent, 40), Rectangle.Inflate(circle, Ui.S(5), Ui.S(5)));
                        Ui.Dot(g, accent, circle);

                        if (order.IsFinal() && !isBad)
                        {
                            Ui.Check(g, Rectangle.Inflate(circle, -Ui.S(9), -Ui.S(9)), Color.White, 3f);
                        }
                        else
                        {
                            Ui.Icon(g, isBad ? "st_rejected" : Labels.StatusIcon(step), Rectangle.Inflate(circle, -Ui.S(12), -Ui.S(12)), Color.White);
                        }
                    }
                    else
                    {
                        Ui.Dot(g, Color.White, circle);
                        using Pen pen = new Pen(Ui.Hex("#B8C4D3"), 1.6f * Ui.K);
                        g.DrawEllipse(pen, circle);
                        string icon = step switch
                        {
                            OrderStatus.Ready => "st_ready",
                            OrderStatus.PickedUp => "st_pickedup",
                            OrderStatus.Delivered => "st_delivered",
                            OrderStatus.Accepted => "st_delivered",
                            _ => "st_preparing"
                        };
                        Ui.Icon(g, icon, Rectangle.Inflate(circle, -Ui.S(13), -Ui.S(13)), Ui.Hex("#8C99AA"));
                    }

                    bool isCurrent = i == currentIndex;
                    Ui.Center(g, Labels.Status(step), isCurrent ? Ui.Semi(20) : Ui.F(20), isCurrent ? accent : Ui.Ink, c.R(xs[i] - 100, 388, 200, 30));
                    string time = times.TryGetValue(step, out DateTime at) && i <= currentIndex ? Labels.Time(at) : "–";

                    if (isCurrent && !order.IsFinal())
                    {
                        Ui.Fill(g, c.R(xs[i] - 81, 421, 162, 34), 17f, Ui.Hex("#DCEBFB"));
                        Ui.Center(g, time + Lang.T(" – Hiện tại", " – Current"), Ui.Semi(19), Ui.Hex("#1462B8"), c.R(xs[i] - 81, 421, 162, 34));
                    }
                    else
                    {
                        Ui.Center(g, time, Ui.F(19), Ui.Gray, c.R(xs[i] - 100, 420, 200, 30));
                    }
                }

                Ui.Card(g, c.R(312, 486, 622, 330), 16f);
                Ui.Icon(g, "sec_items", c.R(330, 500, 32, 34), Ui.Blue);
                Ui.Text(g, Lang.T("Món trong đơn", "Order Items"), Ui.Bold(23), Ui.Navy, c.R(372, 496, 400, 40));
                using (SolidBrush band = new SolidBrush(Ui.Hex("#F0F6FD")))
                {
                    g.FillRectangle(band, c.R(313, 552, 620, 38));
                }

                Ui.Text(g, Lang.T("Món", "Item"), Ui.F(18), Ui.Ink, c.R(333, 552, 200, 38));
                Ui.Center(g, Lang.T("Số lượng", "Quantity"), Ui.F(18), Ui.Ink, c.R(545, 552, 100, 38));
                Ui.Center(g, Lang.T("Đơn giá", "Unit Price"), Ui.F(18), Ui.Ink, c.R(650, 552, 125, 38));
                Ui.Center(g, Lang.T("Thành tiền", "Amount"), Ui.F(18), Ui.Ink, c.R(795, 552, 130, 38));
                Ui.Fill(g, c.R(313, 750, 620, 64), 0f, Ui.Hex("#EAF3FD"));
                Ui.Right(g, Lang.T("Tổng tiền:", "Total amount:"), Ui.F(20), Ui.Ink, c.R(520, 750, 190, 64));
                Ui.Right(g, Labels.Money(order.TotalAmount), Ui.Bold(22), Ui.Hex("#1453B8"), c.R(720, 750, 188, 64));

                Ui.Card(g, c.R(960, 486, 553, 330), 16f);
                Ui.Icon(g, "sec_history", c.R(978, 500, 34, 34), Ui.Blue);
                Ui.Text(g, Lang.T("Lịch sử trạng thái", "Status History"), Ui.Bold(23), Ui.Navy, c.R(1023, 496, 400, 40));

                List<OrderStatusChange> history = order.GetStatusHistory();
                history.Reverse();
                float rowHeight = Math.Min(80f, 255f / Math.Max(1, history.Count));

                for (int i = 0; i < history.Count; i++)
                {
                    float top = 548 + i * rowHeight;
                    bool latest = i == 0;
                    bool bad = history[i].Status == OrderStatus.Rejected || history[i].Status == OrderStatus.Cancelled || history[i].Status == OrderStatus.DeliveryFailed;
                    Color color = bad ? Ui.Red : latest ? Ui.Hex("#1A73D9") : Ui.Hex("#1E8E3E");

                    if (latest)
                    {
                        Ui.Fill(g, c.R(976, top, 523, rowHeight - 6), 10f, Ui.Hex("#E8F2FC"));
                    }

                    if (i < history.Count - 1)
                    {
                        c.VLine(g, Ui.Hex("#C9D6E4"), 1013, top + rowHeight / 2f + 12, top + rowHeight * 1.5f - 12, 1.4f);
                    }

                    Rectangle icon = c.R(999, top + rowHeight / 2f - 17, 28, 28);
                    Ui.Dot(g, Color.White, icon);
                    using (Pen pen = new Pen(color, 2f * Ui.K))
                    {
                        g.DrawEllipse(pen, icon);
                    }

                    if (bad)
                    {
                        Ui.Cross(g, Rectangle.Inflate(icon, -Ui.S(8), -Ui.S(8)), color, 2.2f);
                    }
                    else
                    {
                        Ui.Check(g, icon, color, 2.4f);
                    }

                    string label = Labels.Status(history[i].Status);
                    Font labelFont = Ui.Semi(20);
                    int labelWidth = Ui.Width(label, labelFont);

                    if (rowHeight >= 64)
                    {
                        Ui.Text(g, label, labelFont, color, c.R(1053, top + 8, 300, 30));
                        Rectangle note = c.R(1053, top + 8, 440, 30);
                        Ui.Text(g, " – " + Labels.StatusNote(history[i].Status), Ui.F(18), Ui.Ink, new Rectangle(note.X + labelWidth + Ui.S(8), note.Y, note.Width - labelWidth, note.Height), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                        Ui.Text(g, Labels.DateTimeText(history[i].ChangedAt), Ui.F(18), Ui.Gray, c.R(1053, top + 38, 300, 28));
                    }
                    else
                    {
                        Rectangle line = c.R(1053, top, 440, rowHeight - 6);
                        Ui.Text(g, label, labelFont, color, line);
                        Ui.Text(g, Labels.DateTimeText(history[i].ChangedAt), Ui.F(17), Ui.Gray, new Rectangle(line.X + labelWidth + Ui.S(14), line.Y, line.Width - labelWidth, line.Height));
                    }
                }

                Ui.Fill(g, c.R(312, 845, 340, 90), 12f, Ui.Hex("#EEF4FB"));
                Ui.Icon(g, "outcome", c.R(334, 866, 40, 46), Ui.Hex("#2C4A7A"));
                Ui.Text(g, Lang.T("Kết quả đơn hàng", "Order Outcome"), Ui.F(20), Ui.Ink, c.R(400, 856, 240, 32));
                Ui.Text(g, order.IsFinal() ? Labels.Status(order.Status) : Lang.T("Đang xử lý", "In progress"), Ui.F(20), order.IsFinal() ? Labels.StatusColors(order.Status).Fore : Ui.Ink, c.R(400, 890, 240, 32));
                Ui.Fill(g, c.R(676, 845, 348, 90), 12f, Ui.Hex("#EEF4FB"));
                Ui.Icon(g, "chat", c.R(698, 868, 38, 38), Ui.Hex("#2C4A7A"));
                Ui.Text(g, Lang.T("Lý do từ chối", "Rejection Reason"), Ui.F(20), Ui.Ink, c.R(762, 856, 250, 32));
                Ui.Text(g, order.GetRejectionReason() ?? "–", Ui.F(19), Ui.Ink, c.R(762, 890, 255, 32), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            });

            List<OrderItem> items = order.GetItems();
            float itemHeight = items.Count <= 2 ? 78f : 156f / items.Count;
            Table<OrderItem> itemTable = c.Add(new Table<OrderItem> { ShowHeader = false, RowHeight = itemHeight, HoverHighlight = false, LinePadding = 20f }, 313, 592, 620, 156);
            itemTable.Columns.Add(new Column<OrderItem>("", 232, (g, r, i) =>
            {
                int size = (int)Math.Min(r.Height - Ui.S(10), Ui.S(64));
                Ui.Photo(g, Ui.Img(Labels.FoodImage(i.ItemName)), new Rectangle(r.X + Ui.S(19), r.Y + (r.Height - size) / 2, (int)(size * 1.1f), size), 10f);
                Ui.Text(g, i.ItemName, Ui.F(19), Ui.Ink, new Rectangle(r.X + Ui.S(105), r.Y, r.Width - Ui.S(105), r.Height), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            }));
            itemTable.Columns.Add(new Column<OrderItem>("", 100, (g, r, i) => Grid.Cell(g, r, i.Quantity.ToString(), Ui.F(19), Ui.Ink, HorizontalAlignment.Center)));
            itemTable.Columns.Add(new Column<OrderItem>("", 125, (g, r, i) => Grid.Cell(g, r, Labels.Money(i.UnitPrice), Ui.F(19), Ui.Ink, HorizontalAlignment.Center, 4)));
            itemTable.Columns.Add(new Column<OrderItem>("", 163, (g, r, i) => Grid.Cell(g, r, Labels.Money(i.GetSubtotal()), Ui.F(19), Ui.Ink, HorizontalAlignment.Right, 24)));
            itemTable.SetRows(items);

            Btn refresh = c.Add(new Btn { Style = BtnStyle.Outline, Text = Lang.T("Làm mới", "Refresh"), IconName = "refresh", IconSize = 26f, Radius = 8f }, 1118, 867, 142, 52);
            refresh.Click += (s, e) => SelectOrder(order.OrderId);
            Btn back = c.Add(new Btn { Style = BtnStyle.Primary, Text = Lang.T("Về Đơn hàng của tôi", "Back to My Orders"), IconName = "arrow_left", IconSize = 24f, Radius = 8f }, 1278, 867, 235, 52);
            back.Click += (s, e) => OpenOrderList();
        }

        private static List<OrderStatus> Flow(Order order)
        {
            return order.Status switch
            {
                OrderStatus.Rejected => new List<OrderStatus> { OrderStatus.Pending, OrderStatus.Rejected },
                OrderStatus.Cancelled => new List<OrderStatus> { OrderStatus.Pending, OrderStatus.Cancelled },
                OrderStatus.DeliveryFailed => new List<OrderStatus> { OrderStatus.Pending, OrderStatus.Accepted, OrderStatus.Preparing, OrderStatus.Ready, OrderStatus.PickedUp, OrderStatus.DeliveryFailed },
                _ => new List<OrderStatus> { OrderStatus.Pending, OrderStatus.Accepted, OrderStatus.Preparing, OrderStatus.Ready, OrderStatus.PickedUp, OrderStatus.Delivered }
            };
        }

        private static float[] StepPositions(int count)
        {
            if (count == 6)
            {
                return new[] { 411f, 605f, 802f, 1002f, 1202f, 1403f };
            }

            return new[] { 411f, 1403f };
        }

        private void RenderTrack(Canvas c)
        {
            Header(c, Lang.T("Theo dõi đơn hàng", "Track an Order"), Lang.T("Nhập mã đơn hàng để xem trạng thái và lịch sử xử lý.", "Enter an order ID to view its status and history."), "c_hdr_track.png", null);
            c.Draw(g =>
            {
                Ui.Card(g, c.R(315, 230, 1196, 300), 18f);
                Ui.Icon(g, "nav_track", c.R(345, 258, 40, 36), Ui.Blue);
                Ui.Text(g, Lang.T("Tra cứu đơn hàng", "Find your order"), Ui.Bold(25), Ui.Navy, c.R(400, 254, 600, 44));
                Ui.Text(g, Lang.T("Mã đơn hàng", "Order ID"), Ui.Semi(20), Ui.Ink, c.R(345, 320, 300, 32));
                Ui.Text(g, Lang.T("Chỉ hiển thị đơn hàng thuộc tài khoản của bạn. Hệ thống ghi nhận trạng thái theo từng bước xử lý, không theo dõi GPS.",
                    "Only orders of your account are shown. Status is recorded at each processing step; live GPS tracking is not provided."), Ui.F(17), Ui.Gray, c.R(345, 440, 1130, 60), TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak);
                Ui.Card(g, c.R(315, 560, 1196, 260), 18f);
                Ui.Icon(g, "nav_orders", c.R(345, 586, 34, 38), Ui.Blue);
                Ui.Text(g, Lang.T("Đơn hàng gần đây", "Recent orders"), Ui.Bold(25), Ui.Navy, c.R(400, 582, 600, 44));
            });
            UserCluster(c);

            Input input = c.Add(new Input("search") { Placeholder = "O007", Text = trackInput }, 345, 360, 820, 60);
            input.TextChanged += (s, e) => trackInput = input.Text;
            Btn track = c.Add(new Btn { Style = BtnStyle.Primary, Text = Lang.T("Theo dõi", "Track"), IconName = "search", IconSize = 24f, IconColor = Color.White }, 1185, 360, 296, 60);
            track.Click += (s, e) => SelectOrder(input.Text);
            input.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    SelectOrder(input.Text);
                }
            };

            float x = 345;
            float y = 650;

            foreach (Order order in orders.Take(10))
            {
                Btn chip = c.Add(new Btn { Style = BtnStyle.Outline, Text = order.OrderId + " · " + Labels.Status(order.Status), FontPx = 18f, Radius = 22f }, x, y, 222, 50);
                string id = order.OrderId;
                chip.Click += (s, e) => SelectOrder(id);
                x += 232;

                if (x > 1300)
                {
                    x = 345;
                    y += 64;
                }
            }

            if (orders.Count == 0)
            {
                c.Draw(g => Ui.Text(g, Lang.T("Bạn chưa có đơn hàng nào.", "No orders yet."), Ui.F(19), Ui.Muted, c.R(345, 650, 600, 40)));
            }
        }

        private void RenderProfile(Canvas c, Customer loaded)
        {
            Customer profile = CurrentUser as Customer ?? loaded;
            Header(c, Lang.T("Hồ sơ của tôi", "My Profile"), Lang.T("Thông tin tài khoản khách hàng của bạn.", "Your customer account information."), "c_hdr_profile.png", null);
            c.Draw(g =>
            {
                Ui.Card(g, c.R(315, 230, 1196, 610), 18f);
                Rectangle avatar = c.R(370, 268, 150, 150);
                Ui.Dot(g, Ui.Hex("#D3E6FB"), Rectangle.Inflate(avatar, Ui.S(6), Ui.S(6)));
                Ui.Avatar(g, profile.UserId, avatar);
                Ui.Text(g, profile.Name, Ui.Bold(30), Ui.Navy, c.R(560, 290, 600, 46));
                Ui.Text(g, Labels.Role(profile.Role) + " · " + profile.UserId, Ui.F(20), Ui.Gray, c.R(560, 340, 600, 34));

                (string Label, string Value)[] rows =
                {
                    (Lang.T("Mã khách hàng", "Customer ID"), profile.UserId),
                    (Lang.T("Họ tên", "Full name"), profile.Name),
                    ("Email", profile.Email),
                    (Lang.T("Số điện thoại", "Phone"), string.IsNullOrEmpty(profile.Phone) ? Lang.T("Chưa cung cấp", "Not provided") : profile.Phone!),
                    (Lang.T("Ngôn ngữ ưu tiên", "Preferred language"), profile.PreferredLanguage == "en" ? "English" : "Tiếng Việt"),
                    (Lang.T("Trạng thái tài khoản", "Account status"), profile.IsActive ? Lang.T("Đang hoạt động", "Active") : Lang.T("Đã vô hiệu hóa", "Deactivated"))
                };

                for (int i = 0; i < rows.Length; i++)
                {
                    float top = 460 + i * 50;
                    Ui.Fill(g, c.R(370, top, 260, 46), 0f, Ui.Hex("#F3F7FC"));
                    Ui.Text(g, rows[i].Label, Ui.F(19), Ui.Ink, c.R(390, top, 240, 46));
                    Ui.Text(g, rows[i].Value, Ui.F(19), Ui.Ink, c.R(660, top, 800, 46));
                    c.HLine(g, Ui.Divider, 370, 1460, top + 47);
                }

                Ui.Text(g, Lang.T("Số điện thoại và ngôn ngữ ưu tiên được cập nhật qua chức năng Đăng ký khách hàng (UC1), ngoài phạm vi dự án.",
                    "Phone and preferred language are maintained through Register customer (UC1), outside the project scope."), Ui.F(17), Ui.Muted, c.R(370, 784, 1100, 28));
            });
            Btn edit = c.Add(new Btn { Style = BtnStyle.Outline, Text = Lang.T("Chỉnh sửa hồ sơ", "Edit profile"), IconName = "user_pen", IconSize = 22f, FontPx = 18f, Radius = 8f }, 1240, 300, 230, 52);
            edit.Click += (s, e) => OpenProfileDialog();
            UserCluster(c);
        }
    }
}
