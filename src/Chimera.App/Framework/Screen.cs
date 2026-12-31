namespace Chimera.App.Framework;

/// <summary>A screen of the app. Concrete screens compose a presenter and a view (see ScreenBase).</summary>
public interface IScreen
{
    string Title { get; }
    void OnEnter();
    void OnExit();
    /// <summary>Update and draw one frame.</summary>
    void Frame(Ui ui);
}

/// <summary>Presenter contract: model → view model, intents → controller calls (constitution P5).</summary>
public interface IPresenter<out TViewModel, in TIntent>
{
    void OnEnter() { }
    void OnExit() { }
    /// <summary>Per-frame model progression that is not driven by input (e.g. stepping a fight).</summary>
    void Update(float frameTime) { }
    TViewModel BuildViewModel();
    void Handle(TIntent intent);
}

/// <summary>View contract: draws a view model and reports user intents. Never touches the model.</summary>
public interface IView<in TViewModel, TIntent>
{
    void Draw(TViewModel vm, Ui ui, List<TIntent> intents);
}

/// <summary>Glue: each frame builds the view model, draws it, and feeds intents back to the presenter.</summary>
public class ScreenBase<TViewModel, TIntent>(string title, IPresenter<TViewModel, TIntent> presenter, IView<TViewModel, TIntent> view) : IScreen
{
    private readonly List<TIntent> _intents = [];
    private readonly Queue<TIntent> _injected = new();

    public string Title { get; } = title;
    protected IPresenter<TViewModel, TIntent> Presenter { get; } = presenter;

    public virtual void OnEnter() => Presenter.OnEnter();
    public virtual void OnExit() => Presenter.OnExit();

    /// <summary>Queues an intent as if the view had produced it (automation, tests).</summary>
    public void Inject(TIntent intent) => _injected.Enqueue(intent);

    public void Frame(Ui ui)
    {
        while (_injected.Count > 0) Presenter.Handle(_injected.Dequeue());
        Presenter.Update(Raylib_cs.Raylib.GetFrameTime());
        var vm = Presenter.BuildViewModel();
        _intents.Clear();
        view.Draw(vm, ui, _intents);
        foreach (var intent in _intents) Presenter.Handle(intent);
    }
}
