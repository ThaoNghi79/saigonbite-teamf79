namespace SaigonBite.Views.Controls
{
    public class Input : Control
    {
        private readonly TextBox box;
        private readonly Btn? eye;
        private bool focused;
        private bool error;
        private bool readOnlyLook;

        public Input(string? iconName = null, bool password = false, bool multiline = false, int maxLength = 0, float fontPx = 19f)
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.IBeam;
            IconName = iconName;
            FontPx = fontPx;
            ShowCounter = multiline && maxLength > 0;

            box = new TextBox
            {
                BorderStyle = BorderStyle.None,
                BackColor = Color.White,
                ForeColor = Ui.Ink,
                Multiline = multiline,
                UseSystemPasswordChar = password,
                Font = Ui.F(fontPx)
            };

            if (maxLength > 0)
            {
                box.MaxLength = maxLength;
            }

            box.GotFocus += (s, e) => { focused = true; Invalidate(); };
            box.LostFocus += (s, e) => { focused = false; Invalidate(); };
            box.TextChanged += (s, e) =>
            {
                if (error)
                {
                    Error = false;
                }

                Invalidate();
                OnTextChanged(EventArgs.Empty);
            };
            box.KeyDown += (s, e) => OnKeyDown(e);
            Controls.Add(box);

            if (password)
            {
                eye = new Btn { Style = BtnStyle.Ghost, IconName = "eye_off", IconSize = 26f, Radius = 8f, IconColor = Ui.Hex("#4B5A72"), Cursor = Cursors.Hand };
                eye.Click += (s, e) =>
                {
                    box.UseSystemPasswordChar = !box.UseSystemPasswordChar;
                    eye.IconColor = box.UseSystemPasswordChar ? Ui.Hex("#4B5A72") : Ui.Blue;
                    eye.Invalidate();
                };
                Controls.Add(eye);
            }
        }

        public string? IconName { get; set; }
        public float FontPx { get; }
        public bool ShowCounter { get; }
        public TextBox Box => box;

        public string Placeholder
        {
            get => box.PlaceholderText;
            set => box.PlaceholderText = value;
        }

        [System.Diagnostics.CodeAnalysis.AllowNull]
        public override string Text
        {
            get => box.Text;
            set => box.Text = value ?? string.Empty;
        }

        public bool Error
        {
            get => error;
            set
            {
                error = value;
                Invalidate();
            }
        }

        public bool ReadOnlyLook
        {
            get => readOnlyLook;
            set
            {
                readOnlyLook = value;
                box.ReadOnly = value;
                box.BackColor = value ? Ui.Hex("#EEF2F7") : Color.White;
                box.ForeColor = value ? Ui.Gray : Ui.Ink;
                Invalidate();
            }
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            int left = IconName != null ? Ui.S(64) : Ui.S(18);
            int right = eye != null ? Ui.S(64) : Ui.S(18);

            if (box.Multiline)
            {
                int bottom = ShowCounter ? Ui.S(34) : Ui.S(12);
                box.Bounds = new Rectangle(left, Ui.S(14), Math.Max(10, Width - left - right), Math.Max(10, Height - Ui.S(14) - bottom));
            }
            else
            {
                int h = box.PreferredHeight;
                box.Bounds = new Rectangle(left, (Height - h) / 2, Math.Max(10, Width - left - right), h);
            }

            if (eye != null)
            {
                eye.Bounds = new Rectangle(Width - Ui.S(58), (Height - Ui.S(44)) / 2, Ui.S(44), Ui.S(44));
            }
        }

        protected override void OnClick(EventArgs e)
        {
            box.Focus();
            base.OnClick(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Ui.Smooth(g);
            Color border = error ? Ui.Red : focused ? Ui.Hex("#5AA2EC") : Ui.Hex("#C9D6E4");
            Ui.Fill(g, new Rectangle(0, 0, Width, Height), 10f, readOnlyLook ? Ui.Hex("#EEF2F7") : Color.White, border, focused || error ? 1.6f : 1.2f);

            if (IconName != null)
            {
                int size = Ui.S(30);
                int top = box.Multiline ? Ui.S(14) : (Height - size) / 2;
                Ui.Icon(g, IconName, new Rectangle(Ui.S(20), top, size, size), Ui.Hex("#4B5A72"));
            }

            if (ShowCounter)
            {
                Ui.Right(g, box.Text.Length + " / " + box.MaxLength, Ui.F(16), Ui.Muted, new Rectangle(0, Height - Ui.S(34), Width - Ui.S(14), Ui.S(26)));
            }
        }
    }

    public class NumberBox : Input
    {
        private readonly Btn up;
        private readonly Btn down;

        public NumberBox(float fontPx = 19f) : base(null, false, false, 4, fontPx)
        {
            up = new Btn { Style = BtnStyle.Ghost, Radius = 4f };
            down = new Btn { Style = BtnStyle.Ghost, Radius = 4f };
            up.Paint += (s, e) => PaintArrow(e.Graphics, up, true);
            down.Paint += (s, e) => PaintArrow(e.Graphics, down, false);
            up.Click += (s, e) => Step(1);
            down.Click += (s, e) => Step(-1);
            Controls.Add(up);
            Controls.Add(down);
            Box.KeyPress += (s, e) =>
            {
                if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar))
                {
                    e.Handled = true;
                }
            };
        }

        public int? Value
        {
            get => int.TryParse(Text, out int value) ? value : null;
            set => Text = value?.ToString() ?? string.Empty;
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);

            if (up is null || down is null)
            {
                return;
            }

            int w = Ui.S(36);
            int h = (Height - Ui.S(8)) / 2;
            Box.Width = Math.Max(10, Width - Box.Left - w - Ui.S(14));
            up.Bounds = new Rectangle(Width - w - Ui.S(8), Ui.S(4), w, h);
            down.Bounds = new Rectangle(Width - w - Ui.S(8), Ui.S(4) + h, w, h);
        }

        private void Step(int delta)
        {
            if (ReadOnlyLook)
            {
                return;
            }

            int next = Math.Max(1, (Value ?? 0) + delta);
            Value = Math.Min(9999, next);
            Box.Focus();
        }

        private static void PaintArrow(Graphics g, Control c, bool upward)
        {
            Ui.Smooth(g);
            int s = Math.Min(c.Width, c.Height);
            Rectangle box = new Rectangle((c.Width - s) / 2, (c.Height - s) / 2, s, s);

            if (upward)
            {
                g.TranslateTransform(box.Right, box.Bottom);
                g.RotateTransform(180);
                Ui.Chevron(g, new Rectangle(0, 0, box.Width, box.Height), Ui.Hex("#3B4C66"), 2f, true);
                g.ResetTransform();
            }
            else
            {
                Ui.Chevron(g, box, Ui.Hex("#3B4C66"), 2f, true);
            }
        }
    }
}
