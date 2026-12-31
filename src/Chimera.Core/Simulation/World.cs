using System.Numerics;
using Chimera.Core.Common;
using Chimera.Core.Content;
using Chimera.Core.Simulation.Behaviors;
using Chimera.Core.Simulation.Combat;
using Chimera.Core.Simulation.Entities;
using Chimera.Core.Simulation.Events;
using Chimera.Core.Simulation.Physics;
using Chimera.Core.Traits;

namespace Chimera.Core.Simulation;

/// <summary>
/// A single-room fight. Deterministic per seed, single-threaded, identical for headless and live use
/// (.spec/design/simulation.md §1).
/// </summary>
public sealed class World
{
    private readonly List<Entity> _entities = [];
    private readonly List<Entity> _monsters = [];
    private readonly Queue<SimEvent> _events = new();
    private readonly Dictionary<EventKind, List<TraitRuntime>> _listeners = [];
    private readonly List<TraitRuntime> _traits = [];
    private readonly PhysicsSystem _physics;
    private int _nextEntityId = 1;
    private int _nextTraitId = 1;
    private long _nextEventId = 1;
    private int _eventsThisTick;
    private List<(TraitRuntime trait, TriggerContext ctx)> _deferred = [];
    private List<(TraitRuntime trait, TriggerContext ctx)> _deferredNext = [];

    public World(ContentDatabase content, ulong seed, ISimulationObserver? observer = null)
    {
        Content = content;
        Balance = content.Balance.Sim;
        Rng = new Rng(seed);
        Observer = observer;
        Width = MathUtil.M(Balance.ArenaWidthM);
        Height = MathUtil.M(Balance.ArenaHeightM);
        Damage = new DamageSystem(this);
        _physics = new PhysicsSystem(this);
    }

    public ContentDatabase Content { get; }
    public SimBalance Balance { get; }
    /// <summary>Global modifiers (FB-17).</summary>
    public ModifierBalance Modifiers => Content.Balance.Modifiers;
    public Rng Rng { get; }
    public ISimulationObserver? Observer { get; set; }
    public DamageSystem Damage { get; }
    public float Width { get; }
    public float Height { get; }
    public float Time { get; private set; }
    public int TickCount { get; private set; }
    public float TimeLimit { get; set; } = float.PositiveInfinity;
    public bool Finished { get; private set; }
    /// <summary>Winning team, or null for a draw/timeout with several teams alive.</summary>
    public int? WinnerTeam { get; private set; }

    public IReadOnlyList<Entity> Entities => _entities;
    /// <summary>Every monster ever spawned, dead or alive (stats).</summary>
    public IReadOnlyList<Entity> Monsters => _monsters;
    public int EventsLastTick { get; private set; }

    public long NewEventId() => _nextEventId++;

    /// <summary>False when the entity budget is spent; spawning actions then fizzle (bounded fights).</summary>
    public bool CanSpawn(int count = 1) => _entities.Count + count <= Balance.MaxEntities;

    public int CountOwned(Entity root, EntityKind kind)
    {
        var n = 0;
        foreach (var e in _entities) if (e.Alive && e.Kind == kind && e.Root == root) n++;
        return n;
    }

    // ---------------------------------------------------------------- creation

    public Entity CreateEntity(EntityKind kind, int team, IPlacement placement, Entity? owner = null,
        WeaponPart? part = null, ProjectilePart? projectile = null, SummonPart? summon = null,
        string? name = null, uint? color = null, Monsters.MonsterBlueprint? blueprint = null)
    {
        var e = new Entity(_nextEntityId++, kind, team, placement)
        {
            Owner = owner,
            Weapon = part,
            Projectile = projectile,
            Summon = summon,
            Name = name ?? owner?.Name ?? kind.ToString(),
            Color = color ?? owner?.Color ?? 0xFFFFFF,
            Blueprint = blueprint,
            CombatStats = kind == EntityKind.Monster ? new CombatStats() : null,
        };
        _entities.Add(e);
        if (kind == EntityKind.Monster) _monsters.Add(e);
        return e;
    }

    public TraitRuntime AttachTrait(Entity holder, Trait trait)
    {
        var rt = BehaviorRegistry.CreateRuntime(_nextTraitId++, trait, holder, Content.Balance.Fusion.SummonPayloadPenalty);
        holder.Traits.Add(rt);
        _traits.Add(rt);
        foreach (var kind in rt.ListensTo)
        {
            if (!_listeners.TryGetValue(kind, out var list)) _listeners[kind] = list = [];
            list.Add(rt);
        }
        rt.Attach(this);
        return rt;
    }

    // ---------------------------------------------------------------- events & loop guard

    public void Emit(EventKind kind, Entity a, Entity? b = null, Entity? source = null,
        Vector2 position = default, Vector2 direction = default, float amount = 0) =>
        _events.Enqueue(new SimEvent(NewEventId(), kind, a, b, source, position, direction, amount));

