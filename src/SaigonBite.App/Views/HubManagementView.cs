using SaigonBite.Common;
using SaigonBite.Controllers;
using SaigonBite.DataAccess;
using SaigonBite.Domain;
using SaigonBite.Views.Controls;

namespace SaigonBite.Views
{
    public partial class HubManagementView : PortalForm
    {
        private const int PageSize = 4;
        private const long MaxImageBytes = 5L * 1024 * 1024;

        private readonly HubManagementController controller;
        private List<Hub> hubs = new List<Hub>();
        private string? selectedHubId;
        private string? ordersHubId;
        private List<Order> hubOrders = new List<Order>();
        private string search = string.Empty;
        private int statusFilter;
        private int pageIndex;
        private int detailTab;
        private CreateDraft draft = new CreateDraft();

        public HubManagementView(string adminId)
        {
            InitializeComponent();
            controller = new HubManagementController(adminId, new HubRepository(), new OrderRepository(), new KitchenStaffRepository(), new UserRepository());
            OpenHubs();
        }

        protected override float SideWidth => 280f;
        protected override string SideSubtitle => Lang.T("Cổng quản trị", "Admin Portal");

        protected override IEnumerable<NavItem> NavItems()
        {
            yield return new NavItem("dashboard", "nav_home", () => Lang.T("Tổng quan", "Dashboard"), OpenDashboard);
            yield return new NavItem("hubs", "nav_hub", () => Lang.T("Quản lý hub", "Hub Management"), OpenHubs);
            yield return new NavItem("users", "nav_users", () => Lang.T("Người dùng", "Users"), OpenUsers);
            yield return new NavItem("vouchers", "nav_voucher", () => "Vouchers", () => OpenOutOfScope("vouchers", "Vouchers", Lang.T("Quản lý voucher", "Manage vouchers"), "UC15"));
            yield return new NavItem("menu", "nav_menu", () => Lang.T("Thực đơn & Thương hiệu", "Menu & Brands"), () => OpenOutOfScope("menu", Lang.T("Thực đơn & Thương hiệu", "Menu & Brands"), Lang.T("Quản lý thương hiệu và món", "Manage brands and menu items"), "UC14"));
        }

        protected override List<BellItem> BellItems()
        {
            List<BellItem> items = new List<BellItem>();

            foreach (Hub hub in hubs)
            {
                if (hub.Status == HubStatus.Active && hub.ActiveOrderCount >= hub.KitchenCapacity)
                {
                    items.Add(new BellItem(Lang.T("Hub " + hub.HubId + " đã đầy công suất", "Hub " + hub.HubId + " is at capacity"), hub.ActiveOrderCount + " / " + hub.KitchenCapacity, null));
                }

                if (hub.Status == HubStatus.Closing && hub.UnfinishedOrderCount == 0)
                {
                    items.Add(new BellItem(Lang.T("Hub " + hub.HubId + " có thể lưu trữ", "Hub " + hub.HubId + " can be archived"), Lang.T("Không còn đơn chưa hoàn tất", "No unfinished orders remain"), null));
                }
            }

            return items;
        }

        public void ShowHubs(List<Hub> hubList)
        {
            hubs = hubList;

            if (selectedHubId == null || hubs.All(h => h.HubId != selectedHubId))
            {
                selectedHubId = hubs.FirstOrDefault()?.HubId;
            }

            Open(Lang.T("Quản lý hub", "Hub Management"), "hubs", RenderHubs);
        }

        public void SelectHub(string hubId)
        {
            selectedHubId = hubId;
            Rebuild();
        }

        public void ShowHubDetails(HubDetails details)
        {
            Open(Lang.T("Chi tiết hub", "Hub Details"), "hubs", c => RenderDetails(c, details));
        }

        public void SubmitNewHub(HubData data)
        {
            if (!TryGet(() => controller.CreateHub(data), out HubResult? result) || result == null)
            {
                RemoveImage(data.ImagePath);
                return;
            }

            if (result.Success)
            {
                draft = new CreateDraft();
                selectedHubId = result.Hub?.HubId;
            }
            else
            {
                RemoveImage(data.ImagePath);
            }

            ShowResult(result);

            if (result.Success)
            {
                OpenHubs();
            }
        }

        public void SubmitUpdate(string hubId, HubData data)
        {
            if (!TryGet(() => controller.UpdateHub(hubId, data), out HubResult? result) || result == null)
            {
                return;
            }

            ShowResult(result);
            ReloadAfterChange(hubId);
        }

        public void RequestDelete(string hubId)
        {
            AskConfirmation(Lang.T("Xóa vĩnh viễn hub " + hubId + "?", "Permanently delete hub " + hubId + "?"),
                Lang.T("Hub chỉ được xóa khi chưa có lịch sử đơn hàng và không còn nhân viên bếp.", "A hub can be deleted only if it has no order history and no assigned kitchen staff."),
                Lang.T("Xóa", "Delete"), BtnStyle.Danger, "trash", Ui.Red, () =>
                {
                    if (TryGet(() => controller.DeleteHub(hubId), out HubResult? result) && result != null)
                    {
                        ShowResult(result);
                        ReloadAfterChange(result.Success ? null : hubId);
                    }
                });
        }

        public void RequestClose(string hubId)
        {
            Hub? hub = hubs.FirstOrDefault(h => h.HubId == hubId);
            bool archiving = hub?.Status == HubStatus.Closing;
            string title = archiving ? Lang.T("Lưu trữ hub " + hubId + "?", "Archive hub " + hubId + "?") : Lang.T("Đóng hub " + hubId + "?", "Close hub " + hubId + "?");
            string message = archiving
                ? Lang.T("Hub sẽ chuyển sang chỉ đọc. Lịch sử đơn hàng được giữ lại.", "The hub will become read-only. Its order history will be retained.")
                : Lang.T("Hub sẽ ngừng nhận đơn mới.", "This hub will stop accepting new orders.");

            AskConfirmation(title, message, archiving ? Lang.T("Lưu trữ", "Archive") : Lang.T("Đóng hub", "Close Hub"), archiving ? BtnStyle.Neutral : BtnStyle.Warning,
                archiving ? "archive" : "power", archiving ? Ui.Hex("#4B5563") : Ui.Amber, () =>
                {
                    if (TryGet(() => controller.CloseHub(hubId), out HubResult? result) && result != null)
                    {
                        ShowResult(result);
                        ReloadAfterChange(hubId);
                    }
                });
        }

        public void AskConfirmation(string title, string message, string okText, BtnStyle style, string icon, Color color, Action onOk)
        {
            Dialogs.Confirm(this, title, message, okText, style, icon, color, onOk);
        }

        public void ShowResult(HubResult result)
        {
            if (result.Success)
            {
                Toast.Show(this, result.Message, ToastKind.Success);
                return;
            }

            if (result.Errors.Count > 1)
            {
                Dialogs.Message(this, Lang.T("Thao tác bị từ chối", "Operation denied"), string.Join(Environment.NewLine, result.Errors.Select(e => "• " + e)), true);
                return;
            }

            Dialogs.Message(this, Lang.T("Thao tác bị từ chối", "Operation denied"), result.Message, true);
        }

        private void OpenHubs()
        {
            List<Hub>? list = Guard(() => controller.ListHubs());

            if (list != null)
            {
                ShowHubs(list);
            }
        }

        private void OpenDetails(string hubId)
        {
            ordersHubId = null;
            if (!TryGet(() => controller.ViewHub(hubId), out HubDetails? details))
            {
                return;
            }

            if (details == null)
            {
                Toast.Show(this, Lang.T("Không tìm thấy hub. Danh sách đã được làm mới.", "Hub not found. The list has been refreshed."), ToastKind.Warning);
                OpenHubs();
                return;
            }

            selectedHubId = hubId;
            ShowHubDetails(details);
        }

