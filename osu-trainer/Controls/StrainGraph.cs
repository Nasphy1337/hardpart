using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace osu_trainer.Controls
{
    public class StrainGraph : Control
    {
        public event EventHandler<int> HumpClicked;
        public event EventHandler<HardSection> RangeDragged;

        public int HeaderInset { get; set; } = 8;

        MapPerformance performance;
        IList<HardSection> sections = new HardSection[0];
        int selected = -1;
        int rangeStart;
        int rangeEnd;
        int highlightStart;
        int highlightEnd;
        bool manual;
        string caption = "";
        Drag drag = Drag.None;
        int pressX;

        enum Drag { None, Start, End }

        public StrainGraph()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            BackColor = Colors.FormBg;
        }

        public void Show(MapPerformance performance, IList<HardSection> sections, int selected, int arrowStart, int arrowEnd, int highlightStart, int highlightEnd, bool manual)
        {
            this.performance = performance;
            this.sections = sections ?? new HardSection[0];
            this.selected = selected;
            rangeStart = arrowStart;
            rangeEnd = arrowEnd;
            this.highlightStart = highlightStart;
            this.highlightEnd = highlightEnd;
            this.manual = manual;
            caption = manual
                ? "cut " + Format(highlightStart) + "–" + Format(highlightEnd)
                : Format(highlightStart) + "–" + Format(highlightEnd);
            Invalidate();
        }

        public void Clear()
        {
            performance = null;
            sections = new HardSection[0];
            selected = -1;
            caption = "";
            drag = Drag.None;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.None;
            g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.None;
            g.Clear(BackColor);

            var strains = performance == null ? null : performance.Strains;
            if (strains == null || strains.Count == 0)
            {
                TextRenderer.DrawText(g, "PP graph appears when a map is loaded", Font, new Point(8, 8), Colors.Disabled, TextFormatFlags.NoPadding);
                return;
            }

            int left, top, right, bottom;
            Plot(out left, out top, out right, out bottom);
            var header = new Rectangle(HeaderInset, 0, Math.Max(0, Width - HeaderInset), top);
            TextRenderer.DrawText(g, caption, Font, header, Colors.AccentPink, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);

            int plotWidth = right - left;
            int plotHeight = bottom - top;
            int columns = Math.Min(120, plotWidth);
            if (columns < 1)
                return;
            double first = strains[0].TimeMs;
            double span = Math.Max(1, strains[strains.Count - 1].TimeMs - first);
            float peak = 0;
            var buckets = new float[columns];
            for (int i = 0; i < strains.Count; i++)
            {
                int column = (int)((strains[i].TimeMs - first) / span * columns);
                if (column < 0)
                    column = 0;
                if (column >= columns)
                    column = columns - 1;
                float total = (float)strains[i].Total;
                if (total > buckets[column])
                    buckets[column] = total;
                if (total > peak)
                    peak = total;
            }
            if (peak <= 0)
                peak = 1;

            using (var normal = new SolidBrush(Color.FromArgb(150, 167, 154, 233)))
            using (var hot = new SolidBrush(Colors.AccentPink))
            using (var other = new SolidBrush(Color.FromArgb(170, 255, 170, 210)))
            {
                for (int i = 0; i < columns; i++)
                {
                    int x = left + i * plotWidth / columns;
                    int next = left + (i + 1) * plotWidth / columns;
                    int bar = Math.Max(1, next - x);
                    int height = (int)Math.Round(plotHeight * (buckets[i] / peak));
                    if (height > plotHeight)
                        height = plotHeight;
                    double time = first + span * (i + 0.5) / columns;
                    bool inside = time >= highlightStart && time <= highlightEnd;
                    Brush fill = inside ? hot : normal;
                    if (!inside && InOtherHump(time))
                        fill = other;
                    g.FillRectangle(fill, x, bottom - height, bar, height);
                }

                for (int i = 0; i < sections.Count; i++)
                {
                    if (i == selected && !manual)
                        continue;
                    int x = XOf(sections[i].PeakMs, first, span, left, right);
                    g.FillRectangle(other, x - 2, top + 3, 4, 4);
                }

                DrawHandle(g, XOf(rangeStart, first, span, left, right), top, bottom, left, right);
                DrawHandle(g, XOf(rangeEnd, first, span, left, right), top, bottom, left, right);
            }
        }

        static void DrawHandle(Graphics g, int x, int top, int bottom, int left, int right)
        {
            int stem = x - 1;
            if (stem < left)
                stem = left;
            if (stem > right - 2)
                stem = right - 2;
            using (var brush = new SolidBrush(Color.White))
                g.FillRectangle(brush, stem, top, 2, bottom - top);
            int mid = stem + 1;
            using (var brush = new SolidBrush(Colors.AccentPink))
            {
                g.FillPolygon(brush, new[]
                {
                    new Point(mid - 6, bottom),
                    new Point(mid + 6, bottom),
                    new Point(mid, bottom - 8),
                });
            }
        }

        bool InOtherHump(double time)
        {
            for (int i = 0; i < sections.Count; i++)
            {
                if (i == selected)
                    continue;
                if (time >= sections[i].StartMs && time <= sections[i].EndMs)
                    return true;
            }
            return false;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            pressX = e.X;
            if (!Ready)
                return;
            int startDist = HandleDistance(e.X, rangeStart);
            int endDist = HandleDistance(e.X, rangeEnd);
            if (startDist <= 8 && startDist <= endDist)
                drag = Drag.Start;
            else if (endDist <= 8)
                drag = Drag.End;
            else
                drag = Drag.None;
            if (drag != Drag.None)
                Capture = true;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (!Ready)
                return;
            Cursor = HandleDistance(e.X, rangeStart) <= 8 || HandleDistance(e.X, rangeEnd) <= 8 || drag != Drag.None
                ? Cursors.SizeWE
                : Cursors.Default;
            if (drag == Drag.None)
                return;
            var strains = performance.Strains;
            int mapStart = (int)Math.Round(strains[0].TimeMs);
            int mapEnd = (int)Math.Round(strains[strains.Count - 1].TimeMs);
            int time = TimeAt(e.X);
            if (time < mapStart)
                time = mapStart;
            if (time > mapEnd)
                time = mapEnd;
            if (drag == Drag.Start)
            {
                if (time > rangeEnd - 1000)
                    time = rangeEnd - 1000;
                if (time < mapStart)
                    time = mapStart;
                rangeStart = time;
            }
            else
            {
                if (time < rangeStart + 1000)
                    time = rangeStart + 1000;
                if (time > mapEnd)
                    time = mapEnd;
                rangeEnd = time;
            }
            manual = true;
            highlightStart = rangeStart;
            highlightEnd = rangeEnd;
            caption = "cut " + Format(rangeStart) + "–" + Format(rangeEnd);
            Invalidate();
            RangeDragged?.Invoke(this, new HardSection(rangeStart, rangeEnd, (rangeStart + rangeEnd) / 2, 0));
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            bool wasDrag = drag != Drag.None;
            drag = Drag.None;
            Capture = false;
            if (wasDrag || !Ready || Math.Abs(e.X - pressX) > 4)
                return;
            int index = HumpAt(e.X);
            if (index >= 0)
                HumpClicked?.Invoke(this, index);
        }

        bool Ready => performance != null && performance.Strains != null && performance.Strains.Count > 1;

        void Plot(out int left, out int top, out int right, out int bottom)
        {
            left = 8;
            top = 22;
            right = Math.Max(left + 2, Width - 8);
            bottom = Math.Max(top + 2, Height - 4);
        }

        int HandleDistance(int x, int timeMs)
        {
            var strains = performance.Strains;
            double first = strains[0].TimeMs;
            double span = Math.Max(1, strains[strains.Count - 1].TimeMs - first);
            int left, top, right, bottom;
            Plot(out left, out top, out right, out bottom);
            return Math.Abs(x - XOf(timeMs, first, span, left, right));
        }

        int HumpAt(int x)
        {
            if (sections.Count == 0)
                return -1;
            int time = TimeAt(x);
            int best = -1;
            int bestDist = int.MaxValue;
            for (int i = 0; i < sections.Count; i++)
            {
                if (time < sections[i].StartMs || time > sections[i].EndMs)
                    continue;
                int dist = Math.Abs(time - sections[i].PeakMs);
                if (dist < bestDist)
                {
                    best = i;
                    bestDist = dist;
                }
            }
            if (best >= 0)
                return best;
            var strains = performance.Strains;
            int span = Math.Max(1, (int)(strains[strains.Count - 1].TimeMs - strains[0].TimeMs));
            for (int i = 0; i < sections.Count; i++)
            {
                int dist = Math.Abs(time - sections[i].PeakMs);
                if (dist < span / 12 && dist < bestDist)
                {
                    best = i;
                    bestDist = dist;
                }
            }
            return best;
        }

        int TimeAt(int x)
        {
            var strains = performance.Strains;
            double first = strains[0].TimeMs;
            double span = strains[strains.Count - 1].TimeMs - first;
            int left, top, right, bottom;
            Plot(out left, out top, out right, out bottom);
            double t = (x - left) / (double)Math.Max(1, right - left);
            if (t < 0)
                t = 0;
            if (t > 1)
                t = 1;
            return (int)Math.Round(first + t * span);
        }

        static int XOf(double time, double first, double span, int left, int right)
        {
            double t = (time - first) / span;
            if (t < 0)
                t = 0;
            if (t > 1)
                t = 1;
            return left + (int)Math.Round(t * (right - left));
        }

        static string Format(int ms)
        {
            if (ms < 0)
                ms = 0;
            int total = ms / 1000;
            return (total / 60) + ":" + (total % 60).ToString("00");
        }
    }
}
