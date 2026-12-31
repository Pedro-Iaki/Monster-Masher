using Chimera.Core.Content;
using Chimera.Core.Genomes;
using Chimera.Core.Monsters;
using Chimera.Core.Traits;

namespace Chimera.Core.Tests;

/// <summary>Shared helpers: the real content database, loaded once.</summary>
public static class TestContent
{
    private static readonly Lazy<ContentDatabase> Lazy = new(ContentLoader.LoadDefault);
    public static ContentDatabase Db => Lazy.Value;

    public static Genome G(string id, double? value = null, bool free = false) => new(Db.Genomes[id], value, free);

    public static Trait T(string trigger, double? tv, string action, double? av, params Genome[] mods)
    {
        var t = new Trait(G(trigger, tv), G(action, av));
        foreach (var m in mods)
        {
            if (m.Slot == GenomeSlot.PreTrigger) t.PreTriggers.Add(m);
            else t.Modifiers.Add(m);
        }
        return t;
    }

    public static MonsterBlueprint Species(string id) => Db.GetSpecies(id).CreateCopy();
}
