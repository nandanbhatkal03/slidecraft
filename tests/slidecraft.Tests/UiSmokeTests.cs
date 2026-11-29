using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;
using FlaUI.Core.Input;
using FlaUI.Core.WindowsAPI;
using FlaUI.UIA3;
using slidecraft.Models;
using slidecraft.Services;
using Xunit;
using FlaUIApplication = FlaUI.Core.Application;

namespace slidecraft.Tests;

/// <summary>
/// A <see cref="FactAttribute"/> that runs only when <c>SLIDECRAFT_UI_TESTS=1</c>:
/// UI tests move the real mouse and type on the real keyboard, so a plain
/// <c>dotnet test</c> must not run them while someone is using the computer.
/// </summary>
public sealed class UiFactAttribute : FactAttribute
{
    /// <summary>Skip unless UI tests were asked for.</summary>
    public UiFactAttribute()
    {
        if (Environment.GetEnvironmentVariable("SLIDECRAFT_UI_TESTS") != "1")
            Skip = "UI smoke test: set SLIDECRAFT_UI_TESTS=1 to run it (it takes over mouse and keyboard).";
    }
}

/// <summary>
/// End-to-end smoke test through Windows UI Automation (FlaUI): start the real
/// app, click the empty title placeholder, type, and check the text arrived.
/// </summary>
public sealed class UiSmokeTests
{
    /// <summary>Click the empty title placeholder, type "Hello": the editor, the slide and the dirty flag all show it.</summary>
    [UiFact]
    public void ClickTitlePlaceholder_TypeHello_TextReachesSlide()
    {
        SetProcessDpiAwarenessContext(new IntPtr(-4)); // per-monitor v2: UIA and mouse use physical pixels

        var exe = Path.Combine(AppContext.BaseDirectory, "slidecraft.exe");
        Assert.True(File.Exists(exe), $"App not built next to the tests: {exe}");

        using var automation = new UIA3Automation();
        var app = FlaUIApplication.Launch(exe);
        try
        {
            var window = app.GetMainWindow(automation, TimeSpan.FromSeconds(20))
                         ?? throw new InvalidOperationException("Main window did not appear.");
            window.SetForeground();
            Wait.UntilInputIsProcessed();

            var scroller = window.FindFirstDescendant(cf => cf.ByAutomationId("CanvasScroller"))
                           ?? throw new InvalidOperationException("Slide canvas not found.");
            var zoomText = window.FindFirstDescendant(cf => cf.ByAutomationId("StatusZoomPercent"))
                ?.FindFirstDescendant(cf => cf.ByControlType(ControlType.Text))?.Name ?? "100%";
            var zoom = int.Parse(zoomText.TrimEnd('%')) / 100.0;
            var dpiScale = GetDpiForWindow(window.Properties.NativeWindowHandle.Value) / 96.0;

            // The slide (962 x 542 frame) is centred in the scroller; click the middle of the title placeholder.
            var title = LayoutFactory.TemplateFor(LayoutFactory.Title, PlaceholderType.Title)!;
            var area = scroller.BoundingRectangle;
            var scale = zoom * dpiScale;
            var target = new System.Drawing.Point(
                (int)(area.X + area.Width / 2.0 + (title.X + title.Width / 2 + 1 - 481) * scale),
                (int)(area.Y + area.Height / 2.0 + (title.Y + title.Height / 2 + 1 - 271) * scale));

            Mouse.Click(target);
            Wait.UntilInputIsProcessed(TimeSpan.FromMilliseconds(500));
            Keyboard.Type("Hello");
            Wait.UntilInputIsProcessed(TimeSpan.FromMilliseconds(500));

            // 1. The inline editor holds the typed text (it commits to the model on every keystroke).
            var editor = Poll(() => scroller.FindAllDescendants(cf => cf.ByControlType(ControlType.Edit))
                .FirstOrDefault(e => e.Patterns.Value.IsSupported && e.Patterns.Value.Pattern.Value.Value == "Hello"));
            Assert.NotNull(editor);

            // 2. Esc ends editing; the slide now draws the model's text, and the deck is dirty.
            Keyboard.Press(VirtualKeyShort.ESCAPE);
            Wait.UntilInputIsProcessed(TimeSpan.FromMilliseconds(500));
            var rendered = Poll(() => scroller.FindFirstDescendant(cf => cf.ByControlType(ControlType.Text).And(cf.ByName("Hello"))));
            Assert.NotNull(rendered);
            Assert.Contains("*", window.Title);
        }
        finally
        {
            app.Kill(); // the deck is unsaved on purpose; skip the save prompt
            app.Dispose();
        }
    }

    private static T? Poll<T>(Func<T?> probe) where T : class
    {
        var watch = Stopwatch.StartNew();
        while (watch.Elapsed < TimeSpan.FromSeconds(5))
        {
            if (probe() is { } found) return found;
            Thread.Sleep(100);
        }
        return null;
    }

    [DllImport("user32.dll")] private static extern uint GetDpiForWindow(IntPtr hwnd);
    [DllImport("user32.dll")] private static extern bool SetProcessDpiAwarenessContext(IntPtr value);
}
