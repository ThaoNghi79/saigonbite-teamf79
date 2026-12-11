using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace SaigonBite.Views.Controls
{
    public static class Ui
    {
        public const float DesignWidth = 1536f;
        public const float DesignHeight = 1024f;

        private static readonly Dictionary<string, Font> Fonts = new Dictionary<string, Font>();
        private static readonly Dictionary<string, Image> Images = new Dictionary<string, Image>();
        private static readonly Dictionary<string, Bitmap> Scaled = new Dictionary<string, Bitmap>();
        private static readonly Dictionary<string, int> Widths = new Dictionary<string, int>();

        public static float K { get; private set; } = 1f;
        public static float KX { get; private set; } = 1f;
        public static float KY { get; private set; } = 1f;

        public static readonly Color Navy = Hex("#0F2A5F");
        public static readonly Color Ink = Hex("#1D2B45");
        public static readonly Color Gray = Hex("#5C6B82");
        public static readonly Color Muted = Hex("#8A98AD");
        public static readonly Color Blue = Hex("#1A73D9");
        public static readonly Color BlueDark = Hex("#0F62C4");
        public static readonly Color BlueLight = Hex("#2F95EA");
        public static readonly Color BlueSoft = Hex("#EAF4FE");
        public static readonly Color Border = Hex("#D5E3F1");
        public static readonly Color Divider = Hex("#E5EDF6");
        public static readonly Color CardFill = Hex("#FBFDFF");
        public static readonly Color MainTop = Hex("#F5F8FD");
        public static readonly Color MainBottom = Hex("#ECF4FD");
        public static readonly Color TitleBar = Hex("#DDECFB");
        public static readonly Color NavActive = Hex("#CDE4FA");
        public static readonly Color NavActiveText = Hex("#1462B8");
        public static readonly Color TableHead = Hex("#DDEEFC");
        public static readonly Color Green = Hex("#1E8E3E");
        public static readonly Color GreenDark = Hex("#17772F");
        public static readonly Color Red = Hex("#D93030");
        public static readonly Color RedSoft = Hex("#FDECEE");
        public static readonly Color Amber = Hex("#E08A00");
        public static readonly Color AmberSoft = Hex("#FFF4D8");

        public static string AssetDirectory => Path.Combine(AppContext.BaseDirectory, "Assets");

        public static string HubImageDirectory => Path.Combine(AppContext.BaseDirectory, "HubImages");

        public static string AvatarDirectory => Path.Combine(AppContext.BaseDirectory, "Avatars");

        public static Color Hex(string hex)
        {
            return ColorTranslator.FromHtml(hex);
        }

        public static Color Alpha(Color color, int alpha)
        {
            return Color.FromArgb(alpha, color);
        }

        public static void SetScale(float k)
        {
            SetScale(k, k);
        }

        public static void SetScale(float kx, float ky)
        {
            KX = Math.Max(0.45f, kx);
            KY = Math.Max(0.45f, ky);
            K = Math.Min(KX, KY);
            Fonts.Clear();
        }

        public static int S(float value)
        {
            return (int)Math.Round(value * K);
        }

        public static int SX(float value)
        {
            return (int)Math.Round(value * KX);
        }

        public static int SY(float value)
        {
            return (int)Math.Round(value * KY);
        }

        public static Rectangle RU(float x, float y, float w, float h)
        {
            int left = S(x);
            int top = S(y);
            return new Rectangle(left, top, S(x + w) - left, S(y + h) - top);
        }

        public static Rectangle R(float x, float y, float w, float h)
        {
            int left = SX(x);
            int top = SY(y);
            int width = SX(x + w) - left;
            int height = SY(y + h) - top;

            if (w == h && w <= 160f)
            {
                int side = S(w);
                return new Rectangle(left + (width - side) / 2, top + (height - side) / 2, side, side);
            }

            return new Rectangle(left, top, width, height);
        }

        public static Font F(float px, FontStyle style = FontStyle.Regular, bool semibold = false)
        {
            string key = px.ToString("0.0") + "|" + style + "|" + semibold;

            if (!Fonts.TryGetValue(key, out Font? font))
            {
                font = new Font(semibold ? "Segoe UI Semibold" : "Segoe UI", Math.Max(1f, px * K), style, GraphicsUnit.Pixel);
                Fonts[key] = font;
            }

            return font;
        }

        private static Dictionary<string, float>? recording;
        private static Dictionary<string, float>? evenScales;

        public static Dictionary<string, float> Measure(Action<Graphics> draw)
        {
            Dictionary<string, float> result = new Dictionary<string, float>();
            Dictionary<string, float>? saved = recording;
            recording = result;

            try
            {
                using Bitmap scratch = new Bitmap(1, 1);
                using Graphics g = Graphics.FromImage(scratch);
                draw(g);
            }
            finally
            {
                recording = saved;
            }

            return result;
        }

        public static void Even(Dictionary<string, float>? scales, Action draw)
        {
            Dictionary<string, float>? saved = evenScales;
            evenScales = scales;

            try
            {
                draw();
            }
            finally
            {
                evenScales = saved;
            }
        }

        public static Font Fit(string? text, Font font, int maxWidth, float minRatio = 0.7f)
        {
            if (recording == null && evenScales == null)
            {
                return FitOne(text, font, maxWidth, minRatio);
            }

            string slot = font.Size.ToString("0.0") + "|" + maxWidth;
            int width = Width(text, font);
            float need = width <= maxWidth || width == 0 || maxWidth <= 0 ? 1f : Math.Max(minRatio, maxWidth / (float)width);

            if (recording != null)
            {
                recording[slot] = recording.TryGetValue(slot, out float seen) ? Math.Min(seen, need) : need;
                return FitOne(text, font, maxWidth, minRatio);
            }

            if (evenScales != null && evenScales.TryGetValue(slot, out float scale) && scale < need)
            {
                float size = (float)Math.Floor(font.Size * scale * 2f) / 2f;
                string key = "fit|" + font.Name + "|" + size.ToString("0.0") + "|" + font.Style;

                if (!Fonts.TryGetValue(key, out Font? shared))
                {
                    shared = new Font(font.FontFamily, Math.Max(1f, size), font.Style, GraphicsUnit.Pixel);
                    Fonts[key] = shared;
                }

                return FitOne(text, shared, maxWidth, minRatio);
            }

            return FitOne(text, font, maxWidth, minRatio);
        }

        private static Font FitOne(string? text, Font font, int maxWidth, float minRatio)
        {
            int width = Width(text, font);

            if (width <= maxWidth || width == 0 || maxWidth <= 0)
            {
                return font;
            }

            float ratio = Math.Max(minRatio, maxWidth / (float)width);
            float size = (float)Math.Floor(font.Size * ratio * 2f) / 2f;
            string key = "fit|" + font.Name + "|" + size.ToString("0.0") + "|" + font.Style;

            if (!Fonts.TryGetValue(key, out Font? fitted))
            {
                fitted = new Font(font.FontFamily, Math.Max(1f, size), font.Style, GraphicsUnit.Pixel);
                Fonts[key] = fitted;
            }

            return Width(text, fitted) <= maxWidth || ratio <= minRatio ? fitted : FitOne(text, fitted, maxWidth, minRatio / ratio);
        }

        public static Font FitWrap(string text, Font font, int width, int height)
        {
            if (width <= 0 || height <= 0)
            {
                return font;
            }

            Font current = font;
            TextFormatFlags flags = TextFormatFlags.WordBreak | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix;

            for (int i = 0; i < 6; i++)
            {
                Size need = TextRenderer.MeasureText(text, current, new Size(width, int.MaxValue), flags);
                bool wordsFit = text.Split(' ', '\n').All(word => Width(word, current) <= width);

                if ((need.Height <= height + 1 && wordsFit) || current.Size <= font.Size * 0.72f)
                {
                    return current;
                }

                float size = (float)Math.Floor(current.Size * 0.92f * 2f) / 2f;
                string key = "wrap|" + font.Name + "|" + size.ToString("0.0") + "|" + font.Style;

                if (!Fonts.TryGetValue(key, out Font? next))
                {
                    next = new Font(font.FontFamily, Math.Max(1f, size), font.Style, GraphicsUnit.Pixel);
                    Fonts[key] = next;
                }

                current = next;
            }

            return current;
        }

        public static Font Bold(float px)
        {
            return F(px, FontStyle.Bold);
        }

        public static Font Semi(float px)
        {
            return F(px, FontStyle.Regular, true);
        }

        public static void Blit(Graphics g, Image image, int x, int y)
        {
            g.DrawImage(image, new Rectangle(x, y, image.Width, image.Height), 0, 0, image.Width, image.Height, GraphicsUnit.Pixel);
        }

        public static void Smooth(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.CompositingQuality = CompositingQuality.HighQuality;
        }

        public static GraphicsPath Round(RectangleF r, float radius)
        {
            GraphicsPath path = new GraphicsPath();
            float d = Math.Min(radius * 2f, Math.Min(r.Width, r.Height));

            if (d <= 1f)
            {
                path.AddRectangle(r);
                return path;
            }

            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        public static void Fill(Graphics g, Rectangle r, float radius, Color fill, Color? border = null, float borderWidth = 1f)
        {
            RectangleF rf = new RectangleF(r.X + 0.5f, r.Y + 0.5f, r.Width - 1f, r.Height - 1f);
            using GraphicsPath path = Round(rf, radius * K);
            using (SolidBrush brush = new SolidBrush(fill))
            {
                g.FillPath(brush, path);
            }

            if (border.HasValue && border.Value.A > 0)
            {
                using Pen pen = new Pen(border.Value, Math.Max(1f, borderWidth * K));
                g.DrawPath(pen, path);
            }
        }

        public static void Gradient(Graphics g, Rectangle r, float radius, Color top, Color bottom, bool horizontal = false)
        {
            if (r.Width <= 0 || r.Height <= 0)
            {
                return;
            }

            using GraphicsPath path = Round(new RectangleF(r.X, r.Y, r.Width, r.Height), radius * K);
            using LinearGradientBrush brush = new LinearGradientBrush(new Rectangle(r.X - 1, r.Y - 1, r.Width + 2, r.Height + 2), top, bottom, horizontal ? 0f : 90f);
            g.FillPath(brush, path);
        }

        public static void Shadow(Graphics g, Rectangle r, float radius, int strength = 14)
        {
            for (int i = 1; i <= 6; i++)
            {
                int spread = S(i * 2f);
                Rectangle s = new Rectangle(r.X - spread / 2, r.Y - spread / 2 + S(3), r.Width + spread, r.Height + spread);
                using GraphicsPath path = Round(s, (radius + i * 2f) * K);
                using SolidBrush brush = new SolidBrush(Color.FromArgb(Math.Max(1, strength - i * 2), 40, 90, 160));
                g.FillPath(brush, path);
            }
        }

        public static void Card(Graphics g, Rectangle r, float radius = 18f, Color? fill = null, Color? border = null, bool shadow = true)
        {
            if (shadow)
            {
                Shadow(g, r, radius, 10);
            }

            Fill(g, r, radius, fill ?? CardFill, border ?? Hex("#DCE8F4"));
        }

        public static void Line(Graphics g, Color color, float x1, float y1, float x2, float y2, float width = 1f)
        {
            using Pen pen = new Pen(color, Math.Max(1f, width * K));
            g.DrawLine(pen, x1, y1, x2, y2);
        }

        public static void Text(Graphics g, string? text, Font font, Color color, Rectangle r, TextFormatFlags flags = TextFormatFlags.Left | TextFormatFlags.VerticalCenter)
        {
            if (string.IsNullOrEmpty(text))
            {
                return;
            }

            if ((flags & TextFormatFlags.WordBreak) == 0 && text.IndexOf('\n') < 0)
            {
                font = Fit(text, font, r.Width);
            }
            else if ((flags & TextFormatFlags.WordBreak) != 0)
            {
                font = FitWrap(text, font, r.Width, r.Height);
            }

            TextRenderer.DrawText(g, text, font, r, color, flags | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.PreserveGraphicsClipping);
        }

        public static void Center(Graphics g, string? text, Font font, Color color, Rectangle r)
        {
            Text(g, text, font, color, r, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }

        public static void Right(Graphics g, string? text, Font font, Color color, Rectangle r)
        {
            Text(g, text, font, color, r, TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
        }

        public static void Wrap(Graphics g, string? text, Font font, Color color, Rectangle r, bool center = false)
        {
            Text(g, text, font, color, r, TextFormatFlags.WordBreak | TextFormatFlags.Top | (center ? TextFormatFlags.HorizontalCenter : TextFormatFlags.Left));
        }

        public static int Width(string? text, Font font)
        {
            if (string.IsNullOrEmpty(text))
            {
                return 0;
            }

            string key = font.Name + "|" + font.Size.ToString("0.00") + "|" + font.Style + "|" + text;

            if (!Widths.TryGetValue(key, out int width))
            {
                if (Widths.Count > 5000)
                {
                    Widths.Clear();
                }

                width = TextRenderer.MeasureText(text, font, Size.Empty, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix).Width;
                Widths[key] = width;
            }

            return width;
        }

        public static Bitmap? Resized(Image? image, int width, int height, Color? tint = null, RectangleF? source = null)
        {
            if (image == null || width <= 0 || height <= 0)
            {
                return null;
            }

            RectangleF from = source ?? new RectangleF(0, 0, image.Width, image.Height);
            string key = System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(image) + "|" + width + "x" + height + "|" + (tint?.ToArgb().ToString() ?? "-") + "|" + from;

            if (Scaled.TryGetValue(key, out Bitmap? cached))
            {
                return cached;
            }

            if (Scaled.Count > 600)
            {
                foreach (Bitmap old in Scaled.Values)
                {
                    old.Dispose();
                }

                Scaled.Clear();
            }

            Bitmap bitmap = new Bitmap(width, height);

            using (Graphics g = Graphics.FromImage(bitmap))
            using (ImageAttributes attributes = new ImageAttributes())
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.CompositingQuality = CompositingQuality.HighQuality;
                attributes.SetWrapMode(WrapMode.TileFlipXY);

                if (tint.HasValue)
                {
                    Color color = tint.Value;
                    attributes.SetColorMatrix(new ColorMatrix(new[]
                    {
                        new float[] { 0, 0, 0, 0, 0 },
                        new float[] { 0, 0, 0, 0, 0 },
                        new float[] { 0, 0, 0, 0, 0 },
                        new float[] { 0, 0, 0, color.A / 255f, 0 },
                        new float[] { color.R / 255f, color.G / 255f, color.B / 255f, 0, 1 }
                    }));
                }

                g.DrawImage(image, new Rectangle(0, 0, width, height), from.X, from.Y, from.Width, from.Height, GraphicsUnit.Pixel, attributes);
            }

            Scaled[key] = bitmap;
            return bitmap;
        }

        public static Image? Img(string name)
        {
            if (Images.TryGetValue(name, out Image? cached))
            {
                return cached;
            }

            string path = Path.Combine(AssetDirectory, name);

            if (!File.Exists(path))
            {
                return null;
            }

            Image image;

            using (FileStream stream = File.OpenRead(path))
            using (Image loaded = Image.FromStream(stream))
            {
                image = new Bitmap(loaded);
            }

            Images[name] = image;
            return image;
        }

        public static Image? HubImage(string? imagePath)
        {
            if (string.IsNullOrWhiteSpace(imagePath))
            {
                return null;
            }

            string uploaded = Path.Combine(HubImageDirectory, imagePath);
            return File.Exists(uploaded) ? FileImage(uploaded) : Img(imagePath);
        }

        public static Image? FileImage(string path)
        {
            if (!File.Exists(path))
            {
                return null;
            }

            string key = "file:" + path + ":" + File.GetLastWriteTimeUtc(path).Ticks;

            if (!Images.TryGetValue(key, out Image? image))
            {
                try
                {
                    using FileStream stream = File.OpenRead(path);
                    using Image loaded = Image.FromStream(stream);
                    image = new Bitmap(loaded);
                }
                catch (ArgumentException)
                {
                    return null;
                }
                catch (IOException)
                {
                    return null;
                }

                Images[key] = image;
            }

            return image;
        }

        public static void Icon(Graphics g, string name, Rectangle box, Color color, float scale = 1f)
        {
            Image? image = Img("i_" + name + ".png");

            if (image == null)
            {
                return;
            }

            float ratio = Math.Min(box.Width / (float)image.Width, box.Height / (float)image.Height) * scale;
            int w = Math.Max(1, (int)Math.Round(image.Width * ratio));
            int h = Math.Max(1, (int)Math.Round(image.Height * ratio));
            Bitmap? icon = Resized(image, w, h, color);

            if (icon != null)
            {
                Blit(g, icon, box.X + (box.Width - w) / 2, box.Y + (box.Height - h) / 2);
            }
        }

        public static void Picture(Graphics g, string name, Rectangle box)
        {
            Image? image = Img(name);

            if (image == null)
            {
                return;
            }

            float ratio = Math.Min(box.Width / (float)image.Width, box.Height / (float)image.Height);
            int w = Math.Max(1, (int)Math.Round(image.Width * ratio));
            int h = Math.Max(1, (int)Math.Round(image.Height * ratio));
            Bitmap? picture = Resized(image, w, h);

            if (picture != null)
            {
                Blit(g, picture, box.X + (box.Width - w) / 2, box.Y + (box.Height - h) / 2);
            }
        }

        public static void Cover(Graphics g, Image? image, Rectangle r)
        {
            if (image == null || r.Width <= 0 || r.Height <= 0)
            {
                return;
            }

            float scale = Math.Max(r.Width / (float)image.Width, r.Height / (float)image.Height);
            float w = r.Width / scale;
            float h = r.Height / scale;
            Bitmap? cover = Resized(image, r.Width, r.Height, null, new RectangleF((image.Width - w) / 2f, (image.Height - h) / 2f, w, h));

            if (cover != null)
            {
                Blit(g, cover, r.X, r.Y);
            }
        }

        public static void Photo(Graphics g, Image? image, Rectangle r, float radius)
        {
            if (image == null)
            {
                Fill(g, r, radius, Hex("#E3EEF9"));
                Icon(g, "sec_store", new Rectangle(r.X + r.Width / 4, r.Y + r.Height / 4, r.Width / 2, r.Height / 2), Hex("#7FA8D6"));
                return;
            }

            GraphicsState state = g.Save();
            using GraphicsPath path = Round(new RectangleF(r.X, r.Y, r.Width, r.Height), radius * K);
            g.SetClip(path, CombineMode.Intersect);
            Cover(g, image, r);
            g.Restore(state);
        }

        public static void Chevron(Graphics g, Rectangle box, Color color, float width = 2.2f, bool down = true)
        {
            using Pen pen = new Pen(color, width * K) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
            float cx = box.X + box.Width / 2f;
            float cy = box.Y + box.Height / 2f;
            float s = Math.Min(box.Width, box.Height) / 2.6f;

            if (down)
            {
                g.DrawLines(pen, new[] { new PointF(cx - s, cy - s / 2f), new PointF(cx, cy + s / 2f), new PointF(cx + s, cy - s / 2f) });
            }
            else
            {
                g.DrawLines(pen, new[] { new PointF(cx - s / 2f, cy - s), new PointF(cx + s / 2f, cy), new PointF(cx - s / 2f, cy + s) });
            }
        }

        public static void Check(Graphics g, Rectangle box, Color color, float width = 3f)
        {
            using Pen pen = new Pen(color, width * K) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
            g.DrawLines(pen, new[]
            {
                new PointF(box.X + box.Width * 0.22f, box.Y + box.Height * 0.52f),
                new PointF(box.X + box.Width * 0.42f, box.Y + box.Height * 0.72f),
                new PointF(box.X + box.Width * 0.78f, box.Y + box.Height * 0.32f)
            });
        }

        public static void Cross(Graphics g, Rectangle box, Color color, float width = 2.4f)
        {
            using Pen pen = new Pen(color, width * K) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            g.DrawLine(pen, box.Left, box.Top, box.Right, box.Bottom);
            g.DrawLine(pen, box.Right, box.Top, box.Left, box.Bottom);
        }

        public static void Arrow(Graphics g, Rectangle box, Color color, float width = 2.4f)
        {
            using Pen pen = new Pen(color, width * K) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
            float cy = box.Y + box.Height / 2f;
            g.DrawLine(pen, box.Left, cy, box.Right, cy);
            g.DrawLines(pen, new[] { new PointF(box.Left + box.Height / 2f, box.Top), new PointF(box.Left, cy), new PointF(box.Left + box.Height / 2f, box.Bottom) });
        }

        public static void Dot(Graphics g, Color color, Rectangle r)
        {
            int side = Math.Min(r.Width, r.Height);
            using SolidBrush brush = new SolidBrush(color);
            g.FillEllipse(brush, r.X + (r.Width - side) / 2, r.Y + (r.Height - side) / 2, side, side);
        }

        public static string AvatarPath(string userId)
        {
            return Path.Combine(AvatarDirectory, userId + ".png");
        }

        public static void Avatar(Graphics g, string? userId, Rectangle box)
        {
            int side = Math.Min(box.Width, box.Height);
            Rectangle r = new Rectangle(box.X + (box.Width - side) / 2, box.Y + (box.Height - side) / 2, side, side);
            Image? image = string.IsNullOrEmpty(userId) ? null : FileImage(AvatarPath(userId));
            image ??= Img("c_avatar.png");

            if (image == null)
            {
                return;
            }

            GraphicsState state = g.Save();
            using GraphicsPath path = new GraphicsPath();
            path.AddEllipse(r);
            g.SetClip(path, CombineMode.Intersect);
            Cover(g, image, r);
            g.Restore(state);
        }

        public static int BadgeWidth(string text, float heightPx = 42f, float fontPx = 18f, bool icon = false, bool dot = false)
        {
            int iconSize = icon ? S(heightPx * 0.58f) : 0;
            int dotSize = dot ? S(10) : 0;
            int gap = icon || dot ? S(9) : 0;
            return S(16) * 2 + iconSize + dotSize + gap + Width(text, Semi(fontPx));
        }

        public static int Badge(Graphics g, string text, BadgeColors colors, int x, int centerY, float heightPx = 42f, float fontPx = 18f, string? icon = null, bool dot = false, float? fixedWidth = null)
        {
            Font font = Semi(fontPx);
            int h = S(heightPx);
            int pad = S(16);
            int iconSize = icon != null ? S(heightPx * 0.58f) : 0;
            int dotSize = dot ? S(10) : 0;
            int gap = icon != null || dot ? S(9) : 0;
            int textWidth = Width(text, font);
            int natural = pad * 2 + iconSize + dotSize + gap + textWidth;

            if (fixedWidth.HasValue && natural > S(fixedWidth.Value))
            {
                pad = S(10);
                font = Fit(text, font, S(fixedWidth.Value) - pad * 2 - iconSize - dotSize - gap);
                textWidth = Width(text, font);
                natural = pad * 2 + iconSize + dotSize + gap + textWidth;
            }

            int w = fixedWidth.HasValue ? S(fixedWidth.Value) : natural;
            Rectangle r = new Rectangle(x, centerY - h / 2, w, h);
            Fill(g, r, heightPx / 2f, colors.Back);

            int contentWidth = iconSize + dotSize + gap + textWidth;
            int cx = r.X + (r.Width - contentWidth) / 2;

            if (icon != null)
            {
                Icon(g, icon, new Rectangle(cx, centerY - iconSize / 2, iconSize, iconSize), colors.Fore);
                cx += iconSize + gap;
            }
            else if (dot)
            {
                Dot(g, colors.Dot ?? colors.Fore, new Rectangle(cx, centerY - dotSize / 2, dotSize, dotSize));
                cx += dotSize + gap;
            }

            Text(g, text, font, colors.Fore, new Rectangle(cx, r.Y, textWidth + S(4), r.Height));
            return w;
        }
    }

    public record BadgeColors(Color Back, Color Fore, Color? Dot = null);
}
