namespace ButterMorph.UnitTests;

using ButterMorph.Abstractions;
using ButterMorph.Web.Razor;

/// <summary>
/// Rejects playground saves with a field diagnostic independent of its display text.
/// </summary>
internal sealed class RejectingPayloadSchemaDesignerHost : IButterMorphPayloadSchemaDesignerHost
{
    /// <inheritdoc />
    public Task<ButterMorphPayloadSchemaDesignerLoadResult> Load(ButterMorphPayloadSchemaDesignerLoadRequest request)
    {
        return Task.FromResult(new ButterMorphPayloadSchemaDesignerLoadResult());
    }

    /// <inheritdoc />
    public Task<ButterMorphPayloadSchemaDesignerSaveResult> Save(ButterMorphPayloadSchemaDesignerSaveRequest request)
    {
        return Task.FromResult(new ButterMorphPayloadSchemaDesignerSaveResult
        {
            Succeeded = false,
            Message = "Review this schema.",
            Diagnostics =
            [
                new DiagnosticEntry { Path = "Key", Code = "DuplicateKey", Message = "Already taken.", Severity = "Error" }
            ]
        });
    }
}
