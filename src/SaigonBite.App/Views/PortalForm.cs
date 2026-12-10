using System.Runtime.InteropServices;
using SaigonBite.Common;
using SaigonBite.Controllers;
using SaigonBite.DataAccess;
using SaigonBite.Domain;
using SaigonBite.Views.Controls;

namespace SaigonBite.Views
{
    public record NavItem(string Key, string Icon, Func<string> Text, Action Open);

    public record BellItem(string Title, string Detail, DateTime? Time);

    public class PortalForm : Form
    {
        private const int WmNcLButtonDown = 0xA1;
        private const int HtCaption = 0x2;
        private const int WmSetRedraw = 0x000B;

        private readonly Canvas titleBar = new Canvas();
        private readonly Canvas sidebar = new Canvas();
        private readonly Canvas content = new Canvas();
        private readonly ProfileController profileController = new ProfileController(new UserRepository(), Ui.AvatarDirectory);
        private Action<Canvas>? page;
        private string pageTitle = string.Empty;
        private bool building;
        private User? currentUser;
        private List<BellItem>? bellItems;

        public PortalForm()
        {
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Ui.MainTop;
            DoubleBuffered = true;
            KeyPreview = true;
            AutoScaleMode = AutoScaleMode.None;

            string iconPath = Path.Combine(Ui.AssetDirectory, "app.ico");

            if (File.Exists(iconPath))
            {
                Icon = new Icon(iconPath);
            }

            MinimumSize = new Size(960, 640);
            content.Background = (g, r) =>
            {
                using System.Drawing.Drawing2D.LinearGradientBrush brush = new System.Drawing.Drawing2D.LinearGradientBrush(new Rectangle(0, -1, Math.Max(1, r.Width), r.Height + 2), Ui.MainTop, Ui.MainBottom, 90f);
                g.FillRectangle(brush, r);
            };

            Controls.Add(content);
            Controls.Add(sidebar);
            Controls.Add(titleBar);
            titleBar.MouseDown += DragWindow;
            Lang.Changed += OnLanguageChanged;
        }

        public bool SignedOut { get; private set; }

        protected virtual float SideWidth => 290f;
        protected virtual string SideImage => "side_city.png";
        protected virtual string SideSubtitle => string.Empty;
        protected virtual string NavKey { get; set; } = string.Empty;
        protected virtual string UserId => Session.CurrentUserId ?? string.Empty;
        protected Canvas Content => content;

        protected virtual IEnumerable<NavItem> NavItems()
        {
            return Enumerable.Empty<NavItem>();
        }

        protected virtual List<BellItem> BellItems()
        {
            return new List<BellItem>();
        }

        protected User? CurrentUser
        {
            get
            {
                if (currentUser == null)
                {
                    try
                    {
                        currentUser = profileController.GetProfile(UserId);
                    }
                    catch (Exception ex) when (ex is DataAccessException || ex is SessionExpiredException || ex is AccessDeniedException)
                    {
                        currentUser = null;
                    }
                }

                return currentUser;
            }
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            FitToScreen();
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            Lang.Changed -= OnLanguageChanged;
            base.OnFormClosed(e);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);

            if (!building && IsHandleCreated && WindowState != FormWindowState.Minimized)
            {
                Rebuild();
            }
        }

        protected void Open(string title, string nav, Action<Canvas> render)
        {
            pageTitle = title;
            NavKey = nav;
            page = render;
            bellItems = null;
            Rebuild();
        }

        protected void Rebuild()
        {
            if (building)
            {
                return;
            }

            building = true;
            SetRedraw(false);
            SuspendLayout();

            try
            {
                Ui.SetScale(ClientSize.Width / Ui.DesignWidth, ClientSize.Height / Ui.DesignHeight);
                titleBar.Bounds = Ui.R(0, 0, Ui.DesignWidth, 50);
                sidebar.Bounds = Ui.R(0, 50, SideWidth, Ui.DesignHeight - 50);
                content.Bounds = Ui.R(SideWidth, 50, Ui.DesignWidth - SideWidth, Ui.DesignHeight - 50);
                content.Origin = new PointF(SideWidth, 50);
                sidebar.Origin = new PointF(0, 50);
                BuildTitleBar();
                BuildSidebar();
                content.Reset();
                page?.Invoke(content);
            }
            finally
            {
                ResumeLayout();
                SetRedraw(true);
                building = false;
            }
        }

