using System.Globalization;
using SaigonBite.Common;

namespace SaigonBite.Views.Controls
{
    public class DateBox : Control
    {
        private DateTime? value;

        public DateBox()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
        }

        public event EventHandler? ValueChanged;

        public float FontPx { get; set; } = 19f;
        public bool Error { get; set; }

        public DateTime? Value
        {
            get => value;
            set
            {
                this.value = value?.Date;
                Error = false;
                Invalidate();
                ValueChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            CalendarPanel calendar = new CalendarPanel(value, null, false);
            ToolStripDropDown drop = Calendars.Show(this, calendar, 0);
            calendar.Picked += day =>
            {
                drop.Close();
                Value = day;
            };
            calendar.Cleared += () =>
            {
                drop.Close();
                Value = null;
            };
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Ui.Smooth(g);
            Ui.Fill(g, new Rectangle(0, 0, Width, Height), 10f, Color.White, Error ? Ui.Red : Ui.Hex("#C9D6E4"), 1.2f);
            string text = value.HasValue ? Labels.Date(value.Value) : "dd/mm/yyyy";
            Ui.Text(g, text, Ui.F(FontPx), value.HasValue ? Ui.Ink : Ui.Muted, new Rectangle(Ui.S(16), 0, Width, Height));
            int size = Ui.S(30);
            Ui.Icon(g, "calendar", new Rectangle(Width - size - Ui.S(14), (Height - size) / 2, size, size), Ui.Hex("#3B4C66"));
        }
    }

    public class DateRangeBox : Control
    {
        public DateRangeBox()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
        }

        public event EventHandler? RangeChanged;

        public DateTime? From { get; private set; }
        public DateTime? To { get; private set; }
        public float FontPx { get; set; } = 19f;

