using slidecraft.Models;

namespace slidecraft.Services;

/// <summary>
/// Default <see cref="IPptxService"/>: writes with <see cref="PptxExportService"/>
/// and reads with <see cref="PptxImportService"/>.
/// </summary>
public sealed class PptxService : IPptxService
{
    private readonly PptxExportService _exporter = new();
    private readonly PptxImportService _importer = new();

    /// <inheritdoc />
    public void Save(PresentationModel model, string path) => _exporter.Save(model, path);

    /// <inheritdoc />
    public (PresentationModel Model, int SkippedCount) Open(string path) => _importer.Open(path);
}
