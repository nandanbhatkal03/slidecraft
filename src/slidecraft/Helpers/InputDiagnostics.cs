// TEMPORARY (Stage 1 diagnosis) — removed once the text-editing bug is fixed.
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Input;

namespace slidecraft.Helpers;

internal static class InputDiagnostics
{
    public static string LogPath { get; } = Path.Combine(Path.GetTempPath(), "slidecraft-input.log");

    public static void Install()
    {
        File.Delete(LogPath);
        Trace.Listeners.Add(new TextWriterTraceListener(LogPath));
        Trace.AutoFlush = true;

        EventManager.RegisterClassHandler(typeof(UIElement), Keyboard.GotKeyboardFocusEvent,
            new KeyboardFocusChangedEventHandler((s, e) =>
            {
                if (s == e.OriginalSource)
                    Debug.WriteLine($"[focus] {Describe(e.OldFocus)} -> {Describe(e.NewFocus)}");
            }), true);
        EventManager.RegisterClassHandler(typeof(Window), Keyboard.PreviewKeyDownEvent,
            new KeyEventHandler((_, e) => Debug.WriteLine($"[previewkey] {e.Key} sys={e.SystemKey} src={Describe(e.OriginalSource)} focus={Describe(Keyboard.FocusedElement)}")), true);
        EventManager.RegisterClassHandler(typeof(Window), Keyboard.KeyDownEvent,
            new KeyEventHandler((_, e) => Debug.WriteLine($"[keydown@window] {e.Key} handled={e.Handled}")), true);
        EventManager.RegisterClassHandler(typeof(Window), TextCompositionManager.PreviewTextInputEvent,
            new TextCompositionEventHandler((_, e) => Debug.WriteLine($"[previewtext] '{e.Text}' src={Describe(e.OriginalSource)}")), true);
        EventManager.RegisterClassHandler(typeof(Window), TextCompositionManager.TextInputEvent,
            new TextCompositionEventHandler((_, e) => Debug.WriteLine($"[text@window] '{e.Text}' handled={e.Handled}")), true);
    }

    public static string Describe(object? o) => o switch
    {
        null => "null",
        FrameworkElement fe when !string.IsNullOrEmpty(fe.Name) => $"{fe.GetType().Name}#{fe.Name}",
        _ => o.GetType().Name
    };
}