        protected void Header(Canvas c, string title, string subtitle, string? tile, Action? back, float x = 0, float titleSize = 38f)
        {
            float left = SideWidth + 32 + x;

            if (back != null)
            {
                Btn backButton = c.Add(new Btn { Style = BtnStyle.Outline, Glyph = Glyph.Back, Radius = 8f, IconSize = 30f }, left, 76, 52, 52);
                backButton.Click += (s, e) => back();
                c.Draw(g =>
                {
                    Ui.Text(g, title, Ui.Bold(titleSize - 2f), Ui.Navy, c.R(left + 80, 68, 1060 - left, 48));
                    Ui.Text(g, subtitle, Ui.F(21), Ui.Gray, c.R(left + 80, 116, 1060 - left, 32));
                });
            }
            else
            {
                c.Draw(g =>
                {
                    if (tile != null)
                    {
                        Ui.Picture(g, tile, c.R(left, 68, 88, 88));
                    }

                    Ui.Text(g, title, Ui.Bold(titleSize), Ui.Navy, c.R(left + 112, 70, 1060 - left - 32, 50));
                    Ui.Text(g, subtitle, Ui.F(21), Ui.Gray, c.R(left + 112, 120, 1060 - left - 32, 32));
                });
            }
        }

        protected void UserCluster(Canvas c, bool bell = true, Control? extra = null, float extraWidth = 0)
        {
            const float right = 1512f;
            const float chipWidth = 238f;
            User? user = CurrentUser;
            ProfileChip chip = c.Add(new ProfileChip
            {
                UserId = UserId,
                Title = user?.Name ?? UserId,
                Subtitle = user == null ? string.Empty : Labels.Role(user.Role) + " · " + user.UserId
            }, right - chipWidth, 74, chipWidth, 52);
            chip.Click += (s, e) => ShowUserMenu(chip);
            float x = right - chipWidth - 14;

            if (bell)
            {
                List<BellItem> items = bellItems ??= SafeBellItems();
                Btn bellButton = c.Add(new Btn { Style = BtnStyle.Ghost, IconName = "bell", IconSize = 26f, Radius = 24f, IconColor = Ui.Hex("#2C3E5C") }, x - 48, 76, 48, 48);

                if (items.Count > 0)
                {
                    bellButton.Paint += (s, e) =>
                    {
                        Ui.Smooth(e.Graphics);
                        int dot = Ui.S(11);
                        Ui.Dot(e.Graphics, Color.White, new Rectangle(bellButton.Width - dot - Ui.S(9), Ui.S(8), dot + Ui.S(3), dot + Ui.S(3)));
                        Ui.Dot(e.Graphics, Ui.Hex("#EF3B3B"), new Rectangle(bellButton.Width - dot - Ui.S(7), Ui.S(10), dot - Ui.S(1), dot - Ui.S(1)));
                    };
                }

                bellButton.Click += (s, e) => ShowBell(bellButton, items);
                x -= 48 + 12;
            }

            c.Add(new LangToggle(), x - 108, 78, 108, 44);
            x -= 108 + 16;

            if (extra != null)
            {
                c.Add(extra, x - extraWidth, 74, extraWidth, 52);
            }
        }

        protected bool Guard(Action action)
        {
            try
            {
                action();
                return true;
            }
            catch (Exception ex) when (HandleError(ex))
            {
                return false;
            }
        }

        protected T? Guard<T>(Func<T> action)
        {
            try
            {
                return action();
            }
            catch (Exception ex) when (HandleError(ex))
            {
                return default;
            }
        }

        protected bool TryGet<T>(Func<T> action, out T? result)
        {
            try
            {
                result = action();
                return true;
            }
            catch (Exception ex) when (HandleError(ex))
            {
                result = default;
                return false;
            }
        }

        protected void SignOut()
        {
            Session.SignOut();
            SignedOut = true;
            Close();
        }

