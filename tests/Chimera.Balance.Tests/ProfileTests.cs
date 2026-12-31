using Chimera.Balance.Batches;
using Chimera.Balance.Profiles;
using Chimera.Balance.Reports;
using Chimera.Balance.Runs;
using Chimera.Balance.Tuning;
using Chimera.Core.Content;
using static Chimera.Balance.Tests.TestCatalog;

namespace Chimera.Balance.Tests;

public class ProfileTests
{
    [Fact]
    public void ProfilesRoundTripThroughTheStore()
    {
        var store = new ProfileStore(TempDir());
        var p = Profile("Glass cannons", ("sim.defaultHp", 40), ("scenarios.duel.category", TuneValue.Of("Tank")));
        p.Description = "low hp";
        store.Save(p);
        var all = store.LoadAll(Catalog);
        Assert.Equal(BalanceProfile.DefaultName, all[0].Name);
        var loaded = all.Single(x => x.Name == "Glass cannons");
        Assert.Equal(40, loaded.Overrides["sim.defaultHp"].Value.Number);
        Assert.Equal(60, loaded.Overrides["sim.defaultHp"].Default!.Value.Number);
        Assert.Equal("Tank", loaded.Overrides["scenarios.duel.category"].Value.Option);
        store.Rename(all[1], "Glass");
        Assert.Equal(["Default", "Glass"], store.LoadAll(Catalog).Select(x => x.Name));
    }

    [Fact]
    public void NamesThatShareAFileNameDoNotReplaceEachOther()
    {
        var store = new ProfileStore(TempDir());
        foreach (var name in new[] { "Low steer", "low-steer", "low steer", "low_steer" }) store.Save(new BalanceProfile { Name = name, Description = name });
        var reopened = new ProfileStore(store.Directory);
        var all = reopened.LoadAll(Catalog).Skip(1).ToList();
        Assert.Equal(4, all.Count);
        Assert.All(all, p => Assert.Equal(p.Name, p.Description));
        reopened.Delete("low steer");
        Assert.Equal(["Low steer", "low-steer", "low_steer"], reopened.LoadAll(Catalog).Skip(1).Select(p => p.Name).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void UnreadableProfilesAreReported()
    {
        var store = new ProfileStore(TempDir());
        File.WriteAllText(Path.Combine(store.Directory, "broken.json"), "{ \"name\": ");
        File.WriteAllText(Path.Combine(store.Directory, "typed.json"), "{ \"name\": \"T\", \"overrides\": { \"sim.defaultHp\": [1] } }");
        store.Save(new BalanceProfile { Name = "Good" });
        var warnings = new List<string>();
        Assert.Equal(["Default", "Good"], store.LoadAll(Catalog, warnings).Select(p => p.Name));
        Assert.Equal(2, warnings.Count);
        Assert.Contains(warnings, w => w.Contains("broken.json"));
    }

    [Fact] // AC-13
    public void OriginalFormatLoadsAndHomingMultMergesIntoHomingStrength()
    {
        var store = new ProfileStore(TempDir());
        File.WriteAllText(Path.Combine(store.Directory, "old.json"),
            "{ \"name\": \"Old\", \"description\": \"\", \"overrides\": { \"modifiers.homingMult\": 0.5, \"sim.defaultSpeedM\": 21 }, \"isDefault\": false }");
        var p = store.LoadAll(Catalog).Single(p => p.Name == "Old");
        Assert.Equal(21, p.Overrides["sim.defaultSpeedM"].Value.Number);
        Assert.Equal(Catalog["sim.steerRate"].Default.Number * 0.5, p.Overrides["sim.steerRate"].Value.Number);
        Assert.False(p.Overrides.ContainsKey("modifiers.homingMult"));
        Assert.Empty(TuneOverrides.Apply(Catalog, p.Values).Problems);
    }

    [Fact] // AC-13
    public void ProfilesInTheRepositoryAreUsable()
    {
        var warnings = new List<string>();
        var all = new ProfileStore(Workspace.ProfilesDir()).LoadAll(Catalog, warnings);
        Assert.Empty(warnings);
        foreach (var p in all) Assert.NotNull(TuneOverrides.Apply(Catalog, p.Values).Content);
    }

    [Fact]
    public void SettingTheDefaultRemovesTheOverride()
    {
        var p = Profile("P", ("sim.defaultHp", 45));
        p.Set(Catalog["sim.defaultHp"], 60);
        Assert.Empty(p.Overrides);
    }

    [Fact]
    public void BatchRunIsStoredAsParquetAndDigested()
    {
        var runs = new RunStore(TempDir());
        var profile = Profile("Test", ("sim.defaultHp", 50));
        profile.Overrides["nope.nothing"] = new ProfileOverride(1);
        var data = BatchRunner.Run(Catalog, profile, new BatchSettings(Fusions: 2, RunsPerFight: 1, Seed: 3));
        var stored = runs.Write(data);
        foreach (var t in new[] { "run", "fights", "offspring", "overrides" }) Assert.True(File.Exists(runs.File(stored.RunId, t)));

        var info = Assert.Single(runs.ListRuns());
        Assert.Equal(stored with { CreatedUtc = info.CreatedUtc }, info);
        Assert.Equal(stored.CreatedUtc, info.CreatedUtc, TimeSpan.FromMilliseconds(1));
        var read = runs.Read(info);
        Assert.Equal(data.Fights, read.Fights);
        Assert.Equal(data.Offspring, read.Offspring);
        Assert.Equal([new OverrideRow("sim.defaultHp", "50", "60")], read.Overrides); // the unknown path changed nothing

        var digest = RunDigestBuilder.Build(runs, info, Catalog);
        Assert.Equal(Catalog.Base.Scenarios.Count, digest.Pacing.Count);
        Assert.Equal(Catalog.Base.StandardSpecies.Count(), digest.Species.Count);
        Assert.Equal(data.Offspring.Count, digest.Fusion!.Offspring);
        Assert.NotEmpty(digest.Flags);
        Assert.NotEqual(info.RunId, runs.Write(data).RunId); // never overwrites a stored run
    }

    [Fact] // AC-12: nothing is shared between batches
    public void TwoProfilesCanRunAtOnce()
    {
        var settings = new BatchSettings(0, 1, 5);
        BalanceProfile[] profiles = [BalanceProfile.CreateDefault(), Profile("Fast burn", ("code.damage.burnTickS", 0.1), ("sim.defaultHp", 30))];
        var alone = profiles.Select(p => BatchRunner.Run(Catalog, p, settings).Fights).ToList();
        var together = profiles.AsParallel().AsOrdered().Select(p => BatchRunner.Run(Catalog, p, settings).Fights).ToList();
        Assert.Equal(alone[0], together[0]);
        Assert.Equal(alone[1], together[1]);
        Assert.NotEqual(alone[0], alone[1]);
    }

    [Fact]
    public void BatchRefusesABrokenProfile()
    {
        var p = new BalanceProfile { Name = "Broken" };
        p.Overrides["sim.arenaWidthM"] = new ProfileOverride(0);
        Assert.Throws<ContentException>(() => BatchRunner.Run(Catalog, p, new BatchSettings(0, 1, 1)));
    }
}
