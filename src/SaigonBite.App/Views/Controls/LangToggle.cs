using SaigonBite.Common;

namespace SaigonBite.Views.Controls
{
    public class LangToggle : Control
    {
        private int hoverSide = -1;

        public LangToggle()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int side = e.X >= Width / 2 ? 1 : 0;

            if (side != hoverSide)
            {
                hoverSide = side;
                Invalidate();
            }

            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            hoverSide = -1;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            Lang.English = e.X >= Width / 2;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Ui.Smooth(g);
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            float radius = Height / 2f / Ui.K;
            Ui.Fill(g, r, radius, Ui.Hex("#EEF4FB"), Ui.Hex("#D3E1F0"), 1f);
            int pad = Math.Max(2, Ui.S(4));
            int half = (r.Width - pad * 2) / 2;
            Rectangle left = new Rectangle(pad, pad, half, r.Height - pad * 2);
            Rectangle right = new Rectangle(pad + half, pad, r.Width - pad * 2 - half, r.Height - pad * 2);
            Rectangle active = Lang.English ? right : left;
            Rectangle hover = hoverSide == 1 ? right : left;

            if (hoverSide >= 0 && hover != active)
            {
                Ui.Fill(g, hover, left.Height / 2f / Ui.K, Ui.Hex("#E1ECF8"));
            }

            Ui.Shadow(g, active, left.Height / 2f / Ui.K, 8);
            Ui.Fill(g, active, left.Height / 2f / Ui.K, Color.White, Ui.Hex("#C9DCF1"), 1f);
            Font font = Ui.Semi(16);
            Ui.Center(g, "VI", font, Lang.English ? Ui.Gray : Ui.NavActiveText, left);
            Ui.Center(g, "EN", font, Lang.English ? Ui.NavActiveText : Ui.Gray, right);
        }
    }
}