        protected void OutOfScope(Canvas c, string title, string useCase)
        {
            c.Draw(g =>
            {
                Rectangle card = c.R(SideWidth + 26, 200, Ui.DesignWidth - SideWidth - 52, 600);
                Ui.Card(g, card);
                Ui.Fill(g, c.R(SideWidth + 26 + (Ui.DesignWidth - SideWidth - 52) / 2 - 60, 300, 120, 120), 28f, Ui.Hex("#E6F0FB"));
                Ui.Icon(g, "info", c.R(SideWidth + 26 + (Ui.DesignWidth - SideWidth - 52) / 2 - 30, 330, 60, 60), Ui.Blue);
                Ui.Center(g, title, Ui.Bold(30), Ui.Navy, c.R(SideWidth + 26, 450, Ui.DesignWidth - SideWidth - 52, 44));
                Ui.Wrap(g, Lang.T("Chức năng này thuộc " + useCase + ", nằm ngoài phạm vi 4 use case của Team F79 (UC4, UC7, UC13, UC16).",
                    "This function belongs to " + useCase + ", outside Team F79's four use cases (UC4, UC7, UC13, UC16)."),
                    Ui.F(21), Ui.Gray, c.R(SideWidth + 200, 510, Ui.DesignWidth - SideWidth - 400, 90), true);
            });
        }

        private bool HandleError(Exception ex)
        {
            switch (ex)
            {
                case SessionExpiredException:
                case AccessDeniedException:
                    Dialogs.Message(this, Lang.T("Cần đăng nhập lại", "Sign in required"), ex.Message, true, SignOut);
                    return true;
                case DataAccessException:
                    Dialogs.Message(this, Lang.T("Lỗi dữ liệu", "Data error"),
                        Lang.T("Không thể truy xuất hoặc lưu dữ liệu. Không có dữ liệu nào bị thay đổi. Vui lòng thử lại.",
                            "The data could not be retrieved or saved. Nothing was changed. Please try again."), true);
                    return true;
                case InputValidationException validation:
                    Dialogs.Message(this, Lang.T("Dữ liệu chưa hợp lệ", "Invalid selection"), string.Join(Environment.NewLine, validation.Errors), true);
                    return true;
                default:
                    return false;
            }
        }

        private List<BellItem> SafeBellItems()
        {
            try
            {
                return BellItems();
            }
            catch (Exception ex) when (ex is DataAccessException || ex is SessionExpiredException || ex is AccessDeniedException)
            {
                return new List<BellItem>();
            }
        }

        private void FitToScreen()
        {
            Rectangle area = Screen.FromControl(this).WorkingArea;
            float k = Math.Min(1f, Math.Min(area.Width / Ui.DesignWidth, area.Height / Ui.DesignHeight));
            building = true;
            ClientSize = new Size((int)(Ui.DesignWidth * k), (int)(Ui.DesignHeight * k));
            Location = new Point(area.X + (area.Width - Width) / 2, area.Y + (area.Height - Height) / 2);
            building = false;
            Rebuild();
        }

        private void OnLanguageChanged()
        {
            if (!IsDisposed)
            {
                bellItems = null;
                Rebuild();
            }
        }

        private void BuildTitleBar()
        {
            titleBar.Reset();
            titleBar.Background = (g, r) =>
            {
                using SolidBrush brush = new SolidBrush(Ui.TitleBar);
                g.FillRectangle(brush, r);
            };
            titleBar.Draw(g =>
            {
                Ui.Picture(g, "c_appicon.png", Ui.R(16, 11, 30, 30));
                string title = NavItems().FirstOrDefault(n => n.Key == NavKey)?.Text() ?? pageTitle;
                Ui.Text(g, "SaigonBite – " + title, Ui.F(17), Ui.Ink, Ui.R(56, 0, 900, 50));
            });
            Btn minimize = titleBar.Add(new Btn { Style = BtnStyle.Window, Glyph = Glyph.Minimize, Radius = 0f }, 1356, 0, 60, 50);
            Btn maximize = titleBar.Add(new Btn { Style = BtnStyle.Window, Glyph = Glyph.Maximize, Radius = 0f }, 1416, 0, 60, 50);
            Btn close = titleBar.Add(new Btn { Style = BtnStyle.WindowClose, Glyph = Glyph.Close, Radius = 0f }, 1476, 0, 60, 50);
            minimize.Click += (s, e) => WindowState = FormWindowState.Minimized;
            maximize.Click += (s, e) => ToggleMaximize();
            close.Click += (s, e) => Close();
        }