        private void ReloadAfterChange(string? hubId)
        {
            List<Hub>? list = Guard(() => controller.ListHubs());

            if (list == null)
            {
                return;
            }

            hubs = list;
            selectedHubId = hubId != null && hubs.Any(h => h.HubId == hubId) ? hubId : hubs.FirstOrDefault()?.HubId;

            if (NavKey == "hubs" && IsDetailsPage && selectedHubId != null && selectedHubId == hubId)
            {
                OpenDetails(selectedHubId);
            }
            else
            {
                ShowHubs(hubs);
            }
        }

        private bool IsDetailsPage { get; set; }

        private void OpenCreate()
        {
            if (string.IsNullOrEmpty(draft.HubId))
            {
                draft.HubId = Guard(() => controller.SuggestHubId()) ?? string.Empty;
            }

            IsDetailsPage = false;
            Open(Lang.T("Tạo hub", "Create Hub"), "hubs", RenderCreate);
        }

        private void OpenDashboard()
        {
            List<Hub>? list = Guard(() => controller.ListHubs());

            if (list != null)
            {
                hubs = list;
                IsDetailsPage = false;
                Open(Lang.T("Tổng quan", "Dashboard"), "dashboard", RenderDashboard);
            }
        }

        private void OpenUsers()
        {
            List<User>? users = Guard(() => controller.ListUsers());

            if (users != null)
            {
                IsDetailsPage = false;
                Open(Lang.T("Người dùng", "Users"), "users", c => RenderUsers(c, users));
            }
        }

        private void OpenOutOfScope(string key, string title, string feature, string useCase)
        {
            IsDetailsPage = false;
            Open(title, key, c =>
            {
                AdminHeader(c, title, Lang.T("Chức năng quản trị bổ sung.", "Additional administration function."), "c_hdr_hub.png");
                OutOfScope(c, feature, useCase);
            });
        }

        private void AdminHeader(Canvas c, string title, string subtitle, string tile)
        {
            c.Draw(g =>
            {
                Ui.Picture(g, tile, c.R(296, 66, 88, 88));
                Ui.Text(g, title, Ui.Bold(38), Ui.Navy, c.R(402, 66, 700, 52));
                Ui.Text(g, subtitle, Ui.F(21), Ui.Gray, c.R(402, 118, 700, 32));
            });
            UserCluster(c);
        }

        private List<Hub> FilteredHubs()
        {
            IEnumerable<Hub> query = hubs;

            if (!string.IsNullOrWhiteSpace(search))
            {
                string term = search.Trim();
                query = query.Where(h => h.HubId.Contains(term, StringComparison.OrdinalIgnoreCase) || h.Name.Contains(term, StringComparison.OrdinalIgnoreCase));
            }

            if (statusFilter > 0)
            {
                HubStatus status = (HubStatus)(statusFilter - 1);
                query = query.Where(h => h.Status == status);
            }

            return query.ToList();
        }

