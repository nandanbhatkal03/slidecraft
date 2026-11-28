using System.Windows;

namespace slidecraft.Views;

/// <summary>Help &gt; Keyboard Shortcuts: a read-only list from <see cref="ViewModels.HelpContent.Shortcuts"/>.</summary>
public partial class ShortcutsWindow : Window
{
    /// <summary>Creates the window.</summary>
    public ShortcutsWindow() => InitializeComponent();
}
