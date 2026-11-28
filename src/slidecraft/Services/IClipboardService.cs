namespace slidecraft.Services;

/// <summary>
/// Clipboard access for Cut / Copy / Paste. Behind an interface so the view
/// model can be tested without touching the real Windows clipboard.
/// </summary>
public interface IClipboardService
{
    /// <summary>
    /// Put slide elements on the clipboard.
    /// </summary>
    /// <param name="elementsJson">The elements serialized as JSON (app-private format).</param>
    /// <param name="plainText">Text of the copied text boxes, for pasting into other apps (may be empty).</param>
    /// <param name="pngImage">PNG bytes of a single copied image, for pasting into other apps (may be null).</param>
    void SetElements(string elementsJson, string plainText, byte[]? pngImage);

    /// <summary>The app-private element JSON on the clipboard, or <c>null</c>.</summary>
    string? GetElementsJson();

    /// <summary>An image on the clipboard as PNG bytes, or <c>null</c>.</summary>
    byte[]? GetImagePng();

    /// <summary>Plain text on the clipboard, or <c>null</c>.</summary>
    string? GetText();
}
