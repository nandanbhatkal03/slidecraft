using Fluent;

namespace slidecraft.Views.Ribbon;

/// <summary>Home tab: Clipboard, Slides, Font, Paragraph, Drawing and Editing groups. Layout only; every control binds to <see cref="ViewModels.MainViewModel"/>.</summary>
public partial class HomeTab : RibbonTabItem
{
    /// <summary>Creates the tab.</summary>
    public HomeTab() => InitializeComponent();
}
