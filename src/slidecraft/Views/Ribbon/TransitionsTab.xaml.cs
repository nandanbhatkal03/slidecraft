using Fluent;

namespace slidecraft.Views.Ribbon;

/// <summary>Transitions tab: Preview, transition gallery and Apply To All. Layout only; every control binds to <see cref="ViewModels.MainViewModel"/>.</summary>
public partial class TransitionsTab : RibbonTabItem
{
    /// <summary>Creates the tab.</summary>
    public TransitionsTab() => InitializeComponent();
}
