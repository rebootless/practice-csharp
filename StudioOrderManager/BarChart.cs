using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace SOM
{
    public class ChartSeries
    {
        public string Name;
        public Brush Color;
        public Brush NegativeColor;   // optional: used for values below zero
        public double[] Values;
    }

    /// <summary>Minimal grouped bar chart (no third-party libraries).</summary>
    public class BarChart : FrameworkElement
    {
        string[] labels = new string[0];
        List<ChartSeries> series = new List<ChartSeries>();

        public void SetData(string[] labels, List<ChartSeries> series)
        {
            this.labels = labels;
            this.series = series;
            InvalidateVisual();
        }

        FormattedText Text(string s, double size, Brush brush)
        {
            return new FormattedText(s, Loc.Culture, FlowDirection.LeftToRight,
                new Typeface(SystemFonts.MessageFontFamily, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal),
                size, brush, VisualTreeHelper.GetDpi(this).PixelsPerDip);
        }

        static double NiceStep(double raw)
        {
            if (raw <= 0) return 1;
            double p = Math.Pow(10, Math.Floor(Math.Log10(raw)));
            double f = raw / p;
            double n = f <= 1 ? 1 : f <= 2 ? 2 : f <= 5 ? 5 : 10;
            return n * p;
        }

        protected override void OnRender(DrawingContext dc)
        {
            double w = ActualWidth, h = ActualHeight;
            dc.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, Math.Max(w, 0), Math.Max(h, 0)));
            if (w < 80 || h < 80 || labels.Length == 0 || series.Count == 0) return;

            double min = 0, max = 0;
            foreach (var s in series)
                foreach (var v in s.Values) { if (v < min) min = v; if (v > max) max = v; }
            if (max == 0 && min == 0) max = 1;
            double step = NiceStep((max - min) / 4);
            double yMax = Math.Ceiling(max / step) * step;
            double yMin = Math.Floor(min / step) * step;
            if (yMax == yMin) yMax = yMin + step;

            double left = 70, right = 10, top = 24, bottom = 22;
            double plotW = w - left - right, plotH = h - top - bottom;
            Func<double, double> yOf = v => top + (yMax - v) / (yMax - yMin) * plotH;

            var gridPen = new Pen(Brushes.LightGray, 1);
            var axisPen = new Pen(Brushes.Gray, 1);
            for (double v = yMin; v <= yMax + step / 2; v += step)
            {
                double y = Math.Round(yOf(v)) + 0.5;
                dc.DrawLine(Math.Abs(v) < step / 1000 ? axisPen : gridPen, new Point(left, y), new Point(left + plotW, y));
                var t = Text(Money.Num((decimal)v), 11, SystemColors.GrayTextBrush);
                dc.DrawText(t, new Point(left - 6 - t.Width, y - t.Height / 2));
            }

            int n = labels.Length;
            double groupW = plotW / n;
            double barW = groupW * 0.76 / series.Count;
            double zeroY = yOf(0);
            for (int g = 0; g < n; g++)
            {
                for (int i = 0; i < series.Count; i++)
                {
                    double v = g < series[i].Values.Length ? series[i].Values[g] : 0;
                    double x = left + g * groupW + groupW * 0.12 + i * barW;
                    double y1 = yOf(v);
                    double top1 = Math.Min(zeroY, y1);
                    double hh = Math.Max(Math.Abs(y1 - zeroY), v == 0 ? 0 : 1);
                    Brush b = (v < 0 && series[i].NegativeColor != null) ? series[i].NegativeColor : series[i].Color;
                    if (hh > 0) dc.DrawRectangle(b, null, new Rect(x, top1, Math.Max(barW - 1, 1), hh));
                }
                var lt = Text(labels[g], 11, SystemColors.ControlTextBrush);
                dc.DrawText(lt, new Point(left + g * groupW + (groupW - lt.Width) / 2, h - bottom + 4));
            }

            double lx = left;
            foreach (var s in series)
            {
                dc.DrawRectangle(s.Color, null, new Rect(lx, 6, 10, 10));
                var t = Text(s.Name, 11, SystemColors.ControlTextBrush);
                dc.DrawText(t, new Point(lx + 14, 3));
                lx += 14 + t.Width + 16;
            }
        }
    }
}
