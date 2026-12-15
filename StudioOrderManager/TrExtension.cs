using System;
using System.Windows.Markup;

namespace SOM
{
    /// <summary>XAML: Text="{som:Tr Key}" - returns the string for the current language.</summary>
    public class TrExtension : MarkupExtension
    {
        public string Key { get; set; }
        public TrExtension() { }
        public TrExtension(string key) { Key = key; }
        public override object ProvideValue(IServiceProvider serviceProvider)
        {
            return Loc.T(Key);
        }
    }
}