        private void BuildSidebar()
        {
            sidebar.Reset();
            sidebar.Background = (g, r) =>
            {
                using (System.Drawing.Drawing2D.LinearGradientBrush brush = new System.Drawing.Drawing2D.LinearGradientBrush(new Rectangle(0, -1, Math.Max(1, r.Width), r.Height + 2), Ui.Hex("#F5F9FE"), Ui.Hex("#E2EEFB"), 90f))
                {
                    g.FillRectangle(brush, r);
                }

                Image? art = Ui.Img(SideImage);

                if (art != null)
                {
                    int bottom = r.Bottom - Ui.SY(116);
                    int w = r.Width - Ui.S(24);
                    int h = (int)Math.Round(art.Height * (w / (float)art.Width));
                    int maxH = Ui.SY(170);

                    if (h > maxH)
                    {
                        h = maxH;
                        w = (int)Math.Round(art.Width * (h / (float)art.Height));
                    }

                    Bitmap? scaled = Ui.Resized(art, w, h);

                    if (scaled != null)
                    {
                        Ui.Blit(g, scaled, (r.Width - w) / 2, bottom - h);
                    }
                    using SolidBrush footer = new SolidBrush(Ui.Hex("#DCEAF9"));
                    g.FillRectangle(footer, 0, bottom, r.Width, r.Bottom - bottom);
                }

                Ui.Line(g, Ui.Hex("#D9E6F4"), r.Right - 1, 0, r.Right - 1, r.Bottom);
            };
            sidebar.Draw(g =>
            {
                Ui.Picture(g, "logo.png", sidebar.R(34, 70, SideWidth - 68, 92));
                Ui.Center(g, SideSubtitle, Ui.F(SideSubtitle.Length > 20 ? 15f : 18f), Ui.Hex("#3D4B63"), sidebar.R(10, 170, SideWidth - 20, 30));
            });

            float y = 250;

            foreach (NavItem item in NavItems())
            {
                bool active = item.Key == NavKey;
                string text = item.Text();
                Btn nav = sidebar.Add(new Btn
                {
                    Style = active ? BtnStyle.NavActive : BtnStyle.Nav,
                    Text = text,
                    IconName = item.Icon,
                    IconSize = 34f,
                    AlignLeft = true,
                    PaddingLeft = 22f,
                    IconGap = 18f,
                    FontPx = 20f,
                    Wrap = true,
                    Bold = active,
                    Radius = 12f,
                    IconColor = active ? Ui.NavActiveText : Ui.Hex("#1F3F6E")
                }, 16, y, SideWidth - 32, 60);
                nav.Click += (s, e) => item.Open();
                y += 64;
            }

            Btn signOut = sidebar.Add(new Btn
            {
                Style = BtnStyle.Nav,
                Text = Lang.T("Đăng xuất", "Sign out"),
                IconName = "signout",
                IconSize = 34f,
                AlignLeft = true,
                PaddingLeft = 22f,
                IconGap = 18f,
                FontPx = 20f,
                Bold = false,
                Radius = 12f,
                IconColor = Ui.Hex("#1F3F6E")
            }, 16, 934, SideWidth - 32, 60);
            signOut.Click += (s, e) => SignOut();
        }

