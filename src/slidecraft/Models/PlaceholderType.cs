namespace slidecraft.Models;

/// <summary>The role of a layout placeholder.</summary>
public enum PlaceholderType
{
    /// <summary>Not a placeholder (an ordinary text box or image).</summary>
    None,

    /// <summary>Slide title.</summary>
    Title,

    /// <summary>Subtitle on a Title Slide.</summary>
    Subtitle,

    /// <summary>Body / content text.</summary>
    Body
}
