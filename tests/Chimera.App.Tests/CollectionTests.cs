using Chimera.App.Controllers;
using Chimera.App.Presenters;

namespace Chimera.App.Tests;

public sealed class CollectionTests : IDisposable
{
    private readonly TestApp _app = new();

    public void Dispose() => _app.Dispose();

    private Guid AdoptMinotaur()
    {
        var bp = _app.Services.Collection.Instantiate(MonsterRef.Species("minotaur"))!;
        _app.Services.Collection.Adopt(bp, []);
        return bp.Id;
    }

    [Fact]
    public void AProfileLimitsShownValuesButNeverTheSaveFile()
    {
        var id = AdoptMinotaur();
        double Vitality() => _app.Services.Collection.Peek(MonsterRef.Chimera(id))!.AllGenomes.First(g => g.Id == "vitality").Value;
        var (value, saved) = (Vitality(), File.ReadAllText(_app.SavePath));

        var balance = _app.Services.Balance;
        var profile = balance.Create(null);
        balance.SetValues(profile, [(balance.Catalog["genomes.vitality.max"], value / 2), (balance.Catalog["genomes.vitality.baseValue"], value / 2)]);
        Assert.True(balance.Activate(profile), string.Join(" ", balance.Problems(profile).Select(p => p.Message)));
        Assert.Equal(value / 2, Vitality());
        _app.Services.Collection.Save();
        Assert.Equal(saved, File.ReadAllText(_app.SavePath));

        balance.Activate(balance.Profiles[0]);
        Assert.Equal(value, Vitality());
    }

    [Fact]
    public void DeletingAChimeraAsksFirst()
    {
        var id = AdoptMinotaur();
        var hub = new HubPresenter(_app.Services);
        hub.OnEnter();
        Assert.NotNull(hub.Send(new HubIntent.Select(MonsterRef.Chimera(id)), new HubIntent.Delete()).ConfirmDelete);
        Assert.Single(hub.Send(new HubIntent.AnswerDelete(false)).Chimeras);
        Assert.Empty(hub.Send(new HubIntent.Delete(), new HubIntent.AnswerDelete(true)).Chimeras);
    }
}
