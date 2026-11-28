using Fluent;

namespace slidecraft.Views.Ribbon;

/// <summary>View tab: Normal / Slide Sorter, gridlines, notes and zoom. Layout only; every control binds to <see cref="ViewModels.MainViewModel"/>.</summary>
public partial class ViewTab : RibbonTabItem
{
    /// <summary>Creates the tab.</summary>
    public ViewTab() => InitializeComponent();
}
