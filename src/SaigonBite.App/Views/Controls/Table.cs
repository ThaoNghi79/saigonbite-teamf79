using System.Drawing.Drawing2D;

namespace SaigonBite.Views.Controls
{
    public class Column<T>
    {
        public Column(string header, float width, Action<Graphics, Rectangle, T> draw, HorizontalAlignment align = HorizontalAlignment.Left)
        {
            Header = header;
            Width = width;
            Draw = draw;
            Align = align;
        }

        public string Header { get; }
        public float Width { get; }
        public Action<Graphics, Rectangle, T> Draw { get; }
        public HorizontalAlignment Align { get; }
        public bool Clickable { get; set; }
    }

    public class Table<T> : Control
    {
        private int hoverRow = -1;
        private int scroll;

        public Table()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor | ControlStyles.Selectable, true);
            BackColor = Color.Transparent;
        }

        public event Action<T>? RowClick;
        public event Action<T>? RowDoubleClick;
        public event Action<T, int>? CellClick;

        public List<Column<T>> Columns { get; } = new List<Column<T>>();
        public List<T> Rows { get; private set; } = new List<T>();
        public float HeaderHeight { get; set; } = 62f;
        public float RowHeight { get; set; } = 84f;
        public float HeaderFontPx { get; set; } = 19f;
        public bool ShowHeader { get; set; } = true;
        public bool CardRows { get; set; }
        public bool SelectionBox { get; set; }
        public bool ShowLines { get; set; } = true;
        public Color HeaderBack { get; set; } = Ui.TableHead;
        public float HeaderRadius { get; set; } = 14f;
        public float RowGap { get; set; }
        public float LinePadding { get; set; }
        public int SelectedIndex { get; set; } = -1;
        public string EmptyText { get; set; } = string.Empty;
        public bool HoverHighlight { get; set; } = true;

        public T? Selected => SelectedIndex >= 0 && SelectedIndex < Rows.Count ? Rows[SelectedIndex] : default;

        public void SetRows(List<T> rows, int selected = -1)
        {
            Rows = rows;
            SelectedIndex = selected;
            scroll = 0;
            Invalidate();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int row = HitRow(e.Location);
            int col = HitColumn(e.X);

            if (row != hoverRow)
            {
                hoverRow = row;
                Invalidate();
            }

            Cursor = row >= 0 && (RowClick != null || (col >= 0 && Columns[col].Clickable)) ? Cursors.Hand : Cursors.Default;
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            hoverRow = -1;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            int content = (int)(Rows.Count * Ui.S(RowHeight + RowGap)) + Top0();
            int max = Math.Max(0, content - Height);
            scroll = Math.Max(0, Math.Min(max, scroll - Math.Sign(e.Delta) * Ui.S(RowHeight)));
            Invalidate();
            base.OnMouseWheel(e);
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            Focus();
            int row = HitRow(e.Location);

            if (row >= 0)
            {
                SelectedIndex = row;
                Invalidate();
                int col = HitColumn(e.X);

                if (col >= 0 && Columns[col].Clickable)
                {
                    CellClick?.Invoke(Rows[row], col);
                }
                else
                {
                    RowClick?.Invoke(Rows[row]);
                }
            }

            base.OnMouseClick(e);
        }

        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            int row = HitRow(e.Location);

            if (row >= 0)
            {
                RowDoubleClick?.Invoke(Rows[row]);
            }

            base.OnMouseDoubleClick(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Ui.Smooth(e.Graphics);
            Dictionary<string, float> scales = Ui.Measure(m => PaintTable(m));
            Ui.Even(scales, () => PaintTable(e.Graphics));
        }

        private void PaintTable(Graphics g)
        {
            float total = Columns.Sum(c => c.Width);
            float ratio = total > 0 ? Width / (total * Ui.K) : 1f;

            if (ShowHeader)
            {
                Rectangle head = new Rectangle(0, 0, Width, Ui.S(HeaderHeight));
                Ui.Fill(g, head, HeaderRadius, HeaderBack);
                int x = 0;

                foreach (Column<T> column in Columns)
                {
                    int w = (int)Math.Round(column.Width * Ui.K * ratio);
                    TextFormatFlags flags = TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak | AlignFlag(column.Align);
                    Ui.Text(g, column.Header, Ui.Semi(HeaderFontPx), Ui.Hex("#1E3558"), new Rectangle(x + Ui.S(14), 0, w - Ui.S(28), head.Height), flags);
                    x += w;
                }
            }

            GraphicsState state = g.Save();
            g.SetClip(new Rectangle(0, Top0(), Width, Height - Top0()));

            if (Rows.Count == 0 && !string.IsNullOrEmpty(EmptyText))
            {
                Ui.Center(g, EmptyText, Ui.F(19), Ui.Muted, new Rectangle(0, Top0(), Width, Ui.S(140)));
            }

            for (int i = 0; i < Rows.Count; i++)
            {
                Rectangle row = RowRect(i);

                if (row.Bottom < 0 || row.Top > Height)
                {
                    continue;
                }

                bool selected = i == SelectedIndex && SelectionBox;

                if (CardRows || selected)
                {
                    Color fill = selected ? Ui.Hex("#EAF4FE") : i == hoverRow && HoverHighlight ? Ui.Hex("#F5F9FE") : Color.White;
                    Color border = selected ? Ui.Hex("#6FB1EE") : Ui.Hex("#E3ECF5");
                    Ui.Fill(g, Rectangle.Inflate(row, -Ui.S(1), -Ui.S(1)), 14f, fill, border, selected ? 1.8f : 1f);
                }
                else if (i == hoverRow && HoverHighlight)
                {
                    using SolidBrush brush = new SolidBrush(Ui.Hex("#F4F8FD"));
                    g.FillRectangle(brush, row);
                }

                if (ShowLines && !CardRows && !selected && i < Rows.Count - 1)
                {
                    Ui.Line(g, Ui.Divider, Ui.S(LinePadding), row.Bottom - 1, Width - Ui.S(LinePadding), row.Bottom - 1);
                }

                int x = 0;

                foreach (Column<T> column in Columns)
                {
                    int w = (int)Math.Round(column.Width * Ui.K * ratio);
                    column.Draw(g, new Rectangle(x, row.Y, w, row.Height), Rows[i]);
                    x += w;
                }
            }

            g.Restore(state);
        }

        private int Top0()
        {
            return ShowHeader ? Ui.S(HeaderHeight) + Ui.S(RowGap > 0 ? RowGap : 0) : 0;
        }

        private Rectangle RowRect(int index)
        {
            int step = Ui.S(RowHeight + RowGap);
            return new Rectangle(0, Top0() + index * step - scroll, Width, Ui.S(RowHeight));
        }

        private int HitRow(Point p)
        {
            if (p.Y < Top0())
            {
                return -1;
            }

            for (int i = 0; i < Rows.Count; i++)
            {
                if (RowRect(i).Contains(p))
                {
                    return i;
                }
            }

            return -1;
        }

        private int HitColumn(int px)
        {
            float total = Columns.Sum(c => c.Width);
            float ratio = total > 0 ? Width / (total * Ui.K) : 1f;
            int x = 0;

            for (int i = 0; i < Columns.Count; i++)
            {
                int w = (int)Math.Round(Columns[i].Width * Ui.K * ratio);

                if (px >= x && px < x + w)
                {
                    return i;
                }

                x += w;
            }

            return -1;
        }

        private static TextFormatFlags AlignFlag(HorizontalAlignment align)
        {
            return Grid.AlignFlag(align);
        }
    }

    public static class Grid
    {
        public static TextFormatFlags AlignFlag(HorizontalAlignment align)
        {
            return align switch
            {
                HorizontalAlignment.Center => TextFormatFlags.HorizontalCenter,
                HorizontalAlignment.Right => TextFormatFlags.Right,
                _ => TextFormatFlags.Left
            };
        }

        public static void Cell(Graphics g, Rectangle r, string? text, Font font, Color color, HorizontalAlignment align = HorizontalAlignment.Left, float pad = 14f)
        {
            Ui.Text(g, text, font, color, new Rectangle(r.X + Ui.S(pad), r.Y, r.Width - Ui.S(pad * 2), r.Height),
                TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | AlignFlag(align));
        }
    }
}
