namespace SaigonBite.Views.Controls
{
    public class Canvas : Panel
    {
        private readonly List<Action<Graphics>> operations = new List<Action<Graphics>>();

        public Canvas()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
        }

        public PointF Origin { get; set; }

        public bool Uniform { get; set; }

        public Action<Graphics, Rectangle>? Background { get; set; }

        public Rectangle R(float x, float y, float w, float h)
        {
            return Uniform ? Ui.RU(x - Origin.X, y - Origin.Y, w, h) : Ui.R(x - Origin.X, y - Origin.Y, w, h);
        }

        public int X(float x)
        {
            return Uniform ? Ui.S(x - Origin.X) : Ui.SX(x - Origin.X);
        }

        public int Y(float y)
        {
            return Uniform ? Ui.S(y - Origin.Y) : Ui.SY(y - Origin.Y);
        }

        public void HLine(Graphics g, Color color, float x1, float x2, float y, float width = 1f)
        {
            Ui.Line(g, color, X(x1), Y(y), X(x2), Y(y), width);
        }

        public void VLine(Graphics g, Color color, float x, float y1, float y2, float width = 1f)
        {
            Ui.Line(g, color, X(x), Y(y1), X(x), Y(y2), width);
        }

        public void Draw(Action<Graphics> operation)
        {
            operations.Add(operation);
            Repaint();
        }

        public T Add<T>(T control, float x, float y, float w, float h) where T : Control
        {
            control.Bounds = R(x, y, w, h);
            Controls.Add(control);
            return control;
        }

        public void Reset()
        {
            operations.Clear();
            List<Control> children = Controls.Cast<Control>().ToList();
            Controls.Clear();

            foreach (Control child in children)
            {
                child.Dispose();
            }

            Repaint();
        }

        private Dictionary<string, float>? scales;

        public void Repaint()
        {
            scales = null;
            Invalidate();
        }

        protected override void OnResize(EventArgs eventargs)
        {
            scales = null;
            base.OnResize(eventargs);
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            base.OnPaintBackground(e);

            if (Background != null)
            {
                Ui.Smooth(e.Graphics);
                Background(e.Graphics, ClientRectangle);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Ui.Smooth(e.Graphics);
            List<Action<Graphics>> list = operations.ToList();
            scales ??= Ui.Measure(g =>
            {
                foreach (Action<Graphics> operation in list)
                {
                    operation(g);
                }
            });
            Ui.Even(scales, () =>
            {
                foreach (Action<Graphics> operation in list)
                {
                    operation(e.Graphics);
                }
            });
        }
    }
}
