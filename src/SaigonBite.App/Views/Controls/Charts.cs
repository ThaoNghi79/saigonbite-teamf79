using System.Drawing.Drawing2D;

namespace SaigonBite.Views.Controls
{
    public static class Charts
    {
        public static void Progress(Graphics g, Rectangle r, decimal ratio, Color fill, Color? track = null)
        {
            Ui.Fill(g, r, r.Height / 2f / Ui.K, track ?? Ui.Hex("#E3ECF6"));
            int w = (int)Math.Round(r.Width * (double)Math.Max(0m, Math.Min(1m, ratio)));

            if (w > 0)
            {
                Ui.Fill(g, new Rectangle(r.X, r.Y, Math.Max(w, r.Height), r.Height), r.Height / 2f / Ui.K, fill);
            }
        }

        public static void Bars(Graphics g, Rectangle plot, List<string> categories, List<(string Name, Color Color, List<decimal> Values)> series, string axisTitle, Func<decimal, string> valueLabel)
        {
            decimal max = series.SelectMany(s => s.Values).DefaultIfEmpty(0m).Max();
            decimal step = NiceStep(max <= 0 ? 1m : max / 6m);
            decimal top = Math.Max(step, Math.Ceiling(max / step) * step);

            if (max > top - step * 0.15m)
            {
                top += step;
            }

            int ticks = (int)(top / step);
            Font tickFont = Ui.F(16);
            int labelWidth = Ui.S(52);
            Rectangle area = new Rectangle(plot.X + labelWidth + Ui.S(26), plot.Y + Ui.S(10), plot.Width - labelWidth - Ui.S(30), plot.Height - Ui.S(44));

            GraphicsState state = g.Save();
            g.TranslateTransform(plot.X + Ui.S(12), area.Y + area.Height / 2f);
            g.RotateTransform(-90);
            Ui.Center(g, axisTitle, Ui.F(16), Ui.Gray, new Rectangle(-area.Height / 2, -Ui.S(14), area.Height, Ui.S(28)));
            g.Restore(state);

            for (int i = 0; i <= ticks; i++)
            {
                int y = area.Bottom - (int)Math.Round(area.Height * i / (double)ticks);
                Ui.Line(g, i == 0 ? Ui.Hex("#9FB0C4") : Ui.Hex("#E3EAF2"), area.X, y, area.Right, y, 1f);
                Ui.Right(g, Labels.Number(step * i, step < 0.1m ? 2 : 1), tickFont, Ui.Gray, new Rectangle(plot.X + Ui.S(26), y - Ui.S(12), labelWidth, Ui.S(24)));
            }

            if (categories.Count == 0)
            {
                return;
            }

            float group = area.Width / (float)categories.Count;
            float barWidth = Math.Min(group * 0.33f, Ui.S(110));

            for (int c = 0; c < categories.Count; c++)
            {
                float start = area.X + group * c + (group - barWidth * series.Count) / 2f;

                for (int s = 0; s < series.Count; s++)
                {
                    decimal value = series[s].Values[c];
                    int h = top > 0 ? (int)Math.Round(area.Height * (double)(value / top)) : 0;
                    Rectangle bar = new Rectangle((int)(start + barWidth * s), area.Bottom - h, (int)barWidth, h);

                    if (h > 0)
                    {
                        using GraphicsPath path = TopRounded(bar, Ui.S(4));
                        using SolidBrush brush = new SolidBrush(series[s].Color);
                        g.FillPath(brush, path);
                    }

                    Ui.Center(g, valueLabel(value), Ui.Semi(17), Ui.Ink, new Rectangle(bar.X - Ui.S(20), bar.Y - Ui.S(30), bar.Width + Ui.S(40), Ui.S(26)));
                }

                Ui.Center(g, categories[c], Ui.F(17), Ui.Ink, new Rectangle((int)(area.X + group * c), area.Bottom + Ui.S(8), (int)group, Ui.S(28)));
            }
        }

        public static void Stacked(Graphics g, Rectangle r, List<(decimal Value, Color Color)> parts, decimal total)
        {
            Ui.Fill(g, r, 2f, Ui.Hex("#EEF3F9"));

            if (total <= 0)
            {
                return;
            }

            float x = r.X;

            foreach ((decimal value, Color color) in parts)
            {
                float w = (float)(r.Width * (double)(value / total));

                if (w <= 0)
                {
                    continue;
                }

                using SolidBrush brush = new SolidBrush(color);
                g.FillRectangle(brush, x, r.Y, w, r.Height);
                x += w;
            }
        }

        public static void Donut(Graphics g, Rectangle r, List<(decimal Value, Color Color)> parts, float thickness)
        {
            decimal total = parts.Sum(p => p.Value);
            int t = Ui.S(thickness);
            Rectangle ring = Rectangle.Inflate(r, -t / 2, -t / 2);

            using (Pen track = new Pen(Ui.Hex("#E6EDF5"), t))
            {
                g.DrawEllipse(track, ring);
            }

            if (total <= 0)
            {
                return;
            }

            float angle = -90f + (float)(360.0 * (double)(parts.Count > 1 ? -parts[parts.Count - 1].Value / total : 0));

            foreach ((decimal value, Color color) in parts)
            {
                float sweep = (float)(360.0 * (double)(value / total));

                if (sweep <= 0)
                {
                    continue;
                }

                using Pen pen = new Pen(color, t);
                g.DrawArc(pen, ring, angle, sweep);
                angle += sweep;
            }
        }

        private static GraphicsPath TopRounded(Rectangle r, int radius)
        {
            GraphicsPath path = new GraphicsPath();
            int d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));

            if (d <= 1)
            {
                path.AddRectangle(r);
                return path;
            }

            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddLine(r.Right, r.Y + d / 2, r.Right, r.Bottom);
            path.AddLine(r.Right, r.Bottom, r.X, r.Bottom);
            path.CloseFigure();
            return path;
        }

        private static decimal NiceStep(decimal raw)
        {
            double exponent = Math.Floor(Math.Log10((double)raw));
            decimal magnitude = (decimal)Math.Pow(10, exponent);
            decimal fraction = raw / magnitude;
            decimal nice = fraction <= 1m ? 1m : fraction <= 2m ? 2m : fraction <= 2.5m ? 2.5m : fraction <= 5m ? 5m : 10m;
            return nice * magnitude;
        }
    }
}
