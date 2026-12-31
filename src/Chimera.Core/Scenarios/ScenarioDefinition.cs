using Chimera.Core.Tuning;

namespace Chimera.Core.Scenarios;

/// <summary>Type of monster an offspring is, from its best scenario (doc §4 "Simulated fights").</summary>
public enum MonsterCategory
{
    Duelist,
    CrowdController,
    Skirmisher,
    Support,
    Carry,
    Tank,
}

/// <summary>A simulated situation. The subject is always on team 0; allies/enemies are random standard species.</summary>
public sealed class ScenarioDefinition
{
    public string Id { get; init; } = "";
    public string Name { get; init; } = "";
    public string Description { get; init; } = "";
    [Tune("Monster type", TuneCategory.Scenarios, Help = "The type given to a monster that scores best in this scenario.")]
    public MonsterCategory Category { get; init; }
    [Tune("Allies", TuneCategory.Scenarios, Max = 30, NormalMax = 10, Help = "Random base monsters fighting on the tested monster's side.")]
    public int Allies { get; init; }
    [Tune("Enemies", TuneCategory.Scenarios, Min = 1, Max = 50, NormalMax = 16, Help = "Random base monsters fighting against the tested monster.")]
    public int Enemies { get; init; } = 1;
    [Tune("Ally strength", TuneCategory.Scenarios, Min = 0.01, Max = 20, NormalMax = 4, Editor = TuneEditor.Multiplier, Help = "Multiplies the damage and health of allies. Below x1 = weak allies that need help.")]
    public float AllyScale { get; init; } = 1;
    [Tune("Enemy damage", TuneCategory.Scenarios, Min = 0.01, Max = 20, NormalMax = 4, Editor = TuneEditor.Multiplier, Help = "Multiplies the damage enemies deal.")]
    public float EnemyScale { get; init; } = 1;
    [Tune("Enemy health", TuneCategory.Scenarios, Min = 0.01, Max = 50, NormalMax = 4, Editor = TuneEditor.Multiplier, Help = "Multiplies the health of enemies.")]
    public float EnemyHpMult { get; init; } = 1;
    [Tune("Time limit", TuneCategory.Scenarios, Min = 1, Max = 600, NormalMin = 5, NormalMax = 90, Unit = "s", Help = "The fight ends without a winner at this time.")]
    public float Duration { get; init; } = 25;
}

public sealed class ScenarioFileDto
{
    public List<ScenarioDefinition> Scenarios { get; set; } = [];
}
