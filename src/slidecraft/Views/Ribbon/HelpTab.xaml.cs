using Fluent;

namespace slidecraft.Views.Ribbon;

/// <summary>Help tab: Keyboard Shortcuts and About. Layout only; every control binds to <see cref="ViewModels.MainViewModel"/>.</summary>
public partial class HelpTab : RibbonTabItem
{
    /// <summary>Creates the tab.</summary>
    public HelpTab() => InitializeComponent();
}
