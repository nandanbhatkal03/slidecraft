using Fluent;

namespace slidecraft.Views.Ribbon;

/// <summary>Insert tab: new slides, pictures and text boxes (other insert types are placeholders). Layout only; every control binds to <see cref="ViewModels.MainViewModel"/>.</summary>
public partial class InsertTab : RibbonTabItem
{
    /// <summary>Creates the tab.</summary>
    public InsertTab() => InitializeComponent();
}
