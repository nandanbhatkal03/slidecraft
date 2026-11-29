using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using slidecraft.Models;

namespace slidecraft.ViewModels;

/// <summary>
/// ViewModel wrapper around a <see cref="SlideElement"/>. Exposes all
/// properties for data binding, syncs changes back to the model, and
/// provides ready-to-use WPF values (font, decorations, alignment) for views.
/// </summary>
public partial class ElementViewModel : ObservableObject
{
    /// <summary>Inner padding of text boxes in points: PowerPoint's default 7.2 pt left/right, 3.6 pt top/bottom.</summary>
    public static readonly Thickness TextPadding = new(7.2, 3.6, 7.2, 3.6);

    /// <summary>The underlying model element.</summary>
    public SlideElement Model { get; }

    /// <summary>Whether this element is a <see cref="TextElement"/>.</summary>
    public bool IsText => Model is TextElement;

    /// <summary>Whether this element is an <see cref="ImageElement"/>.</summary>
    public bool IsImage => Model is ImageElement;

    /// <summary>Whether the element is selected on the canvas.</summary>
    [ObservableProperty] private bool _isSelected;

    // ── Position / size ──────────────────────────────────────────────

    [ObservableProperty] private double _x;
    partial void OnXChanged(double value) => Model.X = value;

    [ObservableProperty] private double _y;
    partial void OnYChanged(double value) => Model.Y = value;

    [ObservableProperty] private double _width;
    partial void OnWidthChanged(double value) => Model.Width = value;

    [ObservableProperty] private double _height;
    partial void OnHeightChanged(double value) => Model.Height = value;

    // ── Placeholder ──────────────────────────────────────────────────

    /// <summary>Whether this element came from a slide layout.</summary>
    public bool IsPlaceholder => Model.IsPlaceholder;

    /// <summary>The placeholder role, if any.</summary>
    public PlaceholderType PlaceholderType => Model.PlaceholderType;

    /// <summary>A layout placeholder the user has not typed into yet (shows a prompt in the editor only).</summary>
    public bool IsEmptyPlaceholder => IsText && IsPlaceholder && string.IsNullOrEmpty(Text);

    /// <summary>Resource key of the prompt shown in an empty placeholder.</summary>
    public string PromptKey => Services.LayoutFactory.PromptKey(PlaceholderType);

    // ── Text-specific ────────────────────────────────────────────────

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEmptyPlaceholder))]
    private string _text = "";
    partial void OnTextChanged(string value) { if (Model is TextElement t) t.Text = value; }

    [ObservableProperty] private double _fontSize = 24;
    partial void OnFontSizeChanged(double value) { if (Model is TextElement t) t.FontSize = value; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FontWeightValue))]
    private bool _bold;
    partial void OnBoldChanged(bool value) { if (Model is TextElement t) t.Bold = value; }

    [ObservableProperty] private bool _italic;
    partial void OnItalicChanged(bool value) { if (Model is TextElement t) t.Italic = value; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TextDecorationsValue))]
    private bool _underline;
    partial void OnUnderlineChanged(bool value) { if (Model is TextElement t) t.Underline = value; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TextDecorationsValue))]
    private bool _strikethrough;
    partial void OnStrikethroughChanged(bool value) { if (Model is TextElement t) t.Strikethrough = value; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FontFamilyValue))]
    [NotifyPropertyChangedFor(nameof(FontWeightValue))]
    private string _fontFamily = TextElement.DefaultBodyFont;
    partial void OnFontFamilyChanged(string value) { if (Model is TextElement t) t.FontFamily = value; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TextAlignmentValue))]
    private TextAlign _alignment;
    partial void OnAlignmentChanged(TextAlign value) { if (Model is TextElement t) t.Alignment = value; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(VerticalAlignmentValue))]
    private VerticalAnchor _verticalAnchor;
    partial void OnVerticalAnchorChanged(VerticalAnchor value) { if (Model is TextElement t) t.VerticalAnchor = value; }

    [ObservableProperty] private string _colorHex = "000000";
    partial void OnColorHexChanged(string value) { if (Model is TextElement t) t.ColorHex = value; }

    // ── WPF-ready values for views ───────────────────────────────────

    /// <summary>The element's font with the Kannada fallbacks appended (see <see cref="Helpers.SlideFonts"/>).</summary>
    public FontFamily FontFamilyValue => Helpers.SlideFonts.Resolve(FontFamily, Bold).Family;

    /// <summary>
    /// The weight to draw with: Bold when bold, otherwise the weight of the font's
    /// face (Light for "Calibri Light"), so Bold and Italic also work on such fonts.
    /// </summary>
    public FontWeight FontWeightValue => Helpers.SlideFonts.Resolve(FontFamily, Bold).Weight;

    /// <summary>Underline and/or strikethrough decorations.</summary>
    public TextDecorationCollection? TextDecorationsValue
    {
        get
        {
            if (!Underline && !Strikethrough) return null;
            var decorations = new TextDecorationCollection();
            if (Underline) decorations.Add(TextDecorations.Underline);
            if (Strikethrough) decorations.Add(TextDecorations.Strikethrough);
            return decorations;
        }
    }

    /// <summary>The paragraph alignment as a WPF value.</summary>
    public TextAlignment TextAlignmentValue => Alignment switch
    {
        TextAlign.Center => TextAlignment.Center,
        TextAlign.Right => TextAlignment.Right,
        TextAlign.Justify => TextAlignment.Justify,
        _ => TextAlignment.Left
    };

    /// <summary>The vertical anchor as a WPF value.</summary>
    public VerticalAlignment VerticalAlignmentValue => VerticalAnchor switch
    {
        VerticalAnchor.Middle => VerticalAlignment.Center,
        VerticalAnchor.Bottom => VerticalAlignment.Bottom,
        _ => VerticalAlignment.Top
    };

    // ── Image-specific ───────────────────────────────────────────────

    /// <summary>Decoded image for display (null for text or undecodable data).</summary>
    [ObservableProperty] private ImageSource? _imageSource;

    /// <summary>Creates a new <see cref="ElementViewModel"/> wrapping the given model.</summary>
    public ElementViewModel(SlideElement element)
    {
        Model = element;
        _x = element.X;
        _y = element.Y;
        _width = element.Width;
        _height = element.Height;

        if (element is TextElement txt)
        {
            _text = txt.Text;
            _fontSize = txt.FontSize;
            _bold = txt.Bold;
            _italic = txt.Italic;
            _underline = txt.Underline;
            _strikethrough = txt.Strikethrough;
            _fontFamily = txt.FontFamily;
            _alignment = txt.Alignment;
            _verticalAnchor = txt.VerticalAnchor;
            _colorHex = txt.ColorHex;
        }
        else if (element is ImageElement img)
        {
            _imageSource = LoadImage(img.Data);
        }
    }

    /// <summary>Decode image bytes into a frozen WPF <see cref="BitmapImage"/>.</summary>
    private static BitmapImage? LoadImage(byte[] data)
    {
        if (data.Length == 0) return null;
        try
        {
            var bmp = new BitmapImage();
            bmp.BeginInit();
            bmp.StreamSource = new MemoryStream(data);
            bmp.CacheOption = BitmapCacheOption.OnLoad;
            bmp.EndInit();
            bmp.Freeze();
            return bmp;
        }
        catch (Exception ex) when (ex is NotSupportedException or FileFormatException or IOException or ArgumentException)
        {
            return null;
        }
    }
}
