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
            Text = "Графік: y = (x + cos(2x)) / (x + 2)";
            BackColor = Color.White;
            DoubleBuffered = true; // reduce flicker
            // repaint on resize
            this.Resize += (s, e) => Invalidate();
            this.ClientSize = new Size(800, 600);
        }

        // The function to draw
        private static double F(double x)
        {
            // y = (x + cos(2x)) / (x + 2)
            double denom = x + 2.0;
            // avoid division by zero — return NaN so caller can skip this sample
            if (Math.Abs(denom) < 1e-12) return double.NaN;
            return (x + Math.Cos(2.0 * x)) / denom;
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

            // sample the function to find y-range (skip NaN/infinite samples)
            int samples = Math.Max(200, plotRect.Width);
            var xs = Enumerable.Range(0, samples + 1).Select(i => Xmin + (Xmax - Xmin) * i / (double)samples).ToArray();
            var ys = xs.Select(x => F(x)).ToArray();

            var validYs = ys.Where(v => !double.IsNaN(v) && !double.IsInfinity(v)).ToArray();
            double ymin, ymax;
            if (validYs.Length == 0)
            {
                ymin = -1.0;
                ymax = 1.0;
            }
            else
            {
                ymin = validYs.Min();
                ymax = validYs.Max();
            }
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

                    // draw the function handling possible discontinuities (e.g., x = -2)
                    var segment = new System.Collections.Generic.List<PointF>();
                    for (int i = 0; i <= samples; i++)
                    {
                        var y = ys[i];
                        if (double.IsNaN(y) || double.IsInfinity(y))
                        {
                            // draw existing segment then clear
                            if (segment.Count > 1)
                            {
                                g.DrawLines(graphPen, segment.ToArray());
                            }
                            segment.Clear();
                            continue;
                        }

                        var px = mapX(xs[i]);
                        var py = mapY(y);
                        // skip points that map to NaN (shouldn't happen for finite ymin/ymax)
                        if (float.IsNaN(px) || float.IsNaN(py) || float.IsInfinity(px) || float.IsInfinity(py))
                        {
                            if (segment.Count > 1) g.DrawLines(graphPen, segment.ToArray());
                            segment.Clear();
                            continue;
                        }

                        segment.Add(new PointF(px, py));
                    }
                    if (segment.Count > 1) g.DrawLines(graphPen, segment.ToArray());

                    // label
                    g.DrawString("y = (x + cos(2x)) / (x + 2)", new Font("Segoe UI", 10, FontStyle.Bold), Brushes.Black, plotRect.Left, rect.Top + 4);
            }
        }
    }
}

