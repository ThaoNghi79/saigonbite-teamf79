using System.Runtime.InteropServices;
using SaigonBite.Common;
using SaigonBite.Controllers;
using SaigonBite.DataAccess;
using SaigonBite.Domain;
using SaigonBite.Views.Controls;

namespace SaigonBite.Views
{
    public partial class LoginView : Form
    {
        private const int WmNcLButtonDown = 0xA1;
        private const int HtCaption = 0x2;

        private readonly LoginController loginController = new LoginController(new UserRepository());
        private readonly Canvas canvas = new Canvas();
        private Input? emailInput;
        private Input? passwordInput;
        private TickBox? rememberBox;
        private string? errorMessage;
        private bool building;

        public LoginView()
        {
            InitializeComponent();
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            DoubleBuffered = true;
            KeyPreview = true;

            string iconPath = Path.Combine(Ui.AssetDirectory, "app.ico");

            if (File.Exists(iconPath))
            {
                Icon = new Icon(iconPath);
            }

            canvas.Dock = DockStyle.Fill;
            canvas.Background = (g, r) =>
            {
                Ui.Cover(g, Ui.Img("login_bg.png"), r);
            };
            canvas.MouseDown += DragWindow;
            Controls.Add(canvas);
            Lang.Changed += Rebuild;
        }

        public void SubmitSignIn(string email, string password)
        {
            User? user;

            try
            {
                user = loginController.SignIn(email, password);
            }
            catch (AccessDeniedException ex)
            {
                ShowMessage(ex.Message);
                return;
            }
            catch (DataAccessException)
            {
                ShowMessage(Lang.T("Không kết nối được cơ sở dữ liệu. Vui lòng kiểm tra SQL Server.", "Cannot connect to the database. Please check SQL Server."));
                return;
            }

            if (user == null)
            {
                ShowMessage(Lang.T("Email hoặc mật khẩu không hợp lệ.", "Invalid email or password."));
                return;
            }

            SaveRemembered(rememberBox?.Checked == true ? email.Trim() : null);
            errorMessage = null;
            OpenPortal(user);
        }

        public void ShowMessage(string message)
        {
            errorMessage = message;
            Rebuild();
            passwordInput?.Box.Focus();
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            Rectangle area = Screen.FromControl(this).WorkingArea;
            float k = Math.Min(1f, Math.Min(area.Width / Ui.DesignWidth, area.Height / Ui.DesignHeight));
            building = true;
            ClientSize = new Size((int)(Ui.DesignWidth * k), (int)(Ui.DesignHeight * k));
            Location = new Point(area.X + (area.Width - Width) / 2, area.Y + (area.Height - Height) / 2);
            building = false;
            Rebuild();
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            Lang.Changed -= Rebuild;
            base.OnFormClosed(e);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                SubmitSignIn(emailInput?.Text ?? string.Empty, passwordInput?.Text ?? string.Empty);
            }

            base.OnKeyDown(e);
        }

