using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

// Header bar shown above each group of options.
namespace EasyAutoClicker.Views.Controls;

public sealed partial class SectionLabel : UserControl
{
    public SectionLabel()
    {
        InitializeComponent();
    }

    public string LabelText
    {
        get => (string)GetValue(LabelTextProperty);
        set => SetValue(LabelTextProperty, value);
    }

    public static readonly DependencyProperty LabelTextProperty =
        DependencyProperty.Register(nameof(LabelText), typeof(string), typeof(SectionLabel), new PropertyMetadata(""));
}
