using Chimera.Core.Content;
using Chimera.Core.Fusion.Stages;

namespace Chimera.Core.Fusion;

/// <summary>Runs the fusion stages in order for one offspring (.spec/design/fusion-algorithm.md §2).</summary>
public sealed class OffspringGenerator(ContentDatabase content)
{
    public static IReadOnlyList<IFusionStage> DefaultStages { get; } =
    [
        new FreeGenomeStage(),
        new PoolStage(),
        new TraitStage(),
        new FillStage(),
        new ConflictStage(),
        new MutationStage(),
        new LeftoverStage(),
        new FinalizeStage(),
        new InheritanceStage(),
    ];

    public IReadOnlyList<IFusionStage> Stages { get; init; } = DefaultStages;

    public OffspringDraft Generate(FusionRequest request, int index)
    {
        var draft = new OffspringDraft(content, request, index);
        foreach (var stage in Stages) stage.Run(draft);
        return draft;
    }
}
