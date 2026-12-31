using Chimera.Core.Scenarios;
using Chimera.Core.Tuning;

namespace Chimera.Core.Content;

/// <summary>
/// Content as read from disk, before it is linked and validated (D-051). Balance profiles replace values here
/// and then call <see cref="ContentLoader.Build"/>, so every override goes through the same checks as the files.
/// Treat it as immutable: use <c>with</c> to make a changed copy.
/// </summary>
public sealed record ContentSource
{
    public required BalanceConfig Balance { get; init; }
    public required GenomeFileDto Genomes { get; init; }
    public required SpeciesFileDto Species { get; init; }
    public required ScenarioFileDto Scenarios { get; init; }
    /// <summary>Values that live beside the code that uses them ([TuneGroup] classes).</summary>
    public TuningSet Tuning { get; init; } = TuningSet.Defaults;
}