    /// <summary>Runs an action through the loop guard (doc §7 "Infinite loops", FR-34).</summary>
    public void ExecuteAction(TraitRuntime trait, TriggerContext ctx)
    {
        var root = trait.Owner;
        if (root.ActionsThisTick >= Balance.MaxActionsPerOwnerPerTick)
        {
            if (!root.LoopingThisTick) Observer?.OnLoopSuppressed(root);
            root.LoopingThisTick = true;
            root.CombatStats!.SuppressedActions++;
            // Carry the overflow into the next tick (bounded) so a true infinite chain keeps overflowing
            // tick after tick and is detected as "still looping", while finite bursts simply finish later.
            if (root.DeferredThisTick++ < Balance.MaxActionsPerOwnerPerTick) _deferredNext.Add((trait, ctx));
            return;
        }
        root.ActionsThisTick++;
        root.CombatStats!.Activations++;
        trait.Activations++;
        trait.Action.Execute(this, ctx);
        Observer?.OnAction(trait, ctx);
    }

    private void ProcessEvents()
    {
        while (_events.Count > 0)
        {
            if (_eventsThisTick >= Balance.MaxEventsPerTick)
            {
                // Global hard stop: everyone still producing events this tick is considered looping.
                while (_events.Count > 0)
                {
                    var dropped = _events.Dequeue();
                    // Mark the producer: damage/kill events are produced by the attacker (B), others by A's owner.
                    var root = dropped.Kind is EventKind.Damaged or EventKind.Killed ? (dropped.B ?? dropped.A).Root : dropped.A.Root;
                    if (root.CombatStats is not null) root.LoopingThisTick = true;
                }
                break;
            }
            var e = _events.Dequeue();
            _eventsThisTick++;
            if (!_listeners.TryGetValue(e.Kind, out var list)) continue;
            for (var i = 0; i < list.Count; i++) list[i].OnEvent(this, e);
        }
    }

    // ---------------------------------------------------------------- step

    public void Step()
    {
        if (Finished) return;
        var dt = Balance.Dt;
        TickCount++;
        Time += dt;
        _eventsThisTick = 0;
        foreach (var m in _monsters) { m.ActionsThisTick = 0; m.LoopingThisTick = false; m.DeferredThisTick = 0; }

        RunDeferredActions();
        UpdateLifetimes(dt);
        _physics.Integrate(dt);
        _physics.Collide(dt);
        ProcessEvents();

        var count = _traits.Count;
        for (var i = 0; i < count; i++) _traits[i].Tick(this, dt);
        ProcessEvents();

        count = _entities.Count;
        for (var i = 0; i < count; i++)
        {
            var e = _entities[i];
            if (!e.Alive) continue;
            Damage.TickStatuses(e, dt);
            e.Status.Tick(dt);
            if (e.ContactCooldowns.Count > 0)
                foreach (var key in e.ContactCooldowns.Keys.ToList())
                    if ((e.ContactCooldowns[key] -= dt) <= 0) e.ContactCooldowns.Remove(key);
        }
        ProcessEvents();

        EventsLastTick = _eventsThisTick;
        Cleanup();
        UpdateLoopStats(dt);
        CheckEnd();
    }

    public void Run(float seconds)
    {
        var ticks = (int)MathF.Ceiling(seconds / Balance.Dt);
        for (var i = 0; i < ticks && !Finished; i++) Step();
    }

    private void RunDeferredActions()
    {
        if (_deferredNext.Count == 0) return;
        (_deferred, _deferredNext) = (_deferredNext, _deferred);
        foreach (var (trait, ctx) in _deferred)
            if (trait.Holder.Alive) ExecuteAction(trait, ctx);
        _deferred.Clear();
        ProcessEvents();
    }

    private void UpdateLifetimes(float dt)
    {
        var count = _entities.Count;
        for (var i = 0; i < count; i++)
        {
            var e = _entities[i];
            if (!e.Alive) continue;
            e.Age += dt;
            if (e.Projectile is { } p)
            {
                if (p.Fuse > 0)
                {
                    p.Fuse -= dt;
                    if (p.Fuse <= 0) LandHazard(e, p);
                    continue;
                }
                if (e.Age >= p.Lifetime)
                {
                    if (p.SpawnedBy is not null) Emit(EventKind.ProjectileExpired, e, position: e.Body.Position, direction: e.Body.Velocity);
                    e.Alive = false;
                }
            }
            else if (e.Summon is { } s && e.Age >= s.Lifetime)
            {
                Kill(e, null);
            }
        }
    }

    private void LandHazard(Entity pebble, ProjectilePart p)
    {
        foreach (var target in EnemiesInRadius(pebble.Team, pebble.Body.Position, p.AreaRadius))
        {
            var dealt = Damage.Apply(pebble, target, p.DirectDamage, DamageKind.Ranged);
            if (dealt > 0 && target.Alive) ApplyHazardRiders(target, pebble, p);
        }
        Observer?.OnArea(pebble.Body.Position, p.AreaRadius, AreaKind.Pebble, pebble.Team);
        pebble.Alive = false;
    }

