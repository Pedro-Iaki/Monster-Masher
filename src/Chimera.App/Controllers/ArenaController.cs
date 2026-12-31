using Chimera.Core.Content;
using Chimera.Core.Scenarios;
using Chimera.Core.Simulation;

namespace Chimera.App.Controllers;

/// <summary>Owns the live fight: setup, world, fixed-step stepping with pause and speed (US-3, US-4).</summary>
public sealed class ArenaController(ContentProvider provider)
{
    private float _accumulator;
    private ContentDatabase? _presetContent;

    /// <summary>Active-profile content; fights pick up profile changes on start/restart.</summary>
    public ContentDatabase Content => provider.Current;

    /// <summary>The setup being edited on the arena setup screen (or queued by "Test in arena").</summary>
    public ArenaSetup Setup { get; set; } = new();
    public ulong Seed { get; set; } = 1;
    public string? ScenarioId { get; set; }

    public World? World { get; private set; }
    public bool Paused { get; set; }
    public int Speed { get; set; } = 1;

    public void Start(ISimulationObserver? observer)
    {
        // A preset picked under another profile is set up again: the scenario itself may have changed.
        if (ScenarioId is { } id && Setup.Slots.Count > 0 && _presetContent is not null && !ReferenceEquals(_presetContent, Content))
            UseScenario(Content.GetScenario(id), Setup.Slots[0].Blueprint, Seed);
        var setup = new ArenaSetup { TimeLimit = Setup.TimeLimit, Title = Setup.Title };
        setup.Slots.AddRange(Setup.Slots.Select(s => s with { Blueprint = Content.Relink(s.Blueprint) }));
        World = ScenarioFactory.CreateWorld(Content, setup, Seed, observer);
        _accumulator = 0;
        Paused = false;
    }

    public void Restart(ISimulationObserver? observer) => Start(observer);

    /// <summary>Advances the world by real frame time × speed, in fixed steps (max 8 steps per frame × speed).</summary>
    public void Advance(float frameTime)
    {
        if (World is null || Paused || World.Finished) return;
        var dt = World.Balance.Dt;
        _accumulator += MathF.Min(frameTime, 0.1f) * Speed;
        var maxSteps = 8 * Speed;
        while (_accumulator >= dt && maxSteps-- > 0 && !World.Finished)
        {
            World.Step();
            _accumulator -= dt;
        }
        if (maxSteps <= 0) _accumulator = 0;
    }

    public void StepOnce()
    {
        if (World is { Finished: false }) World.Step();
    }

    /// <summary>Prepares a scenario preset around a subject (same setups as evaluation).</summary>
    public void UseScenario(ScenarioDefinition scenario, Chimera.Core.Monsters.MonsterBlueprint subject, ulong rosterSeed)
    {
        Setup = ScenarioFactory.FromScenario(Content, scenario, subject, rosterSeed);
        ScenarioId = scenario.Id;
        _presetContent = Content;
    }
}
