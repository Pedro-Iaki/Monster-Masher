using Chimera.App.Controllers;
using Chimera.App.Framework;
using Chimera.Core.Content;

namespace Chimera.App.Presenters;

/// <summary>What presenters may use: content (read-only, live), controllers, navigation.</summary>
public sealed class AppServices(
    ContentProvider provider,
    CollectionController collection,
    FusionController fusion,
    ArenaController arena,
    BalanceController balance,
    INavigator navigator,
    MonsterCardBuilder cards)
{
    /// <summary>Content with the active balance profile applied (changes when the profile changes).</summary>
    public ContentDatabase Content => Provider.Current;
    public ContentProvider Provider { get; } = provider;
    public CollectionController Collection { get; } = collection;
    public FusionController Fusion { get; } = fusion;
    public ArenaController Arena { get; } = arena;
    public BalanceController Balance { get; } = balance;
    public INavigator Navigator { get; } = navigator;
    public MonsterCardBuilder Cards { get; } = cards;
}

/// <summary>A row in a monster picker list.</summary>
public sealed record PickerEntry(MonsterRef Ref, string Name, uint Color, string Tag, string Tooltip, bool Selected, bool Disabled = false);

public static class PickerEntries
{
    public static List<PickerEntry> Library(AppServices s, Func<MonsterRef, bool> selected) =>
        s.Collection.Library.Select(sp =>
        {
            var r = MonsterRef.Species(sp.Id);
            var tag = sp.Role == Chimera.Core.Monsters.SpeciesRole.Dev ? "dev" : "base";
            return new PickerEntry(r, sp.Name, sp.Template.Color, tag, (tag == "dev" ? "Test monster for developers." : "Base monster: unlimited copies.") + (sp.Description.Length > 0 ? "\n" + sp.Description : ""), selected(r));
        }).ToList();

    public static List<PickerEntry> Chimeras(AppServices s, Func<MonsterRef, bool> selected, Func<Guid, bool>? disabled = null) =>
        s.Collection.Chimeras.Select(c =>
        {
            var r = MonsterRef.Chimera(c.Id);
            return new PickerEntry(r, c.Name, c.Color, $"d{c.FusionDepth}",
                $"Chimera, fusion depth {c.FusionDepth}." + (disabled?.Invoke(c.Id) == true ? "\nAlready picked as the other parent." : ""), selected(r), disabled?.Invoke(c.Id) ?? false);
        }).ToList();
}
