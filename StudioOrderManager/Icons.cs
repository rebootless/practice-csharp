using System.Windows;
using System.Windows.Media;

namespace SOM
{
    /// <summary>Attached property: som:Icons.Data="{StaticResource IconPlus}" puts an icon in front of a Button's text.</summary>
    public static class Icons
    {
        public static readonly DependencyProperty DataProperty =
            DependencyProperty.RegisterAttached("Data", typeof(Geometry), typeof(Icons), new PropertyMetadata(null));

        public static Geometry GetData(DependencyObject d) { return (Geometry)d.GetValue(DataProperty); }
        public static void SetData(DependencyObject d, Geometry value) { d.SetValue(DataProperty, value); }
    }
}