        private void ShowUserMenu(Control anchor)
        {
            User? user = CurrentUser;
            int width = anchor.Width;
            int header = Ui.S(84);
            int row = Ui.S(50);
            int height = header + Ui.S(10) + row * 2 + Ui.S(10);
            Canvas panel = new Canvas { Size = new Size(width, height), BackColor = Color.White, Uniform = true };
            panel.Draw(g =>
            {
                Ui.Avatar(g, UserId, new Rectangle(Ui.S(18), Ui.S(18), Ui.S(48), Ui.S(48)));
                Ui.Text(g, user?.Name ?? UserId, Ui.Semi(17), Ui.Ink, new Rectangle(Ui.S(78), Ui.S(18), width - Ui.S(94), Ui.S(26)), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                Ui.Text(g, user?.Email ?? string.Empty, Ui.F(14), Ui.Gray, new Rectangle(Ui.S(78), Ui.S(44), width - Ui.S(94), Ui.S(22)), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                Ui.Line(g, Ui.Divider, 0, header, width, header);
            });

            ToolStripDropDown drop = new ToolStripDropDown { Padding = Padding.Empty, BackColor = Color.White };
            Btn profile = new Btn { Style = BtnStyle.Nav, Text = Lang.T("Hồ sơ cá nhân", "My profile"), IconName = "user_pen", IconSize = 22f, AlignLeft = true, PaddingLeft = 16f, IconGap = 14f, FontPx = 17f, Bold = false, Radius = 8f, IconColor = Ui.Hex("#1F3F6E") };
            Btn signOut = new Btn { Style = BtnStyle.Nav, Text = Lang.T("Đăng xuất", "Sign out"), IconName = "signout", IconSize = 22f, AlignLeft = true, PaddingLeft = 16f, IconGap = 14f, FontPx = 17f, Bold = false, Radius = 8f, IconColor = Ui.Red, ForeOverride = Ui.Red };
            profile.Bounds = new Rectangle(Ui.S(8), header + Ui.S(10), width - Ui.S(16), row);
            signOut.Bounds = new Rectangle(Ui.S(8), header + Ui.S(10) + row, width - Ui.S(16), row);
            panel.Controls.Add(profile);
            panel.Controls.Add(signOut);
            profile.Click += (s, e) =>
            {
                drop.Close();
                OpenProfileDialog();
            };
            signOut.Click += (s, e) =>
            {
                drop.Close();
                SignOut();
            };
            ShowPanel(drop, panel, anchor, anchor.Width - width);
        }

        protected static void ShowPanel(ToolStripDropDown drop, Control panel, Control anchor, int x)
        {
            drop.AutoSize = false;
            drop.DropShadowEnabled = true;
            drop.Items.Add(new ToolStripControlHost(panel) { Padding = Padding.Empty, Margin = Padding.Empty, AutoSize = false, Size = panel.Size });
            drop.Size = panel.Size;
            drop.Closed += (s, e) =>
            {
                if (!anchor.IsDisposed && anchor.IsHandleCreated)
                {
                    anchor.BeginInvoke(new Action(drop.Dispose));
                }
            };
            drop.Show(anchor, new Point(x, anchor.Height + Ui.S(8)));
        }

        protected void OpenProfileDialog()
        {
            User? user = Guard(() => profileController.GetProfile(UserId));

            if (user == null)
            {
                return;
            }

            currentUser = user;
            Dialogs.Overlay(this, 860f, 640f, (d, close) =>
            {
                d.Draw(g =>
                {
                    Ui.Text(g, Lang.T("Hồ sơ cá nhân", "My profile"), Ui.Bold(30), Ui.Navy, d.R(32, 22, 600, 44));
                    Ui.Text(g, Lang.T("Ảnh đại diện, họ tên và mật khẩu của bạn.", "Your profile picture, name and password."), Ui.F(17), Ui.Gray, d.R(32, 66, 600, 26));
                    Ui.Fill(g, d.R(32, 116, 236, 468), 16f, Ui.Hex("#F3F8FE"), Ui.Hex("#DCE8F5"), 1f);
                    Rectangle ring = d.R(82, 146, 136, 136);
                    Ui.Dot(g, Ui.Hex("#D3E6FB"), Rectangle.Inflate(ring, Ui.S(6), Ui.S(6)));
                    Ui.Avatar(g, UserId, ring);
                    Ui.Center(g, user.Name, Ui.Bold(20), Ui.Navy, d.R(44, 304, 212, 30));
                    Ui.Center(g, user.Email, Ui.F(15), Ui.Gray, d.R(44, 336, 212, 22));
                    string role = Labels.Role(user.Role);
                    int badgeWidth = Ui.BadgeWidth(role, 30f, 15f);
                    Ui.Badge(g, role, new BadgeColors(Ui.Hex("#E3F0FD"), Ui.NavActiveText), d.X(150) - badgeWidth / 2, d.Y(380), 30f, 15f);
                    Ui.Center(g, Lang.T("Mã tài khoản: ", "Account ID: ") + user.UserId, Ui.F(15), Ui.Gray, d.R(44, 406, 212, 22));
                    Ui.Center(g, Lang.T("JPG hoặc PNG, tối đa 5 MB.", "JPG or PNG, up to 5 MB."), Ui.F(14), Ui.Muted, d.R(44, 540, 212, 22));

                    Ui.Text(g, Lang.T("Thông tin cá nhân", "Personal information"), Ui.Bold(20), Ui.Navy, d.R(296, 116, 508, 30));
                    Ui.Text(g, Lang.T("Họ tên", "Full name"), Ui.Semi(16), Ui.Ink, d.R(296, 154, 300, 24));
                    Ui.Text(g, "Email", Ui.Semi(16), Ui.Ink, d.R(296, 238, 300, 24));
                    Ui.Line(g, Ui.Divider, d.X(296), d.Y(330), d.X(804), d.Y(330));
                    Ui.Text(g, Lang.T("Đổi mật khẩu", "Change password"), Ui.Bold(20), Ui.Navy, d.R(296, 346, 508, 30));
                    Ui.Text(g, Lang.T("Mật khẩu hiện tại", "Current password"), Ui.Semi(16), Ui.Ink, d.R(296, 380, 300, 24));
                    Ui.Text(g, Lang.T("Mật khẩu mới", "New password"), Ui.Semi(16), Ui.Ink, d.R(296, 460, 246, 24));
                    Ui.Text(g, Lang.T("Nhập lại mật khẩu mới", "Confirm new password"), Ui.Semi(16), Ui.Ink, d.R(558, 460, 246, 24));
                    Ui.Text(g, Lang.T("Ít nhất 8 ký tự, có cả chữ và số.", "At least 8 characters with letters and digits."), Ui.F(14), Ui.Muted, d.R(296, 553, 290, 22));
                });

                Btn x = d.Add(new Btn { Style = BtnStyle.Outline, Glyph = Glyph.Cross, Radius = 8f, IconSize = 18f }, 758, 22, 46, 46);
                Btn photo = d.Add(new Btn { Style = BtnStyle.Outline, Text = Lang.T("Đổi ảnh", "Change photo"), IconName = "camera", IconSize = 20f, FontPx = 16f, Radius = 8f }, 52, 486, 196, 44);
                Input name = d.Add(new Input("user", fontPx: 17f) { Text = user.Name }, 296, 180, 372, 46);
                Btn saveName = d.Add(new Btn { Style = BtnStyle.Primary, Text = Lang.T("Lưu", "Save"), IconName = "save", IconSize = 20f, FontPx = 16f, Radius = 8f, IconColor = Color.White }, 680, 180, 124, 46);
                Input email = d.Add(new Input("mail", fontPx: 17f) { Text = user.Email }, 296, 264, 508, 46);
                email.ReadOnlyLook = true;
                Input current = d.Add(new Input("lock", true, fontPx: 17f), 296, 404, 508, 46);
                Input next = d.Add(new Input("lock", true, fontPx: 17f), 296, 486, 246, 46);
                Input confirm = d.Add(new Input("lock", true, fontPx: 17f), 558, 486, 246, 46);
                Btn password = d.Add(new Btn { Style = BtnStyle.Primary, Text = Lang.T("Đổi mật khẩu", "Change password"), IconName = "key", IconSize = 20f, FontPx = 16f, Radius = 8f, IconColor = Color.White }, 596, 544, 208, 40);

                x.Click += (s, e) => close();
                photo.Click += (s, e) =>
                {
                    using OpenFileDialog dialog = new OpenFileDialog { Filter = "JPG/PNG|*.jpg;*.jpeg;*.png", Title = Lang.T("Chọn ảnh đại diện", "Choose a profile picture") };

                    if (dialog.ShowDialog(this) != DialogResult.OK)
                    {
                        return;
                    }

                    if (TryGet(() => profileController.ChangeAvatar(UserId, dialog.FileName), out ProfileResult? result) && result != null)
                    {
                        close();
                        AfterProfileChange(result, true);
                    }
                };
                saveName.Click += (s, e) =>
                {
                    if (TryGet(() => profileController.UpdateName(UserId, name.Text), out ProfileResult? result) && result != null)
                    {
                        name.Error = !result.Success;

                        if (result.Success)
                        {
                            close();
                        }

                        AfterProfileChange(result, result.Success);
                    }
                };
                password.Click += (s, e) =>
                {
                    if (TryGet(() => profileController.ChangePassword(UserId, current.Text, next.Text, confirm.Text), out ProfileResult? result) && result != null)
                    {
                        current.Error = !result.Success && result.Errors.Any(m => m == Lang.T("Mật khẩu hiện tại không đúng.", "The current password is not correct."));
                        next.Error = !result.Success && !current.Error;
                        confirm.Error = !result.Success && next.Text != confirm.Text;

                        if (result.Success)
                        {
                            current.Box.Clear();
                            next.Box.Clear();
                            confirm.Box.Clear();
                        }

                        AfterProfileChange(result, false);
                    }
                };
            });
        }

        private void AfterProfileChange(ProfileResult result, bool reload)
        {
            if (result.Errors.Count > 1)
            {
                Dialogs.Message(this, Lang.T("Chưa lưu được", "Not saved"), string.Join(Environment.NewLine, result.Errors.Select(m => "• " + m)), true);
                return;
            }

            if (reload)
            {
                currentUser = null;
                Rebuild();
            }

            Toast.Show(this, result.Message, result.Success ? ToastKind.Success : ToastKind.Error);
        }

        private void ShowBell(Control anchor, List<BellItem> items)
        {
            int width = Ui.S(440);
            int rowHeight = Ui.S(72);
            int height = Ui.S(58) + Math.Max(1, items.Count) * rowHeight + Ui.S(10);
            Canvas panel = new Canvas { Size = new Size(width, height), BackColor = Color.White };
            panel.Draw(g =>
            {
                Ui.Text(g, Lang.T("Thông báo", "Notifications"), Ui.Bold(20), Ui.Navy, new Rectangle(Ui.S(18), 0, width, Ui.S(52)));
                Ui.Line(g, Ui.Divider, 0, Ui.S(52), width, Ui.S(52));

                if (items.Count == 0)
                {
                    Ui.Center(g, Lang.T("Không có thông báo mới.", "No new notifications."), Ui.F(17), Ui.Muted, new Rectangle(0, Ui.S(58), width, rowHeight));
                }

                for (int i = 0; i < items.Count; i++)
                {
                    int top = Ui.S(58) + i * rowHeight;
                    Ui.Dot(g, Ui.Blue, new Rectangle(Ui.S(20), top + Ui.S(14), Ui.S(9), Ui.S(9)));
                    Ui.Text(g, items[i].Title, Ui.Semi(17), Ui.Ink, new Rectangle(Ui.S(40), top + Ui.S(4), width - Ui.S(56), Ui.S(26)), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                    string detail = items[i].Detail + (items[i].Time.HasValue ? " · " + Labels.DateTimeText(items[i].Time!.Value) : string.Empty);
                    Ui.Text(g, detail, Ui.F(15), Ui.Gray, new Rectangle(Ui.S(40), top + Ui.S(32), width - Ui.S(56), Ui.S(26)), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                }
            });

            ToolStripDropDown drop = new ToolStripDropDown { Padding = Padding.Empty, BackColor = Color.White };
            drop.Items.Add(new ToolStripControlHost(panel) { Padding = Padding.Empty, Margin = Padding.Empty, AutoSize = false, Size = panel.Size });
            drop.Closed += (s, e) => BeginInvoke(new Action(drop.Dispose));
            drop.Show(anchor, new Point(anchor.Width - width, anchor.Height + Ui.S(6)));
        }

        private void ToggleMaximize()
        {
            if (WindowState == FormWindowState.Maximized)
            {
                WindowState = FormWindowState.Normal;
                FitToScreen();
            }
            else
            {
                MaximizedBounds = Screen.FromControl(this).WorkingArea;
                WindowState = FormWindowState.Maximized;
            }
        }

        private void DragWindow(object? sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left)
            {
                return;
            }

            if (e.Clicks == 2)
            {
                ToggleMaximize();
                return;
            }

            ReleaseCapture();
            SendMessage(Handle, WmNcLButtonDown, HtCaption, 0);
        }

        private void SetRedraw(bool on)
        {
            if (!IsHandleCreated)
            {
                return;
            }

            SendMessage(Handle, WmSetRedraw, on ? 1 : 0, 0);

            if (on)
            {
                Refresh();
            }
        }

        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, int wParam, int lParam);
    }
}