        private void RenderHubs(Canvas c)
        {
            IsDetailsPage = false;
            AdminHeader(c, Lang.T("Quản lý hub", "Hub Management"), Lang.T("Quản lý hub và công suất bếp trong hệ thống.", "Manage hubs and kitchen capacity in the system."), "c_hdr_hub.png");
            c.Draw(g =>
            {
                Ui.Right(g, Lang.T("Trạng thái:", "Status:"), Ui.Semi(20), Ui.Ink, c.R(780, 198, 110, 55));
                Ui.Card(g, c.R(289, 297, 592, 605), 18f);
                Ui.Card(g, c.R(898, 297, 622, 610), 18f);
            });

            Input searchBox = c.Add(new Input("search") { Placeholder = Lang.T("Tìm theo mã hoặc tên hub...", "Search by Hub ID or Hub Name..."), Text = search }, 296, 198, 483, 55);
            Select status = c.Add(new Select(), 901, 198, 198, 55);
            status.SetItems(new[] { Lang.T("Tất cả", "All"), Labels.HubStatus(HubStatus.Active), Labels.HubStatus(HubStatus.Closing), Labels.HubStatus(HubStatus.Archived) }, statusFilter);
            Btn create = c.Add(new Btn { Style = BtnStyle.Primary, Text = Lang.T("Tạo hub", "Create Hub"), IconName = "plus", IconSize = 26f, FontPx = 21f, IconColor = Color.White }, 1321, 197, 194, 55);
            create.Click += (s, e) => OpenCreate();

            Table<Hub> table = c.Add(new Table<Hub>
            {
                HeaderHeight = 70f,
                RowHeight = 106f,
                RowGap = 3f,
                SelectionBox = true,
                ShowLines = true,
                LinePadding = 8f,
                EmptyText = Lang.T("Không có hub phù hợp.", "No matching hubs.")
            }, 296, 304, 572, 510);

            table.Columns.Add(new Column<Hub>(Lang.T("Mã hub", "Hub ID"), 128, (g, r, h) =>
            {
                Ui.Photo(g, Ui.HubImage(h.ImagePath), new Rectangle(r.X + Ui.S(12), r.Y + (r.Height - Ui.S(58)) / 2, Ui.S(60), Ui.S(58)), 8f);
                Ui.Text(g, h.HubId, Ui.Bold(21), Ui.Hex("#1453B8"), new Rectangle(r.X + Ui.S(82), r.Y, Ui.S(60), r.Height));
            }, HorizontalAlignment.Center));
            table.Columns.Add(new Column<Hub>(Lang.T("Tên hub", "Hub Name"), 110, (g, r, h) => Grid.Cell(g, r, h.Name, Ui.F(19), Ui.Ink, HorizontalAlignment.Left, 8), HorizontalAlignment.Center));
            table.Columns.Add(new Column<Hub>(Lang.T("Công suất", "Capacity"), 90, (g, r, h) => Grid.Cell(g, r, h.KitchenCapacity.ToString(), Ui.F(19), Ui.Ink, HorizontalAlignment.Center), HorizontalAlignment.Center));
            table.Columns.Add(new Column<Hub>(Lang.T("Đơn đang xử lý", "Active Orders"), 114, (g, r, h) => Grid.Cell(g, r, h.ActiveOrderCount.ToString(), Ui.F(19), Ui.Ink, HorizontalAlignment.Center), HorizontalAlignment.Center));
            table.Columns.Add(new Column<Hub>(Lang.T("Trạng thái", "Status"), 130, (g, r, h) =>
            {
                int badge = Math.Min(Ui.BadgeWidth(Labels.HubStatus(h.Status), 36f, 16f, false, true), r.Width - Ui.S(8));
                Ui.Badge(g, Labels.HubStatus(h.Status), Labels.HubColors(h.Status), r.X + (r.Width - badge) / 2, r.Y + r.Height / 2, 36f, 16f, null, true, badge / Ui.K);
            }, HorizontalAlignment.Center));

            table.RowClick += h =>
            {
                selectedHubId = h.HubId;
                Rebuild();
            };
            table.RowDoubleClick += h => OpenDetails(h.HubId);

            Canvas footer = c.Add(new Canvas { Origin = new PointF(296, 820) }, 296, 820, 572, 76);

            void ApplyFilter()
            {
                List<Hub> rows = FilteredHubs();
                int pages = Math.Max(1, (int)Math.Ceiling(rows.Count / (double)PageSize));
                pageIndex = Math.Min(pageIndex, pages - 1);
                List<Hub> pageRows = rows.Skip(pageIndex * PageSize).Take(PageSize).ToList();
                table.SetRows(pageRows, pageRows.FindIndex(h => h.HubId == selectedHubId));
                footer.Reset();
                int first = rows.Count == 0 ? 0 : pageIndex * PageSize + 1;
                int last = Math.Min(rows.Count, (pageIndex + 1) * PageSize);
                footer.Draw(g => Ui.Text(g, Lang.T("Hiển thị " + first + " – " + last + " trong " + rows.Count + " hub", "Showing " + first + " – " + last + " of " + rows.Count + " hubs"), Ui.F(19), Ui.Hex("#2F6DB5"), footer.R(309, 836, 330, 44)));
                HubPager(footer, pages, 862, 836, ApplyFilter);
            }

            searchBox.TextChanged += (s, e) =>
            {
                search = searchBox.Text;
                pageIndex = 0;
                ApplyFilter();
            };
            status.SelectedIndexChanged += (s, e) =>
            {
                statusFilter = status.SelectedIndex;
                pageIndex = 0;
                ApplyFilter();
            };
            ApplyFilter();

            Hub? hub = hubs.FirstOrDefault(h => h.HubId == selectedHubId);

            if (hub == null)
            {
                c.Draw(g => Ui.Center(g, Lang.T("Chọn một hub để xem chi tiết.", "Select a hub to view its details."), Ui.F(20), Ui.Muted, c.R(898, 560, 622, 40)));
                return;
            }

            c.Draw(g =>
            {
                Ui.Icon(g, "sec_store", c.R(916, 316, 40, 36), Ui.Blue);
                Ui.Text(g, Lang.T("Chi tiết hub", "Hub Details"), Ui.Bold(25), Ui.Navy, c.R(970, 312, 300, 42));
                c.HLine(g, Ui.Divider, 918, 1500, 364);
                Ui.Photo(g, Ui.HubImage(hub.ImagePath), c.R(918, 388, 221, 205), 12f);
                string status = Labels.HubStatus(hub.Status);
                int badge = Ui.BadgeWidth(status, 38f, 17f, false, true);
                Ui.Badge(g, status, Labels.HubColors(hub.Status), c.X(1500) - badge, c.Y(409), 38f, 17f, null, true);
                Ui.Text(g, hub.HubId + " – " + hub.Name, Ui.Bold(26), Ui.Navy, new Rectangle(c.X(1163), c.Y(388), c.X(1500) - badge - Ui.S(10) - c.X(1163), c.Y(430) - c.Y(388)), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                ContactRow(g, c, "pin", 1172, 446, hub.Address, 290);
                ContactRow(g, c, "phone", 1172, 494, hub.Phone ?? "–", 290);
                ContactRow(g, c, "mail2", 1172, 542, hub.Email ?? "–", 290);
                c.HLine(g, Ui.Divider, 918, 1500, 616);
                StatBox(g, c, 918, 642, 282, "kcap", Lang.T("Công suất bếp", "Kitchen Capacity"), hub.KitchenCapacity + Lang.T(" đơn", " orders"));
                StatBox(g, c, 1216, 642, 284, "kact", Lang.T("Đơn đang xử lý", "Active Orders"), hub.ActiveOrderCount + Lang.T(" đơn", " orders"));
                c.HLine(g, Ui.Divider, 918, 1500, 772);
            });

            Btn view = c.Add(new Btn { Style = BtnStyle.Link, Text = Lang.T("Xem chi tiết", "View details"), Glyph = Glyph.ChevronRight, IconSize = 16f, FontPx = 18f, Bold = false }, 1350, 318, 150, 36);
            view.Click += (s, e) => OpenDetails(hub.HubId);
            Btn photo = c.Add(new Btn { Style = BtnStyle.Link }, 918, 388, 221, 205);
            photo.Click += (s, e) => OpenDetails(hub.HubId);
            ActionButtons(c, hub, 916, 802, true);
        }

        private void HubPager(Canvas footer, int pages, float right, float y, Action refresh)
        {
            float left = right - (4 + pages) * 44 + 2;
            AddPage(footer, Glyph.First, 0, pageIndex > 0, ref left, y, refresh);
            AddPage(footer, Glyph.ChevronLeft, Math.Max(0, pageIndex - 1), pageIndex > 0, ref left, y, refresh);

            for (int p = 0; p < pages; p++)
            {
                int target = p;
                Btn b = footer.Add(new Btn { Style = p == pageIndex ? BtnStyle.PageActive : BtnStyle.Page, Text = (p + 1).ToString(), FontPx = 18f, Radius = 8f }, left, y, 42, 42);
                b.Click += (s, e) => { pageIndex = target; refresh(); };
                left += 44;
            }

            AddPage(footer, Glyph.ChevronRight, Math.Min(pages - 1, pageIndex + 1), pageIndex < pages - 1, ref left, y, refresh);
            AddPage(footer, Glyph.Last, pages - 1, pageIndex < pages - 1, ref left, y, refresh);
        }

        private void AddPage(Canvas footer, Glyph glyph, int target, bool enabled, ref float left, float y, Action refresh)
        {
            Btn b = footer.Add(new Btn { Style = BtnStyle.Page, Glyph = glyph, Radius = 8f, Enabled = enabled }, left, y, 42, 42);
            b.Click += (s, e) => { pageIndex = target; refresh(); };
            left += 44;
        }

        private void ActionButtons(Canvas c, Hub hub, float x, float y, bool showDelete)
        {
            bool archived = hub.Status == HubStatus.Archived;
            Btn edit = c.Add(new Btn { Style = BtnStyle.Outline, Text = Lang.T("Sửa", "Edit Hub"), IconName = "pencil", IconSize = 24f, FontPx = 19f, Radius = 8f, Enabled = !archived }, x, y, 130, 58);
            Btn close = c.Add(new Btn { Style = BtnStyle.Warning, Text = Lang.T("Đóng hub", "Close Hub"), IconName = "power", IconSize = 24f, FontPx = 19f, Radius = 8f, Enabled = hub.Status == HubStatus.Active }, x + 143, y, 144, 58);
            Btn archive = c.Add(new Btn { Style = BtnStyle.Neutral, Text = Lang.T("Lưu trữ", "Archive Hub"), IconName = "archive", IconSize = 24f, FontPx = 19f, Radius = 8f, Enabled = hub.Status == HubStatus.Closing }, x + 299, y, 152, 58);
            edit.Click += (s, e) => OpenEdit(hub);
            close.Click += (s, e) => RequestClose(hub.HubId);
            archive.Click += (s, e) => RequestClose(hub.HubId);

            if (showDelete)
            {
                Btn delete = c.Add(new Btn { Style = BtnStyle.Danger, Text = Lang.T("Xóa", "Delete"), IconName = "trash", IconSize = 24f, FontPx = 19f, Radius = 8f, Enabled = !archived }, x + 468, y, 118, 58);
                delete.Click += (s, e) => RequestDelete(hub.HubId);
            }
        }

        private void RenderDetails(Canvas c, HubDetails details)
        {
            IsDetailsPage = true;
            Hub hub = details.Hub;
            if (ordersHubId != hub.HubId)
            {
                hubOrders = Guard(() => controller.GetHubOrders(hub.HubId)) ?? new List<Order>();
                ordersHubId = hub.HubId;
            }

            List<Order> orders = hubOrders;
            List<Order> unfinished = orders.Where(o => o.Status is OrderStatus.Pending or OrderStatus.Accepted or OrderStatus.Preparing or OrderStatus.Ready or OrderStatus.PickedUp).ToList();

            Header(c, Lang.T("Chi tiết hub", "Hub Details"), Lang.T("Xem và quản lý thông tin chi tiết của hub.", "View and manage detailed information of a hub."), null, OpenHubs, -10);
            UserCluster(c);

            c.Draw(g =>
            {
                Ui.Card(g, c.R(297, 172, 1222, 222), 16f);
                Ui.Photo(g, Ui.HubImage(hub.ImagePath), c.R(308, 193, 243, 184), 12f);
                Ui.Text(g, hub.HubId + " – " + hub.Name, Ui.Bold(30), Ui.Navy, c.R(575, 200, 220, 46), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                Ui.Badge(g, Labels.HubStatus(hub.Status), Labels.HubColors(hub.Status), c.X(802), c.Y(225), 40f, 19f, null, true);
                ContactRow(g, c, "pin", 580, 258, hub.Address, 350);
                ContactRow(g, c, "phone", 580, 298, hub.Phone ?? "–", 350);
                ContactRow(g, c, "mail2", 580, 340, hub.Email ?? "–", 350);
                c.VLine(g, Ui.Divider, 952, 190, 376);
                StatBox(g, c, 976, 194, 280, "kcap", Lang.T("Công suất bếp", "Kitchen Capacity"), hub.KitchenCapacity + Lang.T(" đơn", " orders"), 80f);
                StatBox(g, c, 976, 290, 280, "kact", Lang.T("Đơn đang xử lý", "Active Orders"), details.ActiveOrderCount + Lang.T(" đơn", " orders"), 80f);
                c.VLine(g, Ui.Divider, 1282, 190, 376);
            });

            bool archived = hub.Status == HubStatus.Archived;
            Btn edit = c.Add(new Btn { Style = BtnStyle.Outline, Text = Lang.T("Sửa hub", "Edit Hub"), IconName = "pencil", IconSize = 26f, FontPx = 20f, Radius = 10f, Enabled = !archived }, 1309, 214, 186, 56);
            edit.Click += (s, e) => OpenEdit(hub);
            Btn close = c.Add(new Btn
            {
                Style = hub.Status == HubStatus.Closing ? BtnStyle.Neutral : BtnStyle.Warning,
                Text = hub.Status == HubStatus.Closing ? Lang.T("Lưu trữ hub", "Archive Hub") : Lang.T("Đóng hub", "Close Hub"),
                IconName = hub.Status == HubStatus.Closing ? "archive" : "power",
                IconSize = 26f,
                FontPx = 20f,
                Radius = 10f,
                Enabled = !archived
            }, 1309, 301, 186, 56);
            close.Click += (s, e) => RequestClose(hub.HubId);

            (string Icon, string Text)[] tabs =
            {
                ("tab_overview", Lang.T("Tổng quan", "Overview")),
                ("tab_capacity", Lang.T("Công suất", "Capacity")),
                ("tab_orders", Lang.T("Đơn đang xử lý", "Active Orders")),
                ("tab_history", Lang.T("Lịch sử", "History"))
            };
            float[] tabX = { 297, 530, 768, 1030 };
            float[] tabW = { 227, 220, 245, 190 };

            for (int i = 0; i < tabs.Length; i++)
            {
                int index = i;
                Btn tab = c.Add(new Btn { Style = detailTab == i ? BtnStyle.TabActive : BtnStyle.Tab, Text = tabs[i].Text, IconName = tabs[i].Icon, IconSize = 32f, FontPx = 21f, Bold = detailTab == i, Radius = 12f }, tabX[i], 416, tabW[i], 60);
                tab.Click += (s, e) =>
                {
                    detailTab = index;
                    Rebuild();
                };
            }

            switch (detailTab)
            {
                case 1:
                    RenderCapacityTab(c, hub, details);
                    break;
                case 2:
                    RenderOrdersTab(c, unfinished, Lang.T("Đơn chưa hoàn tất", "Unfinished orders"), Lang.T("Không có đơn chưa hoàn tất.", "No unfinished orders."));
                    break;
                case 3:
                    RenderOrdersTab(c, orders, Lang.T("Lịch sử đơn hàng", "Order history"), Lang.T("Hub chưa có đơn hàng.", "This hub has no orders."));
                    break;
                default:
                    RenderOverviewTab(c, hub, details, unfinished);
                    break;
            }
        }

        private void RenderOverviewTab(Canvas c, Hub hub, HubDetails details, List<Order> unfinished)
        {
            c.Draw(g =>
            {
                Ui.Card(g, c.R(297, 500, 547, 440), 16f);
                Ui.Icon(g, "sec_doc", c.R(322, 512, 32, 36), Ui.Blue);
                Ui.Text(g, Lang.T("Thông tin chung", "General Information"), Ui.Bold(23), Ui.Navy, c.R(371, 510, 420, 40));

                (string Label, string Value, float Height)[] rows =
                {
                    (Lang.T("Mã hub", "Hub ID"), hub.HubId, 44),
                    (Lang.T("Tên hub", "Hub Name"), hub.Name, 44),
                    (Lang.T("Địa chỉ", "Address"), hub.Address, 44),
                    (Lang.T("Điện thoại", "Phone"), hub.Phone ?? "–", 44),
                    ("Email", hub.Email ?? "–", 44),
                    (Lang.T("Trạng thái", "Status"), string.Empty, 50),
                    (Lang.T("Mô tả", "Description"), hub.Description ?? "–", 80)
                };

                float top = 566;

                foreach ((string label, string value, float height) in rows)
                {
                    Ui.Fill(g, c.R(323, top, 177, height), 0f, Ui.Hex("#F3F7FC"));
                    Ui.Text(g, label, Ui.F(19), Ui.Ink, c.R(341, top, 160, height));

                    if (string.IsNullOrEmpty(value))
                    {
                        Ui.Badge(g, Labels.HubStatus(hub.Status), Labels.HubColors(hub.Status), c.X(528), c.Y(top + height / 2f), 36f, 19f, null, true);
                    }
                    else if (height > 60)
                    {
                        Ui.Wrap(g, value, Ui.F(19), Ui.Ink, c.R(528, top + 12, 290, height - 12));
                    }
                    else
                    {
                        Ui.Text(g, value, Ui.F(19), Ui.Ink, c.R(528, top, 290, height), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                    }

                    c.HLine(g, Ui.Divider, 323, 818, top + height);
                    top += height;
                }

                CapacityCard(g, c, hub, details.ActiveOrderCount, 866, 500, 652);

                Ui.Card(g, c.R(866, 636, 652, 304), 16f);
                Ui.Icon(g, "sec_clipboard", c.R(894, 650, 32, 36), Ui.Blue);
                Ui.Text(g, Lang.T("Đơn đang xử lý hiện tại", "Current Active Orders"), Ui.Bold(23), Ui.Navy, c.R(946, 646, 420, 40));
                Ui.Fill(g, c.R(888, 700, 608, 36), 6f, Ui.Hex("#EAF3FD"));
                Ui.Center(g, Lang.T("Mã đơn", "Order ID"), Ui.F(18), Ui.Ink, c.R(888, 700, 135, 36));
                Ui.Center(g, Lang.T("Thời gian đặt", "Placed Time"), Ui.F(18), Ui.Ink, c.R(1040, 700, 200, 36));
                Ui.Center(g, Lang.T("Trạng thái", "Status"), Ui.F(18), Ui.Ink, c.R(1290, 700, 190, 36));

                List<Order> shown = unfinished.OrderByDescending(o => o.PlacedAt).Take(4).ToList();

                if (shown.Count == 0)
                {
                    Ui.Center(g, Lang.T("Không có đơn chưa hoàn tất.", "No unfinished orders."), Ui.F(19), Ui.Muted, c.R(888, 760, 608, 60));
                }

                for (int i = 0; i < shown.Count; i++)
                {
                    float y = 738 + i * 46;
                    Ui.Center(g, shown[i].OrderId, Ui.Semi(19), Ui.Hex("#1453B8"), c.R(888, y, 135, 46));
                    Ui.Center(g, Labels.DateTimeText(shown[i].PlacedAt), Ui.F(18), Ui.Ink, c.R(1040, y, 200, 46));
                    Ui.Badge(g, Labels.Status(shown[i].Status), Labels.StatusColors(shown[i].Status), c.X(1302), c.Y(y + 23), 36f, 17f, Labels.StatusIcon(shown[i].Status), false, 160f);

                    if (i < shown.Count - 1)
                    {
                        c.HLine(g, Ui.Divider, 888, 1496, y + 46);
                    }
                }
            });

            Btn viewAll = c.Add(new Btn { Style = BtnStyle.Link, Text = Lang.T("Xem tất cả", "View All"), Glyph = Glyph.ChevronRight, IconSize = 16f, FontPx = 18f, Bold = false }, 1370, 652, 130, 36);
            viewAll.Click += (s, e) =>
            {
                detailTab = 2;
                Rebuild();
            };
        }

        private void RenderCapacityTab(Canvas c, Hub hub, HubDetails details)
        {
            c.Draw(g =>
            {
                CapacityCard(g, c, hub, details.ActiveOrderCount, 297, 500, 1222);
                Ui.Card(g, c.R(297, 636, 1222, 304), 16f);
                StatBox(g, c, 330, 664, 360, "kcap", Lang.T("Công suất bếp", "Kitchen Capacity"), hub.KitchenCapacity + Lang.T(" đơn", " orders"));
                StatBox(g, c, 720, 664, 360, "kact", Lang.T("Đơn đang dùng công suất", "Active kitchen orders"), details.ActiveOrderCount + Lang.T(" đơn", " orders"));
                StatBox(g, c, 1110, 664, 380, "sec_clipboard", Lang.T("Đơn chưa hoàn tất", "Unfinished orders"), details.UnfinishedOrderCount + Lang.T(" đơn", " orders"), 100f, false);
                Ui.Wrap(g, Lang.T("• Đơn đang dùng công suất = Chờ xác nhận + Đã nhận đơn + Đang chuẩn bị (A02). Khi đạt công suất, hub tạm ngừng nhận đơn mới.\n• Đơn chưa hoàn tất = thêm Sẵn sàng và Đã lấy hàng (A16). Hub đang đóng chỉ được lưu trữ khi không còn đơn chưa hoàn tất.",
                    "• Active kitchen orders = Pending + Accepted + Preparing (A02). At capacity, the hub temporarily stops accepting new orders.\n• Unfinished orders also include Ready and Picked Up (A16). A closing hub can be archived only when none remain."),
                    Ui.F(19), Ui.Gray, c.R(330, 800, 1160, 120));
            });
        }

        private void RenderOrdersTab(Canvas c, List<Order> orders, string title, string empty)
        {
            c.Draw(g =>
            {
                Ui.Card(g, c.R(297, 500, 1222, 440), 16f);
                Ui.Icon(g, "sec_clipboard", c.R(325, 514, 32, 36), Ui.Blue);
                Ui.Text(g, title + " (" + orders.Count + ")", Ui.Bold(23), Ui.Navy, c.R(371, 510, 600, 40));
            });

            Table<Order> table = c.Add(new Table<Order> { HeaderHeight = 44f, RowHeight = 52f, HeaderFontPx = 18f, HeaderRadius = 8f, EmptyText = empty }, 318, 560, 1180, 366);
            table.Columns.Add(new Column<Order>(Lang.T("Mã đơn", "Order ID"), 160, (g, r, o) => Grid.Cell(g, r, o.OrderId, Ui.Semi(19), Ui.Hex("#1453B8"))));
            table.Columns.Add(new Column<Order>(Lang.T("Thời gian đặt", "Placed Time"), 220, (g, r, o) => Grid.Cell(g, r, Labels.DateTimeText(o.PlacedAt), Ui.F(18), Ui.Ink)));
            table.Columns.Add(new Column<Order>(Lang.T("Khách hàng", "Customer"), 160, (g, r, o) => Grid.Cell(g, r, o.CustomerId, Ui.F(18), Ui.Ink)));
            table.Columns.Add(new Column<Order>(Lang.T("Tổng tiền", "Total"), 200, (g, r, o) => Grid.Cell(g, r, Labels.Money(o.TotalAmount), Ui.F(18), Ui.Ink, HorizontalAlignment.Right)));
            table.Columns.Add(new Column<Order>(Lang.T("Trạng thái", "Status"), 440, (g, r, o) =>
                Ui.Badge(g, Labels.Status(o.Status), Labels.StatusColors(o.Status), r.X + Ui.S(60), r.Y + r.Height / 2, 36f, 17f, Labels.StatusIcon(o.Status), false, 180f)));
            table.SetRows(orders);
        }

        private static void CapacityCard(Graphics g, Canvas c, Hub hub, int active, float x, float y, float w)
        {
            Ui.Card(g, c.R(x, y, w, 120), 16f);
            Ui.Icon(g, "tab_capacity", c.R(x + 26, y + 14, 38, 36), Ui.Blue);
            Ui.Text(g, Lang.T("Công suất bếp", "Kitchen Capacity"), Ui.Bold(23), Ui.Navy, c.R(x + 80, y + 10, 400, 40));
            Ui.Right(g, active + " / " + hub.KitchenCapacity + Lang.T(" đơn", " orders"), Ui.F(20), Ui.Ink, c.R(x + w - 300, y + 52, 262, 32));
            decimal ratio = hub.KitchenCapacity > 0 ? (decimal)active / hub.KitchenCapacity : 0m;
            Charts.Progress(g, c.R(x + 32, y + 86, w - 70, 16), ratio, ratio >= 1m ? Ui.Hex("#D98A1C") : Ui.Hex("#1E88E5"));
        }

        private static void ContactRow(Graphics g, Canvas c, string icon, float x, float y, string text, float width)
        {
            Ui.Icon(g, icon, c.R(x, y + 4, 28, 28), Ui.Hex("#4B5A72"));
            Ui.Text(g, text, Ui.F(19), Ui.Ink, c.R(x + 44, y, width, 36), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }

        private static void StatBox(Graphics g, Canvas c, float x, float y, float w, string icon, string label, string value, float h = 100f, bool picture = true)
        {
            Ui.Fill(g, c.R(x, y, w, h), 12f, Ui.Hex("#EDF4FC"));

            if (picture)
            {
                Ui.Picture(g, "c_" + icon + ".png", c.R(x + 24, y + h / 2 - 26, 56, 52));
            }
            else
            {
                Ui.Icon(g, icon, c.R(x + 30, y + h / 2 - 20, 40, 40), Ui.Blue);
            }

            Ui.Text(g, label, Ui.F(18), Ui.Ink, c.R(x + 96, y + h / 2 - 34, w - 106, 28));
            Ui.Text(g, value, Ui.Bold(25), Ui.Navy, c.R(x + 96, y + h / 2 - 4, w - 106, 38));
        }

        private void OpenEdit(Hub hub)
        {
            Dialogs.Overlay(this, 768f, 696f, (d, close) =>
            {
                d.Draw(g =>
                {
                    Ui.Fill(g, d.R(24, 20, 68, 66), 14f, Ui.Hex("#E6F0FB"));
                    Ui.Icon(g, "sec_store", d.R(38, 36, 40, 34), Ui.Blue);
                    Ui.Text(g, Lang.T("Sửa hub", "Edit Hub"), Ui.Bold(34), Ui.Navy, d.R(118, 14, 400, 50));
                    Ui.Text(g, Lang.T("Cập nhật thông tin hub.", "Update hub information."), Ui.F(21), Ui.Gray, d.R(118, 62, 500, 32));
                    Ui.Fill(g, d.R(24, 124, 697, 430), 16f, Color.White, Ui.Hex("#DCE6F1"), 1.2f);
                    DialogLabel(g, d, "Hub ID", 152, false);
                    DialogLabel(g, d, Lang.T("Tên hub", "Hub Name"), 218, true);
                    DialogLabel(g, d, Lang.T("Địa chỉ", "Address"), 284, true);
                    DialogLabel(g, d, Lang.T("Công suất bếp", "Kitchen Capacity"), 350, true);
                    Ui.Text(g, hub.Status == HubStatus.Closing ? Lang.T("Hub đang đóng: không được đổi công suất.", "Closing hub: capacity cannot be changed.") : Lang.T("Phải là số nguyên dương.", "Must be a positive integer."), Ui.F(17), Ui.Gray, d.R(261, 392, 440, 26));
                    Ui.Text(g, Lang.T("Trạng thái hiện tại", "Current Status"), Ui.Semi(22), Ui.Navy, d.R(50, 446, 200, 40));
                    Ui.Badge(g, Labels.HubStatus(hub.Status), Labels.HubColors(hub.Status), d.X(258), d.Y(467), 40f, 20f);
                    Ui.Wrap(g, Lang.T("Trạng thái chỉ được thay đổi bằng thao tác Đóng hub / Lưu trữ hub.", "Status can only be changed by the Close Hub / Archive Hub action."), Ui.F(16), Ui.Gray, d.R(261, 492, 430, 44));
                });

                Btn x = d.Add(new Btn { Style = BtnStyle.Outline, Glyph = Glyph.Cross, Radius = 8f, IconSize = 18f }, 675, 20, 46, 46);
                Input id = d.Add(new Input(null, fontPx: 20f) { Text = hub.HubId }, 256, 146, 440, 46);
                id.ReadOnlyLook = true;
                Input name = d.Add(new Input(null, fontPx: 20f) { Text = hub.Name }, 256, 212, 440, 46);
                Input address = d.Add(new Input("pin", fontPx: 20f) { Text = hub.Address }, 256, 278, 440, 46);
                NumberBox capacity = d.Add(new NumberBox(20f) { Value = hub.KitchenCapacity }, 258, 344, 438, 46);
                capacity.ReadOnlyLook = hub.Status != HubStatus.Active;
                Btn cancel = d.Add(new Btn { Style = BtnStyle.Outline, Text = Lang.T("Hủy", "Cancel"), Glyph = Glyph.Cross, IconSize = 18f, FontPx = 20f, Radius = 8f }, 306, 586, 162, 54);
                Btn save = d.Add(new Btn { Style = BtnStyle.Primary, Text = Lang.T("Lưu thay đổi", "Save Changes"), IconName = "save", IconSize = 26f, FontPx = 20f, Radius = 8f, IconColor = Color.White }, 486, 586, 235, 54);

                void Cancel()
                {
                    close();
                    Toast.Show(this, Lang.T("Không có thay đổi nào được thực hiện.", "No changes made."), ToastKind.Info);
                }

                x.Click += (s, e) => Cancel();
                cancel.Click += (s, e) => Cancel();
                save.Click += (s, e) =>
                {
                    bool valid = true;

                    if (string.IsNullOrWhiteSpace(name.Text))
                    {
                        name.Error = true;
                        valid = false;
                    }

                    if (string.IsNullOrWhiteSpace(address.Text))
                    {
                        address.Error = true;
                        valid = false;
                    }

                    if (capacity.Value is null or <= 0)
                    {
                        capacity.Error = true;
                        valid = false;
                    }

                    if (!valid)
                    {
                        Toast.Show(this, Lang.T("Vui lòng kiểm tra các trường bắt buộc.", "Please check the required fields."), ToastKind.Error);
                        return;
                    }

                    HubData data = new HubData(name.Text, address.Text, capacity.Value ?? 0);
                    close();
                    SubmitUpdate(hub.HubId, data);
                };
            });
        }

        private static void DialogLabel(Graphics g, Canvas c, string text, float y, bool required)
        {
            Font font = Ui.Semi(22);
            Ui.Text(g, text, font, Ui.Navy, c.R(50, y - 8, 200, 40));

            if (required)
            {
                Ui.Text(g, "*", font, Ui.Red, new Rectangle(c.X(50) + Ui.Width(text, font) + Ui.S(6), c.Y(y - 10), Ui.S(20), Ui.S(40)));
            }
        }

        private void RenderCreate(Canvas c)
        {
            Header(c, Lang.T("Tạo hub", "Create Hub"), Lang.T("Thêm hub mới vào hệ thống.", "Add a new hub to the system."), null, () =>
            {
                draft = new CreateDraft();
                Toast.Show(this, Lang.T("Không có thay đổi nào được thực hiện.", "No changes made."), ToastKind.Info);
                OpenHubs();
            }, -12, 40f);
            UserCluster(c);

            c.Draw(g =>
            {
                Ui.Card(g, c.R(299, 184, 688, 670), 16f);
                Ui.Icon(g, "sec_store", c.R(324, 198, 44, 38), Ui.Blue);
                Ui.Text(g, Lang.T("Thông tin hub", "Hub Information"), Ui.Bold(26), Ui.Navy, c.R(386, 196, 500, 44));
                c.HLine(g, Ui.Divider, 320, 966, 250);
                FieldLabel(g, c, Lang.T("Mã hub", "Hub ID"), 290, true);
                Ui.Text(g, Lang.T("Định dạng: H01, H02, ...", "Format: H01, H02, ..."), Ui.F(17), Ui.Gray, c.R(479, 320, 480, 26));
                FieldLabel(g, c, Lang.T("Tên hub", "Hub Name"), 386, true);
                FieldLabel(g, c, Lang.T("Địa chỉ", "Address"), 454, true);
                FieldLabel(g, c, Lang.T("Điện thoại", "Phone"), 519, true);
                FieldLabel(g, c, "Email", 580, true);
                FieldLabel(g, c, Lang.T("Mô tả", "Description"), 640, false);
                FieldLabel(g, c, Lang.T("Trạng thái", "Status"), 793, true);

                float statusX = 481;

                foreach (HubStatus status in new[] { HubStatus.Active, HubStatus.Closing, HubStatus.Archived })
                {
                    Radio(g, c, statusX, 780, status == HubStatus.Active, status == HubStatus.Active);
                    int width = Ui.Badge(g, Labels.HubStatus(status), Labels.HubColors(status), c.X(statusX + 36), c.Y(796), 36f, 17f);
                    statusX += 36 + width / Ui.KX + 18;
                }

                Ui.Text(g, Lang.T("Hub mới luôn được tạo ở trạng thái Hoạt động. Đổi trạng thái sau khi tạo.", "A new hub always starts as Active. Change the status after creating it."), Ui.F(16), Ui.Gray, c.R(481, 820, 480, 26));

                Ui.Card(g, c.R(1013, 184, 500, 228), 16f);
                Ui.Icon(g, "sec_hat", c.R(1030, 198, 44, 38), Ui.Blue);
                Ui.Text(g, Lang.T("Công suất bếp", "Kitchen Capacity"), Ui.Bold(26), Ui.Navy, c.R(1089, 196, 400, 44));
                c.HLine(g, Ui.Divider, 1034, 1492, 250);
                FieldLabel(g, c, Lang.T("Số đơn bếp tối đa", "Maximum kitchen orders"), 282, true, 1037);
                Ui.Text(g, Lang.T("Số đơn tối đa có thể xử lý đồng thời tại hub.", "Maximum orders the hub can handle at the same time."), Ui.F(17), Ui.Gray, c.R(1037, 362, 460, 28));

                Ui.Card(g, c.R(1013, 437, 500, 417), 16f);
                Ui.Icon(g, "sec_image", c.R(1038, 452, 40, 36), Ui.Blue);
                Ui.Text(g, Lang.T("Ảnh hub", "Hub Image"), Ui.Bold(26), Ui.Navy, c.R(1093, 448, 400, 44));
                c.HLine(g, Ui.Divider, 1034, 1492, 500);
                Rectangle imageBox = c.R(1038, 520, 454, 242);

                Image? preview = draft.ImageFile == null ? null : Ui.FileImage(draft.ImageFile);

                if (preview != null)
                {
                    Ui.Photo(g, preview, imageBox, 14f);
                }
                else
                {
                    Ui.Fill(g, imageBox, 14f, Ui.Hex("#F3F7FC"), Ui.Hex("#C9D8E8"), 1.4f);
                    Ui.Icon(g, "sec_image", c.R(1225, 590, 80, 70), Ui.Hex("#9FB5CE"));
                    Ui.Center(g, Lang.T("Chưa chọn ảnh", "No image selected"), Ui.F(18), Ui.Muted, c.R(1038, 670, 454, 30));
                }

                Ui.Text(g, Lang.T("JPG/PNG, tối đa 5 MB", "JPG/PNG, max 5 MB"), Ui.F(17), Ui.Gray, c.R(1284, 788, 220, 30));
            });

            Input id = c.Add(new Input(null, fontPx: 20f) { Text = draft.HubId }, 479, 271, 483, 46);
            Input name = c.Add(new Input(null, fontPx: 20f) { Placeholder = "Hub Q.10", Text = draft.Name }, 479, 367, 483, 46);
            Input address = c.Add(new Input("pin", fontPx: 20f) { Placeholder = Lang.T("Số nhà, đường, quận, TP.HCM", "Street, district, Ho Chi Minh City"), Text = draft.Address }, 480, 432, 483, 48);
            Input phone = c.Add(new Input("phone", fontPx: 20f) { Placeholder = "028 3862 7788", Text = draft.Phone }, 480, 498, 483, 46);
            Input email = c.Add(new Input("mail2", fontPx: 20f) { Placeholder = "hub@saigonbite.vn", Text = draft.Email }, 481, 560, 483, 46);
            Input description = c.Add(new Input(null, false, true, 200, 20f) { Text = draft.Description }, 480, 624, 483, 118);
            NumberBox capacity = c.Add(new NumberBox(20f) { Text = draft.Capacity }, 1037, 310, 453, 46);

            id.TextChanged += (s, e) => draft.HubId = id.Text;
            name.TextChanged += (s, e) => draft.Name = name.Text;
            address.TextChanged += (s, e) => draft.Address = address.Text;
            phone.TextChanged += (s, e) => draft.Phone = phone.Text;
            email.TextChanged += (s, e) => draft.Email = email.Text;
            description.TextChanged += (s, e) => draft.Description = description.Text;
            capacity.TextChanged += (s, e) => draft.Capacity = capacity.Text;

            if (draft.ImageFile != null)
            {
                Btn removeImage = c.Add(new Btn { Style = BtnStyle.Outline, IconName = "trash", IconSize = 24f, Radius = 23f, IconColor = Ui.Red }, 1436, 532, 46, 46);
                removeImage.Click += (s, e) =>
                {
                    draft.ImageFile = null;
                    Rebuild();
                };
            }

            Btn choose = c.Add(new Btn { Style = BtnStyle.Outline, Text = Lang.T("Chọn ảnh", "Choose Image"), IconName = "upload", IconSize = 26f, FontPx = 20f, Radius = 8f }, 1038, 781, 224, 48);
            choose.Click += (s, e) => ChooseImage();

            Btn cancel = c.Add(new Btn { Style = BtnStyle.Outline, Text = Lang.T("Hủy", "Cancel"), Glyph = Glyph.Cross, IconSize = 20f, FontPx = 21f, Radius = 8f }, 1083, 900, 176, 58);
            cancel.Click += (s, e) =>
            {
                draft = new CreateDraft();
                Toast.Show(this, Lang.T("Không có thay đổi nào được thực hiện.", "No changes made."), ToastKind.Info);
                OpenHubs();
            };

            Btn create = c.Add(new Btn { Style = BtnStyle.Primary, Text = Lang.T("Tạo hub", "Create Hub"), IconName = "save", IconSize = 28f, FontPx = 21f, Radius = 8f, IconColor = Color.White }, 1286, 900, 227, 58);
            create.Click += (s, e) =>
            {
                bool valid = true;
                valid &= Require(id, System.Text.RegularExpressions.Regex.IsMatch(id.Text.Trim().ToUpperInvariant(), "^H\\d{2,8}$"));
                valid &= Require(name, !string.IsNullOrWhiteSpace(name.Text));
                valid &= Require(address, !string.IsNullOrWhiteSpace(address.Text));
                valid &= Require(phone, !string.IsNullOrWhiteSpace(phone.Text));
                valid &= Require(email, email.Text.Contains('@') && email.Text.Contains('.'));
                valid &= Require(capacity, capacity.Value is > 0);

                if (!valid)
                {
                    Toast.Show(this, Lang.T("Vui lòng kiểm tra các trường được đánh dấu đỏ.", "Please check the fields marked in red."), ToastKind.Error);
                    return;
                }

                string? imageName = null;

                if (draft.ImageFile != null)
                {
                    imageName = SaveImage(id.Text.Trim().ToUpperInvariant(), draft.ImageFile);

                    if (imageName == null)
                    {
                        return;
                    }
                }

                SubmitNewHub(new HubData(name.Text, address.Text, capacity.Value ?? 0, id.Text, phone.Text, email.Text, description.Text, imageName));
            };
        }

        private static bool Require(Input input, bool condition)
        {
            input.Error = !condition;
            return condition;
        }

        private void ChooseImage()
        {
            using OpenFileDialog dialog = new OpenFileDialog
            {
                Filter = "JPG/PNG|*.jpg;*.jpeg;*.png",
                Title = Lang.T("Chọn ảnh hub", "Choose hub image")
            };

            if (dialog.ShowDialog(this) != DialogResult.OK)
            {
                return;
            }

            FileInfo info = new FileInfo(dialog.FileName);

            if (info.Length > MaxImageBytes)
            {
                Toast.Show(this, Lang.T("Ảnh vượt quá 5 MB.", "The image is larger than 5 MB."), ToastKind.Error);
                return;
            }

            draft.ImageFile = dialog.FileName;
            Rebuild();
        }

        private string? SaveImage(string hubId, string sourceFile)
        {
            try
            {
                Directory.CreateDirectory(Ui.HubImageDirectory);
                string fileName = hubId + "_" + DateTime.Now.ToString("yyyyMMddHHmmss") + Path.GetExtension(sourceFile).ToLowerInvariant();
                File.Copy(sourceFile, Path.Combine(Ui.HubImageDirectory, fileName), true);
                return fileName;
            }
            catch (IOException)
            {
                Toast.Show(this, Lang.T("Không lưu được ảnh hub.", "The hub image could not be saved."), ToastKind.Error);
                return null;
            }
            catch (UnauthorizedAccessException)
            {
                Toast.Show(this, Lang.T("Không có quyền lưu ảnh hub.", "No permission to save the hub image."), ToastKind.Error);
                return null;
            }
        }

        private static void RemoveImage(string? fileName)
        {
            if (string.IsNullOrEmpty(fileName))
            {
                return;
            }

            try
            {
                File.Delete(Path.Combine(Ui.HubImageDirectory, fileName));
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }

        private static void FieldLabel(Graphics g, Canvas c, string text, float y, bool required, float x = 323)
        {
            Font font = Ui.F(21);
            Ui.Text(g, text, font, Ui.Ink, c.R(x, y - 16, 300, 34));

            if (required)
            {
                Ui.Text(g, "*", Ui.Bold(21), Ui.Red, new Rectangle(c.X(x) + Ui.Width(text, font) + Ui.S(8), c.Y(y - 20), Ui.S(20), Ui.S(34)));
            }
        }

        private static void Radio(Graphics g, Canvas c, float x, float y, bool selected, bool enabled)
        {
            Rectangle r = c.R(x, y, 30, 30);
            Ui.Dot(g, Color.White, r);

            using (Pen pen = new Pen(selected ? Ui.Blue : enabled ? Ui.Hex("#8E9BAD") : Ui.Hex("#C3CCD8"), 1.6f * Ui.K))
            {
                g.DrawEllipse(pen, r);
            }

            if (selected)
            {
                Ui.Dot(g, Ui.Blue, Rectangle.Inflate(r, -Ui.S(7), -Ui.S(7)));
            }
        }

        private void RenderDashboard(Canvas c)
        {
            AdminHeader(c, Lang.T("Tổng quan", "Dashboard"), Lang.T("Tình hình hub và công suất bếp hiện tại.", "Current hubs and kitchen capacity overview."), "c_hdr_hub.png");
            int active = hubs.Count(h => h.Status == HubStatus.Active);
            int closing = hubs.Count(h => h.Status == HubStatus.Closing);
            int archived = hubs.Count(h => h.Status == HubStatus.Archived);
            int activeOrders = hubs.Sum(h => h.ActiveOrderCount);
            int capacity = hubs.Where(h => h.Status == HubStatus.Active).Sum(h => h.KitchenCapacity);

            c.Draw(g =>
            {
                (string Label, string Value, Color Back, Color Fore)[] cards =
                {
                    (Lang.T("Tổng số hub", "Total hubs"), hubs.Count.ToString(), Ui.Hex("#EAF4FE"), Ui.Hex("#1462B8")),
                    (Labels.HubStatus(HubStatus.Active), active.ToString(), Ui.Hex("#E9F6ED"), Ui.Hex("#1E7B34")),
                    (Labels.HubStatus(HubStatus.Closing), closing.ToString(), Ui.Hex("#FFF6E3"), Ui.Hex("#B7791F")),
                    (Labels.HubStatus(HubStatus.Archived), archived.ToString(), Ui.Hex("#F0F2F6"), Ui.Hex("#4B5563"))
                };

                for (int i = 0; i < cards.Length; i++)
                {
                    float x = 300 + i * 305;
                    Ui.Card(g, c.R(x, 190, 290, 130), 16f, cards[i].Back, Ui.Hex("#DCE8F4"));
                    Ui.Text(g, cards[i].Label, Ui.Semi(20), Ui.Ink, c.R(x + 24, 206, 250, 30));
                    Ui.Text(g, cards[i].Value, Ui.Bold(44), cards[i].Fore, c.R(x + 24, 240, 250, 60));
                }

                Ui.Card(g, c.R(300, 345, 1215, 590), 16f);
                Ui.Icon(g, "tab_capacity", c.R(326, 362, 38, 36), Ui.Blue);
                Ui.Text(g, Lang.T("Công suất bếp hiện tại theo hub", "Current kitchen workload by hub"), Ui.Bold(24), Ui.Navy, c.R(378, 358, 700, 42));
                Ui.Right(g, Lang.T("Tổng: ", "Total: ") + activeOrders + " / " + capacity + Lang.T(" đơn (hub hoạt động)", " orders (active hubs)"), Ui.F(19), Ui.Gray, c.R(900, 358, 590, 42));

                List<Hub> list = hubs.Where(h => h.Status != HubStatus.Archived).ToList();

                for (int i = 0; i < list.Count; i++)
                {
                    Hub hub = list[i];
                    float y = 424 + i * 82;
                    decimal ratio = hub.KitchenCapacity > 0 ? (decimal)hub.ActiveOrderCount / hub.KitchenCapacity : 0m;
                    Ui.Text(g, hub.HubId + " – " + hub.Name, Ui.Semi(20), Ui.Ink, c.R(330, y, 300, 34));
                    Ui.Badge(g, Labels.HubStatus(hub.Status), Labels.HubColors(hub.Status), c.X(640), c.Y(y + 17), 34f, 16f, null, true);
                    Ui.Right(g, hub.ActiveOrderCount + " / " + hub.KitchenCapacity + "  (" + Labels.Number(ratio * 100m) + "%)", Ui.F(19), Ui.Ink, c.R(1200, y, 290, 34));
                    Charts.Progress(g, c.R(330, y + 44, 1160, 14), ratio, ratio >= 1m ? Ui.Hex("#D98A1C") : Ui.Hex("#1E88E5"));
                }
            });
        }

        private void RenderUsers(Canvas c, List<User> users)
        {
            AdminHeader(c, Lang.T("Người dùng", "Users"), Lang.T("Danh sách tài khoản trong hệ thống (chỉ xem).", "Accounts in the system (read-only)."), "c_hdr_hub.png");
            c.Draw(g =>
            {
                Ui.Card(g, c.R(296, 190, 1222, 750), 18f);
                Ui.Text(g, Lang.T("Thêm, sửa và vô hiệu hóa tài khoản thuộc chức năng quản lý tài khoản (ngoài phạm vi dự án).",
                    "Creating, editing and deactivating accounts belongs to account maintenance (outside the project scope)."), Ui.F(17), Ui.Muted, c.R(320, 896, 1180, 30));
            });

            Table<User> table = c.Add(new Table<User> { HeaderHeight = 58f, RowHeight = 62f }, 296, 190, 1222, 690);
            table.Columns.Add(new Column<User>(Lang.T("Mã", "ID"), 110, (g, r, u) => Grid.Cell(g, r, u.UserId, Ui.Bold(19), Ui.Hex("#1453B8"), HorizontalAlignment.Left, 24)));
            table.Columns.Add(new Column<User>(Lang.T("Họ tên", "Name"), 250, (g, r, u) => Grid.Cell(g, r, u.Name, Ui.F(19), Ui.Ink)));
            table.Columns.Add(new Column<User>("Email", 330, (g, r, u) => Grid.Cell(g, r, u.Email, Ui.F(18), Ui.Ink)));
            table.Columns.Add(new Column<User>(Lang.T("Vai trò", "Role"), 190, (g, r, u) => Grid.Cell(g, r, Labels.Role(u.Role), Ui.F(18), Ui.Ink)));
            table.Columns.Add(new Column<User>("Hub", 160, (g, r, u) => Grid.Cell(g, r, u is KitchenStaff k ? k.HubId : "–", Ui.F(18), Ui.Ink)));
            table.Columns.Add(new Column<User>(Lang.T("Trạng thái", "Status"), 182, (g, r, u) =>
                Ui.Badge(g, u.IsActive ? Lang.T("Hoạt động", "Active") : Lang.T("Vô hiệu hóa", "Deactivated"), u.IsActive ? Labels.HubColors(HubStatus.Active) : Labels.HubColors(HubStatus.Archived), r.X + Ui.S(10), r.Y + r.Height / 2, 36f, 16f, null, true)));
            table.SetRows(users);
        }

        private sealed class CreateDraft
        {
            public string HubId { get; set; } = string.Empty;
            public string Name { get; set; } = string.Empty;
            public string Address { get; set; } = string.Empty;
            public string Phone { get; set; } = string.Empty;
            public string Email { get; set; } = string.Empty;
            public string Description { get; set; } = string.Empty;
            public string Capacity { get; set; } = string.Empty;
            public string? ImageFile { get; set; }
        }
    }
}
