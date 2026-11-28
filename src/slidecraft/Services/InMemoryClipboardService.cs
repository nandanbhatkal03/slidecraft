namespace slidecraft.Services;

/// <summary>A private clipboard kept in memory; used when the system clipboard must not be touched (tests).</summary>
public sealed class InMemoryClipboardService : IClipboardService
{
    private string? _json;
    private string? _text;
    private byte[]? _png;

    /// <inheritdoc />
    public void SetElements(string elementsJson, string plainText, byte[]? pngImage)
    {
        _json = elementsJson;
        _text = plainText;
        _png = pngImage;
    }

    /// <summary>Simulate another app putting an image on the clipboard.</summary>
    public void SetExternalImage(byte[] png)
    {
        _json = null;
        _text = null;
        _png = png;
    }

    /// <summary>Simulate another app putting text on the clipboard.</summary>
    public void SetExternalText(string text)
    {
        _json = null;
        _png = null;
        _text = text;
    }

    /// <inheritdoc />
    public string? GetElementsJson() => _json;

    /// <inheritdoc />
    public byte[]? GetImagePng() => _png;

    /// <inheritdoc />
    public string? GetText() => _text;
}
