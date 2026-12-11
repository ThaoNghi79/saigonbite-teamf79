namespace SaigonBite.Views.Controls
{
    public class Select : Control
    {
        private readonly List<string> items = new List<string>();
        private int selectedIndex = -1;
        private bool hover;

        public Select()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
        }

        public event EventHandler? SelectedIndexChanged;

        public string? IconName { get; set; }
        public string? Prefix { get; set; }
        public string Placeholder { get; set; } = string.Empty;
        public float FontPx { get; set; } = 19f;
        public bool Error { get; set; }

        public List<string> Items => items;

        public int SelectedIndex
        {
            get => selectedIndex;
            set
            {
                int next = value < -1 || value >= items.Count ? -1 : value;

                if (next == selectedIndex)
                {
                    return;
                }

                selectedIndex = next;
                Error = false;
                Invalidate();
                SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        public void SetItems(IEnumerable<string> values, int selected = 0)
        {
            items.Clear();
            items.AddRange(values);
            selectedIndex = items.Count == 0 ? -1 : Math.Min(Math.Max(selected, -1), items.Count - 1);
            Invalidate();
        }

        private bool Fixed => items.Count <= 1;

        protected override void OnMouseEnter(EventArgs e)
        {
            hover = !Fixed;
            Cursor = Fixed ? Cursors.Default : Cursors.Hand;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            hover = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);

            if (!Enabled || Fixed)
            {
                return;
            }

            int row = Ui.S(44);
            int pad = Ui.S(6);
            SelectList list = new SelectList(items, selectedIndex, TextLeft(), FontPx) { Size = new Size(Width, items.Count * row + pad * 2) };
            ToolStripDropDown drop = new ToolStripDropDown { Padding = Padding.Empty, BackColor = Color.White, DropShadowEnabled = true, AutoSize = false };
            drop.Items.Add(new ToolStripControlHost(list) { Padding = Padding.Empty, Margin = Padding.Empty, AutoSize = false, Size = list.Size });
            drop.Size = list.Size;
            list.Picked += index =>
            {
                drop.Close();
                SelectedIndex = index;
            };
            drop.Closed += (s, args) => BeginInvoke(new Action(drop.Dispose));
            drop.Show(this, new Point(0, Height + Ui.S(4)));
        }

        private int TextLeft()
        {
            int x = Ui.S(16);

            if (IconName != null)
            {
                x += Ui.S(28) + Ui.S(12);
            }

            return x;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Ui.Smooth(g);
            Color border = Error ? Ui.Red : hover && Enabled ? Ui.Hex("#8DBBEA") : Ui.Hex("#C9D6E4");
            Color fill = !Enabled ? Ui.Hex("#F1F4F8") : Fixed ? Ui.Hex("#F4F8FD") : Color.White;
            Ui.Fill(g, new Rectangle(0, 0, Width - 1, Height - 1), 10f, fill, Fixed ? Ui.Hex("#D6E3F1") : border, 1.2f);

            int x = Ui.S(16);

            if (IconName != null)
            {
                int size = Ui.S(26);
                Ui.Icon(g, IconName, new Rectangle(x, (Height - size) / 2, size, size), Ui.Blue);
                x += Ui.S(28) + Ui.S(12);
            }

            Font font = Ui.F(FontPx);

            if (!string.IsNullOrEmpty(Prefix))
            {
                Ui.Text(g, Prefix, font, Ui.Gray, new Rectangle(x, 0, Width, Height));
                x += Ui.Width(Prefix, font) + Ui.S(8);
            }

            string text = selectedIndex >= 0 ? items[selectedIndex] : Placeholder;
            Color color = selectedIndex >= 0 ? Ui.Ink : Ui.Muted;
            int right = Fixed ? Ui.S(16) : Ui.S(48);
            Ui.Text(g, text, Fixed ? Ui.Semi(FontPx) : font, Enabled ? color : Ui.Muted, new Rectangle(x, 0, Width - x - right, Height), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

            if (!Fixed)
            {
                int chevron = Ui.S(16);
                Ui.Chevron(g, new Rectangle(Width - chevron - Ui.S(18), (Height - chevron) / 2, chevron, chevron), Ui.Hex("#2C3E5C"), 2f, true);
            }
        }
    }

    public class SelectList : Control
    {
        private readonly List<string> items;
        private readonly int selected;
        private readonly int textLeft;
        private readonly float fontPx;
        private int hover = -1;

        public SelectList(List<string> items, int selected, int textLeft, float fontPx)
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Color.White;
            Cursor = Cursors.Hand;
            this.items = items.ToList();
            this.selected = selected;
            this.textLeft = textLeft;
            this.fontPx = fontPx;
        }

        public event Action<int>? Picked;

        private int Row => Ui.S(44);
        private int Pad => Ui.S(6);

        private int IndexAt(int y)
        {
            int index = (y - Pad) / Row;
            return y < Pad || index >= items.Count ? -1 : index;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int index = IndexAt(e.Y);

            if (index != hover)
            {
                hover = index;
                Invalidate();
            }

            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            hover = -1;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            int index = IndexAt(e.Y);

            if (index >= 0)
            {
                Picked?.Invoke(index);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Ui.Smooth(g);
            g.Clear(Color.White);

            using (Pen pen = new Pen(Ui.Hex("#CFDCEA")))
            {
                g.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
            }

            Dictionary<string, float> scales = Ui.Measure(m => PaintRows(m));
            Ui.Even(scales, () => PaintRows(g));
        }

        private void PaintRows(Graphics g)
        {
            for (int i = 0; i < items.Count; i++)
            {
                Rectangle row = new Rectangle(Ui.S(6), Pad + i * Row, Width - Ui.S(12), Row);
                bool current = i == selected;

                if (current || i == hover)
                {
                    Ui.Fill(g, Rectangle.Inflate(row, 0, -Ui.S(2)), 8f, current ? Ui.Hex("#E3F0FD") : Ui.Hex("#F1F6FC"));
                }

                int check = Ui.S(16);
                Ui.Text(g, items[i], current ? Ui.Semi(fontPx) : Ui.F(fontPx), current ? Ui.NavActiveText : Ui.Ink,
                    new Rectangle(textLeft, row.Y, Width - textLeft - check - Ui.S(28), row.Height), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

                if (current)
                {
                    Ui.Check(g, new Rectangle(Width - check - Ui.S(20), row.Y + (row.Height - check) / 2, check, check), Ui.Blue, 2.4f);
                }
            }
        }
    }
}
