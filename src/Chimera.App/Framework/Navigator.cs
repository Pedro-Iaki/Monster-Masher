namespace Chimera.App.Framework;

public enum ScreenId { Hub, Mixer, FusionResults, ArenaSetup, Arena, Profiles, Report }

/// <summary>Navigation requests from presenters. Implemented by the router.</summary>
public interface INavigator
{
    void Push(ScreenId screen);
    void Replace(ScreenId screen);
    void Back();
    void Quit();
}

/// <summary>Stack-based screen router. Screens are created on demand through a factory.</summary>
public sealed class ScreenRouter(Func<ScreenId, IScreen> factory) : INavigator
{
    private readonly Stack<(ScreenId id, IScreen screen)> _stack = new();
    private readonly Queue<Action> _pending = new();

    public bool QuitRequested { get; private set; }
    public IScreen? Current => _stack.Count > 0 ? _stack.Peek().screen : null;
    public ScreenId? CurrentId => _stack.Count > 0 ? _stack.Peek().id : null;
    public int Depth => _stack.Count;

    // Navigation is deferred to the end of the frame so a screen never disappears mid-draw.
    public void Push(ScreenId screen) => _pending.Enqueue(() => DoPush(screen));
    public void Replace(ScreenId screen) => _pending.Enqueue(() => { DoPop(); DoPush(screen); });
    public void Back() => _pending.Enqueue(() => { if (_stack.Count > 1) DoPop(); });
    public void Quit() => QuitRequested = true;

    public void ApplyPending()
    {
        while (_pending.Count > 0) _pending.Dequeue()();
    }

    private void DoPush(ScreenId id)
    {
        var s = factory(id);
        _stack.Push((id, s));
        s.OnEnter();
    }

    private void DoPop()
    {
        if (_stack.Count == 0) return;
        var (_, s) = _stack.Pop();
        s.OnExit();
        if (_stack.Count > 0) _stack.Peek().screen.OnEnter();
    }
}
