using System.ComponentModel;
using System.Drawing.Imaging;
using SaigonBite.Common;

namespace SaigonBite.Views.Controls
{
    public static class Dialogs
    {
        public static Control Overlay(Form form, float width, float height, Action<Canvas, Action> build)
        {
            Bitmap shot = new Bitmap(Math.Max(1, form.ClientSize.Width), Math.Max(1, form.ClientSize.Height), PixelFormat.Format32bppRgb);

            using (Graphics g = Graphics.FromImage(shot))
            using (SolidBrush shade = new SolidBrush(Color.FromArgb(120, 52, 72, 102)))
            {
                g.Clear(Ui.MainTop);

                try
                {
                    g.CopyFromScreen(form.PointToScreen(Point.Empty), Point.Empty, shot.Size);
                }
                catch (Exception ex) when (ex is Win32Exception || ex is InvalidOperationException)
                {
                }

                g.FillRectangle(shade, new Rectangle(Point.Empty, shot.Size));
            }

            Canvas overlay = new Canvas { Bounds = new Rectangle(Point.Empty, form.ClientSize), BackColor = Ui.MainTop };
            overlay.Background = (g, r) =>
            {
                if (shot.Size == overlay.Size)
                {
                    Ui.Blit(g, shot, 0, 0);
                    return;
                }

                using SolidBrush shade = new SolidBrush(Ui.Hex("#9AA6B6"));
                g.FillRectangle(shade, r);
            };
            Canvas dialog = new Canvas { Size = new Size(Ui.S(width), Ui.S(height)), Uniform = true };
            dialog.Location = new Point((overlay.Width - dialog.Width) / 2, (overlay.Height - dialog.Height) / 2);
            dialog.Draw(g =>
            {
                Rectangle r = new Rectangle(Ui.S(12), Ui.S(12), dialog.Width - Ui.S(24), dialog.Height - Ui.S(24));
                Ui.Shadow(g, r, 22f, 26);
                Ui.Fill(g, r, 22f, Color.White);
            });
            dialog.Origin = new PointF(-12f, -12f);
            overlay.Controls.Add(dialog);

            void Follow(object? sender, EventArgs e)
            {
                overlay.Bounds = new Rectangle(Point.Empty, form.ClientSize);
                dialog.Location = new Point((overlay.Width - dialog.Width) / 2, (overlay.Height - dialog.Height) / 2);
                overlay.Repaint();
            }

            form.Resize += Follow;

            void Close()
            {
                form.Resize -= Follow;
                form.Controls.Remove(overlay);
                overlay.Dispose();
                shot.Dispose();
            }

            build(dialog, Close);
            form.Controls.Add(overlay);
            overlay.BringToFront();
            return overlay;
        }

        public static void Confirm(Form form, string title, string message, string okText, BtnStyle okStyle, string icon, Color iconColor, Action onOk)
        {
            Overlay(form, 620f, 330f, (c, close) =>
            {
                c.Draw(g =>
                {
                    Ui.Fill(g, c.R(30, 30, 68, 68), 16f, Ui.Alpha(iconColor, 28));
                    Ui.Icon(g, icon, c.R(46, 46, 36, 36), iconColor);
                    Ui.Text(g, title, Ui.Bold(28), Ui.Navy, c.R(118, 30, 450, 40));
                    Ui.Wrap(g, message, Ui.F(19), Ui.Gray, c.R(118, 82, 450, 120));
                });
                Btn cancel = c.Add(new Btn { Style = BtnStyle.Outline, Text = Lang.T("Hủy", "Cancel"), Glyph = Glyph.Cross, IconSize = 18f }, 236, 214, 150, 54);
                Btn ok = c.Add(new Btn { Style = okStyle, Text = okText }, 400, 214, 168, 54);
                cancel.Click += (s, e) =>
                {
                    close();
                    Toast.Show(form, Lang.T("Không có thay đổi nào được thực hiện.", "No changes made."), ToastKind.Info);
                };
                ok.Click += (s, e) =>
                {
                    close();
                    onOk();
                };
            });
        }

        public static void Message(Form form, string title, string message, bool error, Action? onClose = null)
        {
            Overlay(form, 620f, 320f, (c, close) =>
            {
                Color color = error ? Ui.Red : Ui.Blue;
                c.Draw(g =>
                {
                    Ui.Fill(g, c.R(30, 30, 68, 68), 16f, Ui.Alpha(color, 28));
                    Ui.Icon(g, error ? "error" : "info", c.R(46, 46, 36, 36), color);
                    Ui.Text(g, title, Ui.Bold(28), Ui.Navy, c.R(118, 30, 450, 40));
                    Ui.Wrap(g, message, Ui.F(19), Ui.Gray, c.R(118, 82, 450, 120));
                });
                Btn ok = c.Add(new Btn { Style = BtnStyle.Primary, Text = "OK" }, 430, 206, 138, 54);
                ok.Click += (s, e) =>
                {
                    close();
                    onClose?.Invoke();
                };
            });
        }
    }

    public enum ToastKind
    {
        Success,
        Warning,
        Error,
        Info
    }

    public static class Toast
    {
        public static void Show(Form form, string message, ToastKind kind)
        {
            foreach (Control existing in form.Controls.OfType<Canvas>().Where(c => c.Tag as string == "toast").ToList())
            {
                form.Controls.Remove(existing);
                existing.Dispose();
            }

            (Color back, Color fore, Color border, string icon) = kind switch
            {
                ToastKind.Success => (Ui.Hex("#E6F6EA"), Ui.Hex("#17672C"), Ui.Hex("#9ED5AC"), "st_delivered"),
                ToastKind.Warning => (Ui.Hex("#FFF5DC"), Ui.Hex("#9A5B00"), Ui.Hex("#F3C978"), "error"),
                ToastKind.Error => (Ui.Hex("#FDECEE"), Ui.Hex("#B42318"), Ui.Hex("#F1A7AE"), "error"),
                _ => (Ui.Hex("#EAF4FE"), Ui.Hex("#1453A0"), Ui.Hex("#A9CEF3"), "info")
            };

            Font font = Ui.F(18);
            int width = Math.Min(form.ClientSize.Width - Ui.S(80), Ui.Width(message, font) + Ui.S(110));
            int height = Ui.S(62);
            Canvas toast = new Canvas
            {
                Tag = "toast",
                Bounds = new Rectangle(form.ClientSize.Width - width - Ui.S(36), Ui.S(64), width, height)
            };
            toast.Background = (g, r) => Ui.Fill(g, r, 14f, back, border, 1.2f);
            toast.Draw(g =>
            {
                Ui.Icon(g, icon, new Rectangle(Ui.S(20), (height - Ui.S(28)) / 2, Ui.S(28), Ui.S(28)), fore);
                Ui.Text(g, message, font, fore, new Rectangle(Ui.S(62), 0, width - Ui.S(80), height), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            });
            form.Controls.Add(toast);
            toast.BringToFront();

            System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer { Interval = kind == ToastKind.Warning || kind == ToastKind.Error ? 6000 : 3500 };
            timer.Tick += (s, e) =>
            {
                timer.Stop();
                timer.Dispose();

                if (!toast.IsDisposed)
                {
                    form.Controls.Remove(toast);
                    toast.Dispose();
                }
            };
            toast.Click += (s, e) => timer.Interval = 1;
            timer.Start();
        }
    }
}
