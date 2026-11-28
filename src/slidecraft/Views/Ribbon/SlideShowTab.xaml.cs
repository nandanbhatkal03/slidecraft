using Fluent;

namespace slidecraft.Views.Ribbon;

/// <summary>Slide Show tab: start from the beginning or the current slide. Layout only; every control binds to <see cref="ViewModels.MainViewModel"/>.</summary>
public partial class SlideShowTab : RibbonTabItem
{
    /// <summary>Creates the tab.</summary>
    public SlideShowTab() => InitializeComponent();
}
