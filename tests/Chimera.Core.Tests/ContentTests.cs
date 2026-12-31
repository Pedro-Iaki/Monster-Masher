using Chimera.Core.Content;
using Chimera.Core.Monsters;

namespace Chimera.Core.Tests;

public class ContentTests
{
    [Fact]
    public void RealContentLoadsWithoutProblems()
    {
        var db = TestContent.Db;
        Assert.True(db.Genomes.All.Count > 60);
        Assert.True(db.StandardSpecies.Count() >= 12);
        Assert.Equal(SpeciesRole.Benchmark, db.Benchmark.Role);
    }

    [Fact]
    public void TotemShamanNestsPayloadIntoSummon()
    {
        var bp = TestContent.Species("totem_shaman");
        Assert.Equal(2, bp.Traits.Count);
        Assert.True(bp.Traits[0].IsSummon);
        Assert.Single(bp.Traits[0].Payload);
        Assert.Equal("projectile", bp.Traits[0].Payload[0].Trigger.Id);
        Assert.Equal(2, bp.SlotsUsed); // summon trait does not use a slot
    }

    [Fact]
    public void ValidatorRejectsBothLists()
    {
        var dir = Directory.CreateTempSubdirectory().FullName;
        var src = ContentLoader.LocateContentDirectory();
        File.Copy(Path.Combine(src, "species.json"), Path.Combine(dir, "species.json"));
        File.Copy(Path.Combine(src, "balance.json"), Path.Combine(dir, "balance.json"));
        var genomes = File.ReadAllText(Path.Combine(src, "genomes.json"))
            .Replace("\"blacklist\": [\"trigger/id:weapon\"]", "\"blacklist\": [\"trigger/id:weapon\"], \"whitelist\": [\"trigger/id:timer\"]");
        File.WriteAllText(Path.Combine(dir, "genomes.json"), genomes);
        var ex = Assert.Throws<ContentException>(() => ContentLoader.Load(dir));
        Assert.Contains(ex.Problems, p => p.Contains("both a whitelist and a blacklist"));
    }
}
