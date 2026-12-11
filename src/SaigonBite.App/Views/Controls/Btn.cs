namespace SaigonBite.Views.Controls
{
    public enum BtnStyle
    {
        Primary,
        Outline,
        Success,
        Danger,
        Warning,
        Neutral,
        Ghost,
        Nav,
        NavActive,
        Page,
        PageActive,
        Tab,
        TabActive,
        Link,
        Window,
        WindowClose
    }

    public enum Glyph
    {
        None,
        Minimize,
        Maximize,
        Close,
        Back,
        Check,
        Cross,
        ChevronLeft,
        ChevronRight,
        First,
        Last,
        ChevronDown
    }

    public class Btn : Control
    {
        private bool hover;
        private bool pressed;

        public Btn()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
        }

        public BtnStyle Style { get; set; } = BtnStyle.Primary;
        public string? IconName { get; set; }
        public string? PictureName { get; set; }
        public Glyph Glyph { get; set; }
        public float IconSize { get; set; } = 24f;
        public float FontPx { get; set; } = 19f;
        public bool Bold { get; set; } = true;
        public float Radius { get; set; } = 10f;
        public bool AlignLeft { get; set; }
        public bool Wrap { get; set; }
        public float PaddingLeft { get; set; } = 22f;
        public float IconGap { get; set; } = 12f;
        public Color? ForeOverride { get; set; }
        public Color? IconColor { get; set; }

        protected override void OnMouseEnter(EventArgs e)
        {
            hover = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            hover = false;
            pressed = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            pressed = true;
            Invalidate();
            base.OnMouseDown(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            pressed = false;
            Invalidate();
            base.OnMouseUp(e);
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            Cursor = Enabled ? Cursors.Hand : Cursors.Default;
            Invalidate();
            base.OnEnabledChanged(e);
        }

        protected override void OnTextChanged(EventArgs e)
        {
            Invalidate();
            base.OnTextChanged(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Ui.Smooth(g);
            (Color? fill, Color? border, Color fore, Color? fill2) = Colors();
            Rectangle r = new Rectangle(0, 0, Width, Height);

            if (fill2.HasValue && fill.HasValue)
            {
                Ui.Gradient(g, r, Radius, fill.Value, fill2.Value, true);
            }
            else if (fill.HasValue || border.HasValue)
            {
                Ui.Fill(g, r, Radius, fill ?? Color.Transparent, border, 1.4f);
            }

            if (!Enabled)
            {
                Ui.Fill(g, r, Radius, Color.FromArgb(120, 245, 247, 250));
                fore = Ui.Alpha(fore, 120);
            }

            Color foreground = ForeOverride ?? fore;
            Color iconColor = IconColor ?? foreground;

            if (!Enabled)
            {
                iconColor = Ui.Alpha(iconColor, 120);
            }

            if (Glyph != Glyph.None && string.IsNullOrEmpty(Text))
            {
                PaintGlyph(g, r, iconColor);
                return;
            }

            Font font = Bold ? Ui.Semi(FontPx) : Ui.F(FontPx);
            int iconSize = IconName != null || PictureName != null || Glyph != Glyph.None ? Ui.S(IconSize) : 0;
            int gap = iconSize > 0 && !string.IsNullOrEmpty(Text) ? Ui.S(IconGap) : 0;
            int lead = AlignLeft ? Ui.S(PaddingLeft) : Ui.S(12);
            int room = Width - lead - iconSize - gap - Ui.S(AlignLeft ? 8 : 12);
            bool wrapped = Wrap && Ui.Width(Text, font) > room;
            font = wrapped ? font : Ui.Fit(Text, font, room);
            int textWidth = wrapped ? room : Ui.Width(Text, font);
            int contentWidth = iconSize + gap + textWidth;
            int x = AlignLeft ? lead : Math.Max(lead, (Width - contentWidth) / 2);
            Rectangle iconBox = new Rectangle(x, (Height - iconSize) / 2, iconSize, iconSize);

            if (IconName != null)
            {
                Ui.Icon(g, IconName, iconBox, iconColor);
            }
            else if (PictureName != null)
            {
                Ui.Picture(g, PictureName, iconBox);
            }
            else if (Glyph != Glyph.None)
            {
                PaintGlyph(g, iconBox, iconColor);
            }

            if (wrapped)
            {
                TextFormatFlags flags = TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak;
                int textHeight = Math.Min(Height, TextRenderer.MeasureText(Text, font, new Size(room, int.MaxValue), flags | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix).Height);
                Ui.Text(g, Text, font, foreground, new Rectangle(x + iconSize + gap, (Height - textHeight) / 2, room, textHeight + 2), flags);
                return;
            }

            Ui.Text(g, Text, font, foreground, new Rectangle(x + iconSize + gap, 0, Math.Max(textWidth + Ui.S(6), Width - x - iconSize - gap), Height),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }

        private void PaintGlyph(Graphics g, Rectangle r, Color color)
        {
            int s = Math.Min(r.Width, r.Height);

            if (s > Ui.S(30) && Glyph is Glyph.ChevronLeft or Glyph.ChevronRight or Glyph.First or Glyph.Last or Glyph.ChevronDown)
            {
                s = Math.Max(Ui.S(18), s * 2 / 5);
            }

            Rectangle box = new Rectangle(r.X + (r.Width - s) / 2, r.Y + (r.Height - s) / 2, s, s);
            bool small = s <= Ui.S(30);
            Rectangle inner = small ? Rectangle.Inflate(box, -s / 6, -s / 6) : Rectangle.Inflate(box, -s * 3 / 10, -s * 3 / 10);

            switch (Glyph)
            {
                case Glyph.Minimize:
                    Ui.Line(g, color, inner.Left, box.Y + box.Height / 2f, inner.Right, box.Y + box.Height / 2f, 1.4f);
                    break;
                case Glyph.Maximize:
                    using (Pen pen = new Pen(color, Math.Max(1f, 1.4f * Ui.K)))
                    {
                        g.DrawRectangle(pen, Rectangle.Inflate(inner, -Ui.S(2), -Ui.S(2)));
                    }

                    break;
                case Glyph.Close:
                case Glyph.Cross:
                    Ui.Cross(g, small ? inner : Rectangle.Inflate(inner, -Ui.S(2), -Ui.S(2)), color, Glyph == Glyph.Close ? 1.4f : 2.2f);
                    break;
                case Glyph.Back:
                    Ui.Arrow(g, new Rectangle(inner.X, inner.Y + inner.Height / 4, inner.Width, inner.Height / 2), color, 2.6f);
                    break;
                case Glyph.Check:
                    Ui.Check(g, box, color, 3f);
                    break;
                case Glyph.ChevronLeft:
                    g.TranslateTransform(box.X + box.Width, box.Y + box.Height);
                    g.RotateTransform(180);
                    Ui.Chevron(g, new Rectangle(0, 0, box.Width, box.Height), color, 2f, false);
                    g.ResetTransform();
                    break;
                case Glyph.ChevronRight:
                    Ui.Chevron(g, box, color, 2f, false);
                    break;
                case Glyph.ChevronDown:
                    Ui.Chevron(g, box, color, 2.2f, true);
                    break;
                case Glyph.First:
                case Glyph.Last:
                    int offset = s / 7;
                    for (int i = -1; i <= 1; i += 2)
                    {
                        Rectangle part = new Rectangle(box.X + i * offset, box.Y, box.Width, box.Height);

                        if (Glyph == Glyph.Last)
                        {
                            Ui.Chevron(g, part, color, 2f, false);
                        }
                        else
                        {
                            g.TranslateTransform(part.X + part.Width, part.Y + part.Height);
                            g.RotateTransform(180);
                            Ui.Chevron(g, new Rectangle(0, 0, part.Width, part.Height), color, 2f, false);
                            g.ResetTransform();
                        }
                    }

                    break;
            }
        }

        private (Color? Fill, Color? Border, Color Fore, Color? Fill2) Colors()
        {
            bool active = hover || pressed;

            return Style switch
            {
                BtnStyle.Primary => (active ? Ui.BlueDark : Ui.BlueLight, null, Color.White, active ? Ui.Hex("#0B55AE") : Ui.Blue),
                BtnStyle.Outline => (active ? Ui.Hex("#EEF6FF") : Color.White, Ui.Hex("#7FB3EA"), Ui.Blue, null),
                BtnStyle.Success => (active ? Ui.GreenDark : Ui.Green, null, Color.White, null),
                BtnStyle.Danger => (active ? Ui.Hex("#FBDDE0") : Ui.RedSoft, Ui.Hex("#EE9AA0"), Ui.Red, null),
                BtnStyle.Warning => (active ? Ui.Hex("#FFEFC2") : Ui.Hex("#FFF8E1"), Ui.Hex("#F5C66A"), Ui.Hex("#E08A00"), null),
                BtnStyle.Neutral => (active ? Ui.Hex("#EEF1F5") : Color.White, Ui.Hex("#B9C3D0"), Ui.Hex("#4B5563"), null),
                BtnStyle.Ghost => (active ? Ui.Hex("#E3EEFA") : null, null, Ui.Navy, null),
                BtnStyle.Nav => (active ? Ui.Hex("#E1EEFB") : null, null, Ui.Ink, null),
                BtnStyle.NavActive => (Ui.NavActive, null, Ui.NavActiveText, null),
                BtnStyle.Page => (Color.White, Ui.Hex("#D6E2EF"), Ui.Gray, null),
                BtnStyle.PageActive => (Ui.Blue, null, Color.White, null),
                BtnStyle.Tab => (active ? Ui.Hex("#EEF5FD") : null, null, Ui.Gray, null),
                BtnStyle.TabActive => (Ui.Hex("#D7E9FB"), null, Ui.NavActiveText, null),
                BtnStyle.Link => (null, null, active ? Ui.BlueDark : Ui.Blue, null),
                BtnStyle.Window => (active ? Ui.Hex("#C9DDF3") : null, null, Ui.Ink, null),
                _ => (active ? Ui.Hex("#E81123") : null, null, active ? Color.White : Ui.Ink, null)
            };
        }
    }
}
