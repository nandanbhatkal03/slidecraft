using Fluent;

namespace slidecraft.Views.Ribbon;

/// <summary>Draw tab (all controls are placeholders for unimplemented inking). Layout only; every control binds to <see cref="ViewModels.MainViewModel"/>.</summary>
public partial class DrawTab : RibbonTabItem
{
    /// <summary>Creates the tab.</summary>
    public DrawTab() => InitializeComponent();
}
