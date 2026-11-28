using Fluent;

namespace slidecraft.Views.Ribbon;

/// <summary>Review tab (all controls are placeholders). Layout only; every control binds to <see cref="ViewModels.MainViewModel"/>.</summary>
public partial class ReviewTab : RibbonTabItem
{
    /// <summary>Creates the tab.</summary>
    public ReviewTab() => InitializeComponent();
}
