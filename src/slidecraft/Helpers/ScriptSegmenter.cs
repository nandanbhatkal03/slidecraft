using System.Text;
using slidecraft.Services;

namespace slidecraft.Helpers;

/// <summary>A piece of text written entirely in one script.</summary>
/// <param name="Text">The characters of the segment.</param>
/// <param name="IsKannada"><c>true</c> if the segment is Kannada script.</param>
public readonly record struct ScriptSegment(string Text, bool IsKannada);

/// <summary>
/// Splits text into runs of Kannada and non-Kannada script so each run can be
/// exported with the right language tag and font (see spec §9.3).
/// </summary>
/// <remarks>
/// Neutral characters (spaces, punctuation, Latin digits, joiners such as
/// ZWNJ) do not start a new segment; they stay with the surrounding script,
/// so <c>"ನಮಸ್ಕಾರ, ಜಗತ್ತು"</c> is one Kannada run, not three.
/// </remarks>
public static class ScriptSegmenter
{
    /// <summary>Split <paramref name="text"/> into consecutive single-script segments.</summary>
    /// <returns>Segments in order; their concatenation equals <paramref name="text"/>. Empty input yields one empty non-Kannada segment.</returns>
    public static IReadOnlyList<ScriptSegment> Split(string text)
    {
        var segments = new List<ScriptSegment>();
        var current = new StringBuilder();
        bool? currentIsKannada = null; // null until the first letter decides the script

        foreach (var ch in text)
        {
            bool? script = LocalizationService.IsKannadaChar(ch) ? true
                         : char.IsLetter(ch) ? false
                         : null; // neutral

            if (script is not null && currentIsKannada is not null && script != currentIsKannada)
            {
                segments.Add(new ScriptSegment(current.ToString(), currentIsKannada.Value));
                current.Clear();
            }
            if (script is not null) currentIsKannada = script;
            current.Append(ch);
        }

        if (current.Length > 0 || segments.Count == 0)
            segments.Add(new ScriptSegment(current.ToString(), currentIsKannada ?? false));
        return segments;
    }
}
