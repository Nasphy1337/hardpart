using System;
using System.Drawing;
using System.Windows.Forms;

namespace osu_trainer.Controls
{
    sealed class PpReadout : Control
    {
        bool live;
        string text = "";

        public PpReadout()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
            Height = 22;
            Width = 48;
            TabStop = false;
            BackColor = Colors.FormBg;
        }

        public void SetReading(bool live, int shown)
        {
            string next = live ? "live pp" : shown < 0 ? "" : shown + " pp";
            bool show = live || shown >= 0;
            if (next == text && live == this.live && Visible == show)
                return;
            this.live = live;
            text = next;
            Visible = show;
            Fit();
            Invalidate();
        }

        public void UseFont(Font font)
        {
            Font = font;
            Fit();
        }

        void Fit()
        {
            if (text.Length == 0)
                return;
            Size measured = TextRenderer.MeasureText(text, Font, Size.Empty, TextFormatFlags.NoPadding);
            Width = measured.Width + 8;
            Height = 22;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(BackColor);
            var bounds = new Rectangle(4, 0, Math.Max(0, Width - 4), Height);
            Color color = live ? Colors.Disabled : Colors.AccentPink;
            TextRenderer.DrawText(e.Graphics, text, Font, bounds, color, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPadding);
        }
    }

    sealed class LivePpCounter : Control
    {
        int value = -1;

        public LivePpCounter()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
            BackColor = Colors.FormBg;
            Visible = false;
        }

        public void SetValue(int value)
        {
            if (value == this.value)
                return;
            this.value = value;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(BackColor);
            if (value < 0)
                return;
            var bounds = new Rectangle(0, 18, Width, Math.Max(8, Height - 36));
            TextRenderer.DrawText(g, value.ToString(), Font, bounds, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }

    sealed class MapProgressBar : Control
    {
        double fraction;

        public MapProgressBar()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
            Height = 3;
            Dock = DockStyle.Bottom;
            BackColor = Colors.FormBg;
            Visible = false;
        }

        public void SetFraction(double fraction)
        {
            if (fraction < 0)
                fraction = 0;
            if (fraction > 1)
                fraction = 1;
            if (Math.Abs(fraction - this.fraction) < 0.002)
                return;
            this.fraction = fraction;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(BackColor);
            int width = (int)Math.Round(Width * fraction);
            if (width <= 0)
                return;
            using (var brush = new SolidBrush(Colors.AccentPink))
                e.Graphics.FillRectangle(brush, 0, 0, width, Height);
        }
    }
}
