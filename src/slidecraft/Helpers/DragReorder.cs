using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace slidecraft.Helpers;

/// <summary>A request to move a list item from one index to another.</summary>
/// <param name="From">Current index.</param>
/// <param name="To">New index.</param>
public readonly record struct ItemMove(int From, int To);

/// <summary>
/// Attached behaviour that lets the user drag items of a <see cref="ListBox"/>
/// to reorder them (slide thumbnails, slide sorter). On drop it executes
/// <c>Command</c> with an <see cref="ItemMove"/>; the view model does the move.
/// Usage: <c>h:DragReorder.Command="{Binding MoveSlideToCommand}"</c>.
/// </summary>
public static class DragReorder
{
    private const string DataFormat = "slidecraft.ItemIndex";

    /// <summary>Identifies the <c>Command</c> attached property.</summary>
    public static readonly DependencyProperty CommandProperty = DependencyProperty.RegisterAttached(
        "Command", typeof(ICommand), typeof(DragReorder), new PropertyMetadata(null, OnCommandChanged));

    private static readonly DependencyProperty DragStartProperty = DependencyProperty.RegisterAttached(
        "DragStart", typeof(Point?), typeof(DragReorder));

    /// <summary>Gets the command executed on drop.</summary>
    public static ICommand? GetCommand(DependencyObject element) => (ICommand?)element.GetValue(CommandProperty);

    /// <summary>Sets the command executed on drop (parameter: <see cref="ItemMove"/>).</summary>
    public static void SetCommand(DependencyObject element, ICommand? value) => element.SetValue(CommandProperty, value);

    private static void OnCommandChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not ListBox list || e.OldValue is not null) return;
        list.AllowDrop = true;
        list.PreviewMouseLeftButtonDown += (_, args) => list.SetValue(DragStartProperty, args.GetPosition(list));
        list.PreviewMouseMove += OnPreviewMouseMove;
        list.DragOver += (_, args) =>
        {
            args.Effects = args.Data.GetDataPresent(DataFormat) ? DragDropEffects.Move : DragDropEffects.None;
            args.Handled = true;
        };
        list.Drop += OnDrop;
    }

    private static void OnPreviewMouseMove(object sender, MouseEventArgs e)
    {
        var list = (ListBox)sender;
        if (e.LeftButton != MouseButtonState.Pressed || list.GetValue(DragStartProperty) is not Point start) return;
        var delta = e.GetPosition(list) - start;
        if (Math.Abs(delta.X) < SystemParameters.MinimumHorizontalDragDistance &&
            Math.Abs(delta.Y) < SystemParameters.MinimumVerticalDragDistance) return;

        var index = IndexAt(list, start);
        list.ClearValue(DragStartProperty);
        if (index < 0) return;
        DragDrop.DoDragDrop(list, new DataObject(DataFormat, index), DragDropEffects.Move);
    }

    private static void OnDrop(object sender, DragEventArgs e)
    {
        var list = (ListBox)sender;
        if (e.Data.GetData(DataFormat) is not int from) return;
        var to = IndexAt(list, e.GetPosition(list));
        if (to < 0) to = list.Items.Count - 1; // dropped below the last item
        var move = new ItemMove(from, to);
        var command = GetCommand(list);
        if (from != to && command?.CanExecute(move) == true) command.Execute(move);
        e.Handled = true;
    }

    /// <summary>Index of the list item under <paramref name="point"/>, or -1.</summary>
    private static int IndexAt(ListBox list, Point point)
    {
        var hit = list.InputHitTest(point) as DependencyObject;
        while (hit is not null && hit is not ListBoxItem)
            hit = VisualTreeHelper.GetParent(hit);
        return hit is ListBoxItem item ? list.ItemContainerGenerator.IndexFromContainer(item) : -1;
    }
}