        public void SetRange(DateTime? from, DateTime? to)
        {
            From = from?.Date;
            To = to?.Date;
            Invalidate();
        }

        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            CalendarPanel calendar = new CalendarPanel(From, To, true);
            ToolStripDropDown drop = Calendars.Show(this, calendar, Width - calendar.Width);
            calendar.Applied += (first, last) =>
            {
                drop.Close();
                SetRange(first, last);
                RangeChanged?.Invoke(this, EventArgs.Empty);
            };
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Ui.Smooth(g);
            Ui.Fill(g, new Rectangle(0, 0, Width, Height), 10f, Color.White, Ui.Hex("#C9D6E4"), 1.2f);
            int size = Ui.S(30);
            Ui.Icon(g, "calendar", new Rectangle(Ui.S(18), (Height - size) / 2, size, size), Ui.Hex("#3B4C66"));
            string text = From.HasValue && To.HasValue ? Labels.Date(From.Value) + " – " + Labels.Date(To.Value) : Lang.T("Tất cả thời gian", "All dates");
            Ui.Text(g, text, Ui.F(FontPx), Ui.Ink, new Rectangle(Ui.S(64), 0, Width - Ui.S(110), Height), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            int chevron = Ui.S(22);
            Ui.Chevron(g, new Rectangle(Width - chevron - Ui.S(18), (Height - chevron) / 2, chevron, chevron), Ui.Hex("#2C3E5C"), 2.2f, true);
        }
    }

    public class TickBox : Control
    {
        private bool isChecked;

        public TickBox()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
        }

        public float FontPx { get; set; } = 19f;

        public bool Checked
        {
            get => isChecked;
            set
            {
                isChecked = value;
                Invalidate();
            }
        }

        protected override void OnClick(EventArgs e)
        {
            Checked = !Checked;
            base.OnClick(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Ui.Smooth(g);
            int size = Ui.S(30);
            Rectangle box = new Rectangle(1, (Height - size) / 2, size, size);

            if (isChecked)
            {
                Ui.Fill(g, box, 6f, Ui.Blue);
                Ui.Check(g, box, Color.White, 2.6f);
            }
            else
            {
                Ui.Fill(g, box, 6f, Color.White, Ui.Hex("#A9B6C6"), 1.4f);
            }

            Ui.Text(g, Text, Ui.F(FontPx), Ui.Ink, new Rectangle(size + Ui.S(16), 0, Width, Height));
        }
    }

    public static class Calendars
    {
        public static ToolStripDropDown Show(Control owner, CalendarPanel calendar, int x)
        {
            ToolStripDropDown drop = new ToolStripDropDown { Padding = Padding.Empty, BackColor = Color.White, DropShadowEnabled = true, AutoSize = false };
            drop.Items.Add(new ToolStripControlHost(calendar) { Padding = Padding.Empty, Margin = Padding.Empty, AutoSize = false, Size = calendar.Size });
            drop.Size = calendar.Size;
            drop.Closed += (s, args) => owner.BeginInvoke(new Action(drop.Dispose));
            drop.Show(owner, new Point(x, owner.Height + Ui.S(4)));
            return drop;
        }
    }

    public class CalendarPanel : Control
    {
        private const float PanelWidth = 336f;
        private const float Pad = 16f;
        private const float CellHeight = 40f;
        private const float GridTop = 92f;

        private readonly bool range;
        private readonly Btn apply;
        private DateTime month;
        private int hover = -1;

        public CalendarPanel(DateTime? start, DateTime? end, bool range)
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Color.White;
            Cursor = Cursors.Hand;
            this.range = range;
            Start = start?.Date;
            End = end?.Date;
            DateTime anchor = Start ?? DateTime.Today;
            month = new DateTime(anchor.Year, anchor.Month, 1);
            Size = new Size(Ui.S(PanelWidth), Ui.S(GridTop + 6 * CellHeight + 76));

            Btn previous = new Btn { Style = BtnStyle.Ghost, Glyph = Glyph.ChevronLeft, Radius = 8f, Bounds = new Rectangle(Ui.S(Pad), Ui.S(12), Ui.S(36), Ui.S(36)) };
            Btn next = new Btn { Style = BtnStyle.Ghost, Glyph = Glyph.ChevronRight, Radius = 8f, Bounds = new Rectangle(Width - Ui.S(Pad + 36), Ui.S(12), Ui.S(36), Ui.S(36)) };
            previous.Click += (s, e) => ShiftMonth(-1);
            next.Click += (s, e) => ShiftMonth(1);

            int top = Ui.S(GridTop + 6 * CellHeight + 24);
            int half = (Width - Ui.S(Pad * 2 + 10)) / 2;
            Btn first = new Btn
            {
                Style = BtnStyle.Outline,
                Text = range ? Lang.T("Tất cả thời gian", "All dates") : Lang.T("Hôm nay", "Today"),
                FontPx = 16f,
                Radius = 8f,
                Bounds = new Rectangle(Ui.S(Pad), top, half, Ui.S(38))
            };
            apply = new Btn
            {
                Style = range ? BtnStyle.Primary : BtnStyle.Neutral,
                Text = range ? Lang.T("Áp dụng", "Apply") : Lang.T("Xóa ngày", "Clear"),
                FontPx = 16f,
                Radius = 8f,
                Enabled = !range || Start.HasValue,
                Bounds = new Rectangle(Width - Ui.S(Pad) - half, top, half, Ui.S(38))
            };
            first.Click += (s, e) =>
            {
                if (range)
                {
                    Applied?.Invoke(null, null);
                }
                else
                {
                    Picked?.Invoke(DateTime.Today);
                }
            };
            apply.Click += (s, e) =>
            {
                if (!range)
                {
                    Cleared?.Invoke();
                }
                else if (Start.HasValue)
                {
                    Applied?.Invoke(Start, End ?? Start);
                }
            };
            Controls.Add(previous);
            Controls.Add(next);
            Controls.Add(first);
            Controls.Add(apply);
        }

        public event Action<DateTime>? Picked;
        public event Action? Cleared;
        public event Action<DateTime?, DateTime?>? Applied;

        public DateTime? Start { get; private set; }
        public DateTime? End { get; private set; }

        private DateTime GridStart => month.AddDays(-(((int)month.DayOfWeek + 6) % 7));

        private float CellWidth => (PanelWidth - Pad * 2) / 7f;

        private void ShiftMonth(int months)
        {
            month = month.AddMonths(months);
            hover = -1;
            Invalidate();
        }

        private int HitCell(Point p)
        {
            int col = (int)Math.Floor((p.X - Ui.S(Pad)) / (CellWidth * Ui.K));
            int row = (int)Math.Floor((p.Y - Ui.S(GridTop)) / (CellHeight * Ui.K));
            return col >= 0 && col < 7 && row >= 0 && row < 6 && p.Y >= Ui.S(GridTop) ? row * 7 + col : -1;
        }

        private Rectangle CellRect(int index)
        {
            int x = Ui.S(Pad + index % 7 * CellWidth);
            int y = Ui.S(GridTop + index / 7 * CellHeight);
            return new Rectangle(x, y, Ui.S(Pad + (index % 7 + 1) * CellWidth) - x, Ui.S(CellHeight));
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int cell = HitCell(e.Location);

            if (cell != hover)
            {
                hover = cell;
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
            int cell = HitCell(e.Location);

            if (cell < 0)
            {
                return;
            }

            DateTime day = GridStart.AddDays(cell);

            if (!range)
            {
                Start = day;
                Invalidate();
                Picked?.Invoke(day);
                return;
            }

            if (!Start.HasValue || End.HasValue)
            {
                Start = day;
                End = null;
            }
            else if (day < Start.Value)
            {
                End = Start;
                Start = day;
            }
            else
            {
                End = day;
            }

            if (day.Month != month.Month)
            {
                month = new DateTime(day.Year, day.Month, 1);
            }

            apply.Enabled = true;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Ui.Smooth(g);

            using (Pen border = new Pen(Ui.Hex("#CFDCEA")))
            {
                g.DrawRectangle(border, 0, 0, Width - 1, Height - 1);
            }

            string title = Lang.English ? month.ToString("MMMM yyyy", CultureInfo.GetCultureInfo("en-US")) : "Tháng " + month.Month + ", " + month.Year;
            Ui.Center(g, title, Ui.Semi(18), Ui.Navy, new Rectangle(Ui.S(Pad + 44), Ui.S(12), Width - Ui.S(Pad * 2 + 88), Ui.S(36)));

            string[] days = Lang.English ? new[] { "Mo", "Tu", "We", "Th", "Fr", "Sa", "Su" } : new[] { "T2", "T3", "T4", "T5", "T6", "T7", "CN" };

            for (int i = 0; i < 7; i++)
            {
                Rectangle cell = CellRect(i);
                Ui.Center(g, days[i], Ui.Semi(15), Ui.Gray, new Rectangle(cell.X, Ui.S(58), cell.Width, Ui.S(28)));
            }

            DateTime gridStart = GridStart;
            int circle = Ui.S(34);

            for (int i = 0; i < 42; i++)
            {
                DateTime day = gridStart.AddDays(i);
                Rectangle cell = CellRect(i);
                Rectangle dot = new Rectangle(cell.X + (cell.Width - circle) / 2, cell.Y + (cell.Height - circle) / 2, circle, circle);
                bool picked = day == Start || (range && day == End);

                if (range && Start.HasValue && End.HasValue && day >= Start.Value && day <= End.Value && Start != End)
                {
                    int left = day == Start ? dot.X + circle / 2 : cell.X;
                    int right = day == End ? dot.X + circle / 2 : cell.Right;
                    using SolidBrush band = new SolidBrush(Ui.Hex("#E3F0FD"));
                    g.FillRectangle(band, left, dot.Y, right - left, circle);
                }

                if (picked)
                {
                    Ui.Dot(g, Ui.Blue, dot);
                }
                else if (i == hover)
                {
                    Ui.Dot(g, Ui.Hex("#EEF5FD"), dot);
                }

                if (day == DateTime.Today && !picked)
                {
                    using Pen ring = new Pen(Ui.Blue, 1.4f * Ui.K);
                    g.DrawEllipse(ring, Rectangle.Inflate(dot, -1, -1));
                }

                Color color = picked ? Color.White : day.Month != month.Month ? Ui.Hex("#B4BFCC") : Ui.Ink;
                Ui.Center(g, day.Day.ToString(), picked ? Ui.Semi(16) : Ui.F(16), color, dot);
            }

            int line = Ui.S(GridTop + 6 * CellHeight + 12);
            Ui.Line(g, Ui.Divider, Ui.S(Pad), line, Width - Ui.S(Pad), line);
        }
    }
}