    internal void ApplyHazardRiders(Entity target, Entity hazard, ProjectilePart p) =>
        Behaviors.Actions.StatusEffects.Riders(this, target, hazard.Root, p.DirectBurnDps, p.DirectSlowPct);

    /// <summary>Kills an entity (HP reached 0, lifetime ended, or summon limit) and queues the Killed event.</summary>
    public void Kill(Entity e, Entity? killer)
    {
        if (!e.Alive) return;
        e.Alive = false;
        if (e.Health is not null) e.Health.Current = 0;
        if (e.CombatStats is { } cs) cs.Died = true;
        var killerRoot = killer?.Root;
        if (killerRoot is not null && killerRoot.IsEnemyOf(e) && e.Kind == EntityKind.Monster && killerRoot.CombatStats is { } ks) ks.Kills++;
        if (killer is not null) Emit(EventKind.Killed, e, killerRoot, killer, e.Body.Position);
        Observer?.OnDeath(e);
    }

    private void Cleanup()
    {
        for (var i = _entities.Count - 1; i >= 0; i--)
        {
            var e = _entities[i];
            if (e.Alive) continue;
            foreach (var t in e.Traits)
            {
                t.Detach(this);
                _traits.Remove(t);
                foreach (var list in _listeners.Values) list.Remove(t);
            }
            e.Traits.Clear();
            _entities.RemoveAt(i);
        }
    }

    private void UpdateLoopStats(float dt)
    {
        foreach (var m in _monsters)
        {
            var s = m.CombatStats!;
            if (m.Alive) s.TimeAlive += dt;
            if (m.LoopingThisTick)
            {
                s.LoopTicks++;
                s.ConsecutiveLoopTicks++;
                s.MaxConsecutiveLoopTicks = Math.Max(s.MaxConsecutiveLoopTicks, s.ConsecutiveLoopTicks);
            }
            else s.ConsecutiveLoopTicks = 0;
        }
    }

    private void CheckEnd()
    {
        var teams = _monsters.Where(m => m.Alive).Select(m => m.Team).Distinct().ToList();
        var initialTeams = _monsters.Select(m => m.Team).Distinct().Count();
        if (initialTeams >= 2 && teams.Count <= 1)
        {
            Finished = true;
            WinnerTeam = teams.Count == 1 ? teams[0] : null;
        }
        else if (Time >= TimeLimit)
        {
            Finished = true;
            WinnerTeam = null;
        }
    }

    // ---------------------------------------------------------------- queries

    /// <summary>Alive enemy bodies (monsters and summons) of <paramref name="from"/> within range of its edge.</summary>
    public Entity? NearestEnemy(Entity from, float maxRange) => NearestEnemyTo(from.Team, from.Body.Position, maxRange + from.Body.Radius);

    public Entity? NearestEnemyTo(int team, Vector2 position, float maxRange)
    {
        Entity? best = null;
        var bestD = float.MaxValue;
        foreach (var e in _entities)
        {
            if (!e.Alive || !e.IsBody || e.Team == team) continue;
            var d = Vector2.Distance(e.Body.Position, position) - e.Body.Radius;
            if (d <= maxRange && d < bestD) { bestD = d; best = e; }
        }
        return best;
    }

    public IEnumerable<Entity> EnemiesInRadius(int team, Vector2 position, float radius)
    {
        // Materialised so callers may damage/kill while iterating.
        var list = new List<Entity>();
        foreach (var e in _entities)
            if (e.Alive && e.IsBody && e.Team != team && Vector2.Distance(e.Body.Position, position) <= radius + e.Body.Radius)
                list.Add(e);
        return list;
    }

    public IEnumerable<Entity> AlliesInRadius(int team, Vector2 position, float radius)
    {
        var list = new List<Entity>();
        foreach (var e in _entities)
            if (e.Alive && e.IsBody && e.Team == team && Vector2.Distance(e.Body.Position, position) <= radius + e.Body.Radius)
                list.Add(e);
        return list;
    }

    public Vector2 ClampToArena(Vector2 p, float margin) =>
        new(Math.Clamp(p.X, margin, Width - margin), Math.Clamp(p.Y, margin, Height - margin));

    /// <summary>Cheap order-sensitive fingerprint of the world, for determinism tests.</summary>
    public long StateHash()
    {
        long h = TickCount;
        foreach (var e in _entities)
        {
            h = h * 31 + e.Id;
            h = h * 31 + (long)(e.Body.Position.X * 100);
            h = h * 31 + (long)(e.Body.Position.Y * 100);
            h = h * 31 + (long)((e.Health?.Current ?? 0) * 100);
        }
        return h;
    }
}
