using Fluent;

namespace slidecraft.Views.Ribbon;

/// <summary>Record tab (all controls are placeholders for unimplemented recording). Layout only; every control binds to <see cref="ViewModels.MainViewModel"/>.</summary>
public partial class RecordTab : RibbonTabItem
{
    /// <summary>Creates the tab.</summary>
    public RecordTab() => InitializeComponent();
}
