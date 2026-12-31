using Chimera.Core.Monsters;
using Chimera.Core.Simulation.Behaviors;
using Chimera.Core.Simulation.Behaviors.Bounce;
using Chimera.Core.Simulation.Combat;

namespace Chimera.Core.Simulation.Entities;

/// <summary>
/// The single runtime entity type (doc §7 "One system for bodies"). Composed of parts; which parts are
/// present defines what it is. Weapons, projectiles and summons remember their owner.
/// </summary>
public sealed class Entity
{
    public Entity(int id, EntityKind kind, int team, IPlacement placement)
    {
        Id = id;
        Kind = kind;
        Team = team;
        Placement = placement;
    }

    public int Id { get; }
    public EntityKind Kind { get; }
    public int Team { get; }
    public Entity? Owner { get; init; }

    /// <summary>The monster ultimately responsible for this entity (stats attribution, loop guard).</summary>
    public Entity Root => Owner?.Root ?? this;

    public string Name { get; init; } = "";
    public uint Color { get; init; } = 0xFFFFFF;
    public MonsterBlueprint? Blueprint { get; init; }

    public Body Body { get; } = new();
    public IPlacement Placement { get; set; }
    public Health? Health { get; set; }
    public StatBlock Stats { get; set; } = new();
    public StatusSet Status { get; } = new();
    public BounceBehavior Bounce { get; set; } = ElasticBounce.Instance;
    public List<TraitRuntime> Traits { get; } = [];

    public WeaponPart? Weapon { get; init; }
    public ProjectilePart? Projectile { get; init; }
    public SummonPart? Summon { get; init; }

    /// <summary>Only set on monsters (roots).</summary>
    public CombatStats? CombatStats { get; init; }

    public bool Alive { get; set; } = true;
    public float Age { get; set; }

    /// <summary>Per-pair body contact damage cooldowns (other entity id -> seconds left).</summary>
    public Dictionary<int, float> ContactCooldowns { get; } = [];

    // Loop guard bookkeeping (roots only).
    public int ActionsThisTick;
    public bool LoopingThisTick;
    public int DeferredThisTick;

    public bool IsBody => Kind is EntityKind.Monster or EntityKind.Summon;
    public bool IsEnemyOf(Entity other) => Team != other.Team;

    /// <summary>Current desired speed after statuses (ball-battle constant speed).</summary>
    public float TargetSpeed
    {
        get
        {
            if (Status.StunTime > 0) return 0;
            if (Status.Dashing) return Status.DashSpeed;
            var s = Stats.Speed * (1 - Math.Clamp(Status.SlowPct / 100f, 0, 0.9f)) * (1 + Status.HastePct / 100f);
            return s;
        }
    }

    public override string ToString() => $"{Kind}#{Id}({Name})";
}
