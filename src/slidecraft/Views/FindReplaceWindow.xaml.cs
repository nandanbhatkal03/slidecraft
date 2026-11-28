using System.Windows;
using slidecraft.ViewModels;

namespace slidecraft.Views;

/// <summary>
/// Modeless Find / Replace dialog bound to <see cref="FindReplaceViewModel"/>.
/// In Find mode the Replace row and buttons are hidden.
/// </summary>
public partial class FindReplaceWindow : Window
{
    /// <summary>Creates the dialog for <paramref name="findReplace"/>.</summary>
    public FindReplaceWindow(FindReplaceViewModel findReplace, bool replaceMode)
    {
        InitializeComponent();
        DataContext = findReplace;
        SetReplaceMode(replaceMode);
        Loaded += (_, _) =>
        {
            FindBox.Focus();
            FindBox.SelectAll();
        };
    }

    /// <summary>Show or hide the Replace fields (Find vs Replace).</summary>
    public void SetReplaceMode(bool replaceMode)
    {
        var visibility = replaceMode ? Visibility.Visible : Visibility.Collapsed;
        ReplaceLabel.Visibility = ReplaceBox.Visibility = ReplaceButton.Visibility = ReplaceAllButton.Visibility = visibility;
        SetResourceReference(TitleProperty, replaceMode ? "Cmd_Replace" : "Cmd_Find");
    }

    private void OnCloseClick(object sender, RoutedEventArgs e) => Close();
}
