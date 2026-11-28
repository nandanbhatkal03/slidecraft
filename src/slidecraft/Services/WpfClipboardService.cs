using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media.Imaging;

namespace slidecraft.Services;

/// <summary>
/// The Windows clipboard. Copied elements are stored in an app-private
/// format (JSON) plus plain text and, for a single image, a bitmap, so
/// they also paste into other applications. Clipboard errors (another
/// process holding it open) are swallowed: copy/paste simply does nothing.
/// </summary>
public sealed class WpfClipboardService : IClipboardService
{
    /// <summary>Clipboard format name for copied slide elements.</summary>
    public const string ElementsFormat = "Slidecraft.Elements.v1";

    /// <inheritdoc />
    public void SetElements(string elementsJson, string plainText, byte[]? pngImage)
    {
        var data = new DataObject();
        data.SetData(ElementsFormat, elementsJson);
        if (!string.IsNullOrEmpty(plainText)) data.SetText(plainText);
        if (pngImage is not null && Decode(pngImage) is { } bitmap) data.SetImage(bitmap);
        Try(() => Clipboard.SetDataObject(data, copy: true));
    }

    /// <inheritdoc />
    public string? GetElementsJson() =>
        Try(() => Clipboard.ContainsData(ElementsFormat) ? Clipboard.GetData(ElementsFormat) as string : null);

    /// <inheritdoc />
    public byte[]? GetImagePng() => Try(() =>
    {
        if (!Clipboard.ContainsImage() || Clipboard.GetImage() is not { } image) return null;
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(image));
        using var ms = new MemoryStream();
        encoder.Save(ms);
        return ms.ToArray();
    });

    /// <inheritdoc />
    public string? GetText() => Try(() => Clipboard.ContainsText() ? Clipboard.GetText() : null);

    private static BitmapSource? Decode(byte[] png)
    {
        try
        {
            var decoder = BitmapDecoder.Create(new MemoryStream(png), BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
            return decoder.Frames[0];
        }
        catch (Exception ex) when (ex is NotSupportedException or FileFormatException or IOException)
        {
            return null;
        }
    }

    private static T? Try<T>(Func<T?> action)
    {
        try { return action(); }
        catch (ExternalException) { return default; }
    }

    private static void Try(Action action)
    {
        try { action(); }
        catch (ExternalException) { /* clipboard busy */ }
    }
}
