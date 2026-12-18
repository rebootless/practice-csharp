using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace SOM
{
    /// <summary>Small helpers for smooth transitions (opacity + a short slide only: cheap on any GPU, no blur).</summary>
    public static class Anim
    {
        /// <summary>False when the user turned off Windows animations: everything then appears instantly.</summary>
        public static bool Enabled { get { return SystemParameters.ClientAreaAnimation; } }

        static readonly IEasingFunction EaseOut = new CubicEase { EasingMode = EasingMode.EaseOut };

        /// <summary>Fade in while sliding up a few pixels.</summary>
        public static void In(UIElement el, int delayMs = 0, double offset = 10, int ms = 220)
        {
            if (el == null || !Enabled) return;
            var tt = new TranslateTransform(0, offset);
            el.RenderTransform = tt;
            el.Opacity = 0;
            var delay = TimeSpan.FromMilliseconds(delayMs);

            var fade = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(ms)) { BeginTime = delay, EasingFunction = EaseOut };
            fade.Completed += (s, e) =>
            {
                el.Opacity = 1;
                el.BeginAnimation(UIElement.OpacityProperty, null);
            };
            el.BeginAnimation(UIElement.OpacityProperty, fade);

            var slide = new DoubleAnimation(offset, 0, TimeSpan.FromMilliseconds(ms + 60)) { BeginTime = delay, EasingFunction = EaseOut };
            slide.Completed += (s, e) =>
            {
                tt.BeginAnimation(TranslateTransform.YProperty, null);
                el.RenderTransform = null;
            };
            tt.BeginAnimation(TranslateTransform.YProperty, slide);
        }

        /// <summary>Children of a panel appear one after another.</summary>
        public static void Stagger(Panel panel, int stepMs = 45, int maxSteps = 8)
        {
            if (panel == null || !Enabled) return;
            int i = 0;
            foreach (UIElement c in panel.Children)
            {
                In(c, Math.Min(i, maxSteps) * stepMs, 8, 220);
                i++;
            }
        }

        /// <summary>Smoothly changes the opacity of an element (hover overlays).</summary>
        public static void Fade(UIElement el, double to, int ms = 140)
        {
            if (!Enabled) { el.BeginAnimation(UIElement.OpacityProperty, null); el.Opacity = to; return; }
            el.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(to, TimeSpan.FromMilliseconds(ms)));
        }

        /// <summary>Animates a double dependency property of any animatable element.</summary>
        public static void To(Animatable target, DependencyProperty dp, double from, double to, int ms)
        {
            var a = new DoubleAnimation(from, to, TimeSpan.FromMilliseconds(ms)) { EasingFunction = EaseOut };
            target.BeginAnimation(dp, a);
        }

        // ---------- attached: window content fades in when the window opens ----------

        public static readonly DependencyProperty IntroProperty =
            DependencyProperty.RegisterAttached("Intro", typeof(bool), typeof(Anim), new PropertyMetadata(false, OnIntroChanged));

        public static bool GetIntro(DependencyObject d) { return (bool)d.GetValue(IntroProperty); }
        public static void SetIntro(DependencyObject d, bool value) { d.SetValue(IntroProperty, value); }

        static void OnIntroChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var w = d as Window;
            if (w == null || !(bool)e.NewValue || w is MainWindow) return;
            w.Loaded += (s, ev) => In(w.Content as UIElement, 0, 12, 200);
        }
    }
}
