using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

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
        /// <summary>0..1: bars grow from the zero line when new data arrives.</summary>
        public static readonly DependencyProperty RevealProperty =
            DependencyProperty.Register("Reveal", typeof(double), typeof(BarChart),
                new FrameworkPropertyMetadata(1.0, FrameworkPropertyMetadataOptions.AffectsRender));

        public double Reveal
        {
            get { return (double)GetValue(RevealProperty); }
            set { SetValue(RevealProperty, value); }
        }

        static Typeface text, mono;

        static Typeface Face(bool monospace)
        {
            try
            {
                if (monospace) { if (mono == null) mono = new Typeface(new FontFamily(new Uri("pack://application:,,,/Fonts/"), "./#Roboto Mono"), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal); return mono; }
                if (text == null) text = new Typeface(new FontFamily(new Uri("pack://application:,,,/Fonts/"), "./#Roboto"), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
                return text;
            }
            catch
            {
                return new Typeface(SystemFonts.MessageFontFamily, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
            }
        }

        string[] labels = new string[0];
        List<ChartSeries> series = new List<ChartSeries>();

        public void SetData(string[] labels, List<ChartSeries> series)
        {
            this.labels = labels;
            this.series = series;
            if (Anim.Enabled && series.Count > 0)
                BeginAnimation(RevealProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(520)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } });
            else
                InvalidateVisual();
        }

        FormattedText Text(string s, double size, Brush brush, bool monospace = false)
        {
            return new FormattedText(s, Loc.Culture, FlowDirection.LeftToRight, Face(monospace),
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

            var gridPen = new Pen(Theme.B("LineBrush"), 1);
            var axisPen = new Pen(Theme.B("MutedBrush"), 1);
            for (double v = yMin; v <= yMax + step / 2; v += step)
            {
                double y = Math.Round(yOf(v)) + 0.5;
                dc.DrawLine(Math.Abs(v) < step / 1000 ? axisPen : gridPen, new Point(left, y), new Point(left + plotW, y));
                var t = Text(Money.Num((decimal)v), 10, Theme.B("MutedBrush"), true);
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
                    double y1 = zeroY + (yOf(v) - zeroY) * Math.Max(0, Math.Min(1, Reveal));
                    double top1 = Math.Min(zeroY, y1);
                    double hh = Math.Max(Math.Abs(y1 - zeroY), v == 0 ? 0 : 1);
                    Brush b = (v < 0 && series[i].NegativeColor != null) ? series[i].NegativeColor : series[i].Color;
                    if (hh > 0) dc.DrawRoundedRectangle(b, null, new Rect(x, top1, Math.Max(barW - 2, 1), hh), Math.Min(4, hh / 2), Math.Min(4, hh / 2));
                }
                var lt = Text(labels[g], 11, Theme.B("MutedBrush"));
                dc.DrawText(lt, new Point(left + g * groupW + (groupW - lt.Width) / 2, h - bottom + 4));
            }

            double lx = left;
            foreach (var s in series)
            {
                dc.DrawRectangle(s.Color, null, new Rect(lx, 6, 10, 10));
                var t = Text(s.Name, 11, Theme.B("TextBrush"));
                dc.DrawText(t, new Point(lx + 14, 3));
                lx += 14 + t.Width + 16;
            }
        }
    }
}
