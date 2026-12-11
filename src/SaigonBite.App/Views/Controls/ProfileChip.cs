namespace SaigonBite.Views.Controls
{
    public class ProfileChip : Control
    {
        private bool hover;

        public ProfileChip()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
        }

        public string UserId { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Subtitle { get; set; } = string.Empty;
        public string? IconName { get; set; }

        protected override void OnMouseEnter(EventArgs e)
        {
            hover = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            hover = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Ui.Smooth(g);
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            Ui.Fill(g, r, Height / 2f / Ui.K, hover ? Ui.Hex("#EEF5FE") : Color.White, hover ? Ui.Hex("#B9D3EF") : Ui.Hex("#D3E1F0"), 1f);
            int pad = Ui.S(5);
            int side = Height - pad * 2;
            Rectangle avatar = new Rectangle(pad, pad, side, side);
            if (IconName != null)
            {
                Ui.Dot(g, Ui.Hex("#E3F0FD"), avatar);
                int icon = side * 11 / 20;
                Ui.Icon(g, IconName, new Rectangle(avatar.X + (side - icon) / 2, avatar.Y + (side - icon) / 2, icon, icon), Ui.Blue);
            }
            else
            {
                Ui.Dot(g, Ui.Hex("#D8E8FA"), Rectangle.Inflate(avatar, 1, 1));
                Ui.Avatar(g, UserId, avatar);
            }
            int chevron = Ui.S(14);
            int textLeft = avatar.Right + Ui.S(10);
            int textWidth = Width - textLeft - chevron - Ui.S(22);
            Ui.Text(g, Title, Ui.Semi(16), Ui.Ink, new Rectangle(textLeft, pad, textWidth, side / 2 + Ui.S(2)), TextFormatFlags.Left | TextFormatFlags.Bottom | TextFormatFlags.EndEllipsis);
            Ui.Text(g, Subtitle, Ui.F(13.5f), Ui.Gray, new Rectangle(textLeft, pad + side / 2 + Ui.S(1), textWidth, side / 2), TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.EndEllipsis);
            Ui.Chevron(g, new Rectangle(Width - chevron - Ui.S(16), (Height - chevron) / 2, chevron, chevron), Ui.Hex("#5C6B82"), 2f, true);
        }
    }
}