        private void Rebuild()
        {
            if (building || IsDisposed)
            {
                return;
            }

            building = true;
            string email = emailInput?.Text ?? LoadRemembered() ?? string.Empty;
            string password = passwordInput?.Text ?? string.Empty;
            bool remember = rememberBox?.Checked ?? LoadRemembered() != null;
            SuspendLayout();
            Ui.SetScale(Math.Min(ClientSize.Width / Ui.DesignWidth, ClientSize.Height / Ui.DesignHeight));
            canvas.Reset();
            Canvas c = canvas;

            c.Draw(g =>
            {
                Ui.Picture(g, "logo.png", c.R(170, 72, 420, 176));
                Ui.Center(g, "Online Food Delivery Hub Platform", Ui.F(23), Ui.Hex("#4A5A72"), c.R(120, 254, 520, 34));
                Ui.Text(g, Lang.T("Đặt món dễ dàng,\ngiao nhanh toàn Sài Gòn", "Order with ease,\nfast delivery across Saigon"), Ui.F(44, FontStyle.Bold | FontStyle.Italic), Ui.Hex("#13306A"), c.R(92, 322, 680, 130), TextFormatFlags.Left | TextFormatFlags.Top);
                (float X, string Icon, string Vi, string En)[] features =
                {
                    (155, "sec_items", "Đặt món\ntrực tuyến", "Online\nordering"),
                    (308, "pin", "Theo dõi\nđơn hàng", "Order\ntracking"),
                    (455, "sec_store", "Quản lý\nhub", "Hub\nmanagement"),
                    (603, "sec_chart", "Báo cáo\nvận hành", "Operation\nreports")
                };

                for (int i = 0; i < features.Length; i++)
                {
                    (float x, string icon, string vi, string en) = features[i];
                    Rectangle tile = c.R(x - 35, 474, 70, 70);
                    Ui.Shadow(g, tile, 18f, 10);
                    Ui.Fill(g, tile, 18f, Color.White, Ui.Hex("#DCE8F5"), 1f);
                    Ui.Icon(g, icon, c.R(x - 17, 492, 34, 34), Ui.Blue);
                    Ui.Text(g, Lang.T(vi, en), Ui.F(18), Ui.Hex("#23324A"), c.R(x - 75, 556, 150, 52), TextFormatFlags.HorizontalCenter | TextFormatFlags.Top);

                    if (i > 0)
                    {
                        c.VLine(g, Ui.Hex("#C9DAEE"), x - 74, 484, 534);
                    }
                }

                Rectangle card = c.R(812, 156, 664, 748);
                Ui.Shadow(g, card, 28f, 16);
                Ui.Fill(g, card, 28f, Ui.Alpha(Color.White, 245), Ui.Hex("#DCE8F5"), 1f);

                Ui.Center(g, Lang.T("Đăng nhập hệ thống", "Sign in to SaigonBite"), Ui.Bold(40), Ui.Hex("#13203A"), c.R(840, 232, 616, 60));
                Ui.Wrap(g, Lang.T("Truy cập vào SaigonBite để quản lý đơn hàng, hub\nvà báo cáo vận hành.", "Access SaigonBite to manage orders, hubs\nand operation reports."), Ui.F(20), Ui.Hex("#5B6577"), c.R(860, 306, 576, 64), true);

                if (errorMessage != null)
                {
                    Rectangle box = c.R(866, 763, 562, 68);
                    Ui.Fill(g, box, 10f, Ui.Hex("#FDECEF"), Ui.Hex("#F5C2CB"), 1.2f);
                    Ui.Icon(g, "error", c.R(898, 780, 36, 36), Ui.Hex("#D9363E"));
                    Ui.Text(g, errorMessage, Ui.F(19), Ui.Hex("#C62A32"), c.R(960, 763, 460, 68), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
                }
            });

            c.Add(new LangToggle(), 1342, 184, 108, 44);
            emailInput = c.Add(new Input("mail", fontPx: 20f) { Placeholder = "Email", Text = email }, 866, 418, 562, 66);
            passwordInput = c.Add(new Input("lock", true, fontPx: 20f) { Placeholder = Lang.T("Mật khẩu", "Password"), Text = password }, 866, 510, 562, 66);
            rememberBox = c.Add(new TickBox { Text = Lang.T("Ghi nhớ email đăng nhập", "Remember my email"), Checked = remember }, 866, 596, 380, 38);
            Btn signIn = c.Add(new Btn { Style = BtnStyle.Primary, Text = Lang.T("Đăng nhập", "Sign in"), FontPx = 24f, Radius = 10f }, 866, 667, 562, 68);
            signIn.Click += (s, e) => SubmitSignIn(emailInput.Text, passwordInput.Text);

            if (errorMessage != null)
            {
                emailInput.Error = true;
                passwordInput.Error = true;
            }

            Btn minimize = c.Add(new Btn { Style = BtnStyle.Window, Glyph = Glyph.Minimize, Radius = 8f }, 1418, 8, 54, 44);
            Btn close = c.Add(new Btn { Style = BtnStyle.WindowClose, Glyph = Glyph.Close, Radius = 8f }, 1474, 8, 54, 44);
            minimize.Click += (s, e) => WindowState = FormWindowState.Minimized;
            close.Click += (s, e) => Close();
            ResumeLayout();
            building = false;
        }

        private void OpenPortal(User user)
        {
            PortalForm portal = user switch
            {
                Customer customer => new MyOrdersView(customer.UserId),
                KitchenStaff staff => new IncomingOrdersView(staff.UserId),
                Admin admin => new HubManagementView(admin.UserId),
                _ => new ManagementReportView(user.UserId)
            };

            portal.FormClosed += (s, e) =>
            {
                if (portal.SignedOut)
                {
                    passwordInput?.Box.Clear();
                    Show();
                    Rebuild();
                }
                else
                {
                    Close();
                }
            };

            Hide();
            portal.Show();
        }

        private static string RememberFile => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SaigonBite", "remember.txt");

        private static string? LoadRemembered()
        {
            try
            {
                return File.Exists(RememberFile) ? File.ReadAllText(RememberFile).Trim() : null;
            }
            catch (IOException)
            {
                return null;
            }
            catch (UnauthorizedAccessException)
            {
                return null;
            }
        }

        private static void SaveRemembered(string? email)
        {
            try
            {
                if (email == null)
                {
                    if (File.Exists(RememberFile))
                    {
                        File.Delete(RememberFile);
                    }

                    return;
                }

                Directory.CreateDirectory(Path.GetDirectoryName(RememberFile)!);
                File.WriteAllText(RememberFile, email);
            }
            catch (IOException)
            {
                return;
            }
            catch (UnauthorizedAccessException)
            {
                return;
            }
        }

        private void DragWindow(object? sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                ReleaseCapture();
                SendMessage(Handle, WmNcLButtonDown, HtCaption, 0);
            }
        }

        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, int wParam, int lParam);
    }
}
