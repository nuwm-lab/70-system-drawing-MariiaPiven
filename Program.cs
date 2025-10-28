using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace LabWork
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new GraphForm());
        }
    }

    public class GraphForm : Form
    {
        // Mathematical range from the assignment
        private const double Xmin = -2.0;
        private const double Xmax = 4.5;

        public GraphForm()
        {
            Text = "Графік: y = (x^2 + 2x) / (cos(5x) + 2)";
            BackColor = Color.White;
            DoubleBuffered = true; // reduce flicker
            // repaint on resize
            this.Resize += (s, e) => Invalidate();
            this.ClientSize = new Size(800, 600);
        }

        // The function to draw
        private static double F(double x)
        {
            return (x * x + 2 * x) / (Math.Cos(5.0 * x) + 2.0);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

            var rect = this.ClientRectangle;
            // margins
            int margin = 40;
            var plotRect = new Rectangle(rect.Left + margin, rect.Top + margin,
                Math.Max(50, rect.Width - 2 * margin), Math.Max(50, rect.Height - 2 * margin));

            // sample the function to find y-range
            int samples = Math.Max(200, plotRect.Width);
            var xs = Enumerable.Range(0, samples + 1).Select(i => Xmin + (Xmax - Xmin) * i / (double)samples).ToArray();
            var ys = xs.Select(x => F(x)).ToArray();

            double ymin = ys.Min();
            double ymax = ys.Max();
            int samples = Math.Max(200, plotRect.Width);

            // compute sample points and y-range
            ComputeSamples(samples, out double[] xs, out double[] ys, out double ymin, out double ymax);

            // mapping helper
            var mapper = new AxisMapper(plotRect, Xmin, Xmax, ymin, ymax);

            using (var axisPen = new Pen(Color.Black, 1))
            using (var gridPen = new Pen(Color.LightGray, 1))
            using (var graphPen = new Pen(Color.Blue, 2))
            using (var axisBrush = new SolidBrush(Color.Black))
            using (var font = new Font("Segoe UI", 9))
            {
                DrawBackground(g, plotRect);
                DrawGrid(g, plotRect, gridPen, font, axisBrush, xmin: Xmin, xmax: Xmax, ymin: ymin, ymax: ymax);
                DrawAxes(g, plotRect, axisPen, mapper);
                DrawFunction(g, ptsFrom(xs, ys, mapper), graphPen);

                // label
                g.DrawString("y = (x^2 + 2x) / (cos(5x) + 2)", new Font("Segoe UI", 10, FontStyle.Bold), Brushes.Black, plotRect.Left, rect.Top + 4);
            }
        }

        // helpers
        private static PointF[] ptsFrom(double[] xs, double[] ys, AxisMapper m)
        {
            var pts = new PointF[xs.Length];
            for (int i = 0; i < xs.Length; i++) pts[i] = new PointF(m.WorldToScreenX(xs[i]), m.WorldToScreenY(ys[i]));
            return pts;
        }

        private void DrawBackground(Graphics g, Rectangle plotRect)
        {
            g.FillRectangle(Brushes.WhiteSmoke, plotRect);
            g.DrawRectangle(Pens.Gray, plotRect);
        }

        private void DrawGrid(Graphics g, Rectangle plotRect, Pen gridPen, Font font, Brush axisBrush, double xmin, double xmax, double ymin, double ymax)
        {
            // horizontal grid lines (y ticks)
            int yTicks = 6;
            var mapper = new AxisMapper(plotRect, xmin, xmax, ymin, ymax);
            for (int i = 0; i <= yTicks; i++)
            {
                double yVal = ymin + (ymax - ymin) * i / (double)yTicks;
                float py = mapper.WorldToScreenY(yVal);
                g.DrawLine(gridPen, plotRect.Left, py, plotRect.Right, py);
                g.DrawString(yVal.ToString("0.##"), font, axisBrush, plotRect.Right + 4, py - 8);
            }

            // vertical grid lines (x ticks)
            int xTicks = 8;
            for (int i = 0; i <= xTicks; i++)
            {
                double xVal = xmin + (xmax - xmin) * i / (double)xTicks;
                float px = mapper.WorldToScreenX(xVal);
                g.DrawLine(gridPen, px, plotRect.Top, px, plotRect.Bottom);
                g.DrawString(xVal.ToString("0.##"), font, axisBrush, px - 12, plotRect.Bottom + 4);
            }
        }

        private void DrawAxes(Graphics g, Rectangle plotRect, Pen axisPen, AxisMapper mapper)
        {
            // draw x-axis (y=0) if in range
            if (mapper.YMin <= 0 && mapper.YMax >= 0)
            {
                float y0 = mapper.WorldToScreenY(0);
                using (var p = new Pen(Color.Black, 1.5f)) g.DrawLine(p, plotRect.Left, y0, plotRect.Right, y0);
            }

            // draw y-axis (x=0) if in range
            if (mapper.XMin <= 0 && mapper.XMax >= 0)
            {
                float x0 = mapper.WorldToScreenX(0);
                using (var p = new Pen(Color.Black, 1.5f)) g.DrawLine(p, x0, plotRect.Top, x0, plotRect.Bottom);
            }
        }

        private void DrawFunction(Graphics g, PointF[] points, Pen graphPen)
        {
            if (points.Length > 1) g.DrawLines(graphPen, points);
        }

        private void ComputeSamples(int samples, out double[] xs, out double[] ys, out double ymin, out double ymax)
        {
            xs = Enumerable.Range(0, samples + 1).Select(i => Xmin + (Xmax - Xmin) * i / (double)samples).ToArray();
            ys = xs.Select(x => F(x)).ToArray();

            ymin = ys.Min();
            ymax = ys.Max();
            // if flat, expand range a bit
            if (Math.Abs(ymax - ymin) < 1e-6)
            {
                ymax += 1.0;
                ymin -= 1.0;
            }
            // add small margin
            double ypad = (ymax - ymin) * 0.1;
            ymin -= ypad;
            ymax += ypad;

            // mapping functions
            Func<double, float> mapX = x => (float)(plotRect.Left + (x - Xmin) / (Xmax - Xmin) * plotRect.Width);
            Func<double, float> mapY = y => (float)(plotRect.Bottom - (y - ymin) / (ymax - ymin) * plotRect.Height);

            // draw axes
            using (var axisPen = new Pen(Color.Black, 1))
            using (var gridPen = new Pen(Color.LightGray, 1))
            using (var graphPen = new Pen(Color.Blue, 2))
            using (var axisBrush = new SolidBrush(Color.Black))
            using (var font = new Font("Segoe UI", 9))
            {
                // background for plot area
                g.FillRectangle(Brushes.WhiteSmoke, plotRect);
                g.DrawRectangle(Pens.Gray, plotRect);

                // horizontal grid lines (y ticks)
                int yTicks = 6;
                for (int i = 0; i <= yTicks; i++)
                {
                    double yVal = ymin + (ymax - ymin) * i / (double)yTicks;
                    float py = mapY(yVal);
                    g.DrawLine(gridPen, plotRect.Left, py, plotRect.Right, py);
                    g.DrawString(yVal.ToString("0.##"), font, axisBrush, plotRect.Right + 4, py - 8);
                }

                // vertical grid lines (x ticks)
                int xTicks = 8;
                for (int i = 0; i <= xTicks; i++)
                {
                    double xVal = Xmin + (Xmax - Xmin) * i / (double)xTicks;
                    float px = mapX(xVal);
                    g.DrawLine(gridPen, px, plotRect.Top, px, plotRect.Bottom);
                    g.DrawString(xVal.ToString("0.##"), font, axisBrush, px - 12, plotRect.Bottom + 4);
                }

                // draw x-axis (y=0) if in range
                if (ymin <= 0 && ymax >= 0)
                {
                    float y0 = mapY(0);
                    g.DrawLine(new Pen(Color.Black, 1.5f), plotRect.Left, y0, plotRect.Right, y0);
                }

                // draw y-axis (x=0) if in range
                if (Xmin <= 0 && Xmax >= 0)
                {
                    float x0 = mapX(0);
                    g.DrawLine(new Pen(Color.Black, 1.5f), x0, plotRect.Top, x0, plotRect.Bottom);
                }

                // draw the function as a polyline
                var pts = new PointF[samples + 1];
                for (int i = 0; i <= samples; i++)
                {
                    pts[i] = new PointF(mapX(xs[i]), mapY(ys[i]));
                }

                g.DrawLines(graphPen, pts);
                // label
                g.DrawString("y = (x^2 + 2x) / (cos(5x) + 2)", new Font("Segoe UI", 10, FontStyle.Bold), Brushes.Black, plotRect.Left, rect.Top + 4);
        }

        // Axis mapper encapsulates conversion from world coordinates to screen coordinates
        private class AxisMapper
        {
            private readonly Rectangle plotRect;
            public readonly double XMin;
            public readonly double XMax;
            public readonly double YMin;
            public readonly double YMax;

            public AxisMapper(Rectangle plotRect, double xmin, double xmax, double ymin, double ymax)
            {
                this.plotRect = plotRect;
                XMin = xmin;
                XMax = xmax;
                YMin = ymin;
                YMax = ymax;
            }

            public float WorldToScreenX(double x)
            {
                return (float)(plotRect.Left + (x - XMin) / (XMax - XMin) * plotRect.Width);
            }

            public float WorldToScreenY(double y)
            {
                return (float)(plotRect.Bottom - (y - YMin) / (YMax - YMin) * plotRect.Height);
            }
        }
    }
}
