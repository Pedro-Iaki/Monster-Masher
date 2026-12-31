using Chimera.Balance.Profiles;
using Chimera.Balance.Tuning;
using Chimera.Core.Content;

namespace Chimera.App.Controllers;

/// <summary>
/// Holds the content the app runs on: base content plus the active balance profile (FR-62).
/// Everything that needs content reads <see cref="Current"/> at use time, so profile switches apply live.
/// </summary>
public sealed class ContentProvider(TuneCatalog catalog)
{
    public TuneCatalog Catalog { get; } = catalog;
    public ContentDatabase Current { get; private set; } = catalog.Base;
    public BalanceProfile Active { get; private set; } = BalanceProfile.CreateDefault();

    /// <summary>Switches to a profile, unless it has a blocking problem: then the last working content stays.</summary>
    public bool Activate(BalanceProfile profile)
    {
        if (TuneOverrides.Apply(Catalog, profile.Values).Content is not { } content) return false;
        Active = profile;
        Current = content;
        return true;
    }
}
