using System.Collections;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using Chimera.Balance.Reports;
using Chimera.Core.Common;
using Chimera.Core.Content;
using Chimera.Core.Genomes;
using Chimera.Core.Tuning;

namespace Chimera.Balance.Tuning;

/// <summary>
/// Every tunable value of the game (FR-67): balance.json, genomes, species, scenarios and [TuneGroup] classes.
/// Built once from the content on disk; profiles are applied on top with <see cref="TuneOverrides"/>.
/// </summary>
public sealed class TuneCatalog
{
    internal const string BalanceRoot = "balance", GenomesRoot = "genomes", SpeciesRoot = "species", ScenariosRoot = "scenarios", CodeRoot = "code";

    private readonly List<TuneParameter> _parameters = [];
    private readonly Dictionary<string, TuneParameter> _byPath = new(StringComparer.Ordinal);

    public TuneCatalog(ContentSource source)
    {
        Source = source;
        Base = ContentLoader.Build(source);
        Groups = GroupTypes().ToDictionary(t => t.GetCustomAttribute<TuneGroupAttribute>()!.Id, t => t);
        Root = new JsonObject
        {
            [BalanceRoot] = ToNode(source.Balance),
            [GenomesRoot] = ToNode(source.Genomes.Genomes),
            [SpeciesRoot] = ToNode(source.Species.Species),
            [ScenariosRoot] = ToNode(source.Scenarios.Scenarios),
            [CodeRoot] = new JsonObject(Groups.Select(g => KeyValuePair.Create(g.Key, ToNode(Activator.CreateInstance(g.Value)!)))),
        };
        var simulated = Root.DeepClone().AsObject();
        simulated[CodeRoot]!.AsObject().Remove(ReportTargets.GroupId); // targets judge results, they do not change them
        Fingerprint = StableHash.Of(simulated.ToJsonString()).ToString("x16");

        AddBalance(source.Balance);
        AddCode();
        AddGenomes(source.Genomes.Genomes);
        AddSpecies(source.Species.Species);
        AddScenarios(source);
        foreach (var p in _parameters)
            if (!_byPath.TryAdd(p.Path, p)) throw new InvalidOperationException($"Two tunable values share the path '{p.Path}'");
    }

    public static TuneCatalog LoadDefault() => new(ContentLoader.ReadSource(ContentLoader.LocateContentDirectory()));

    /// <summary>Content as read from disk, and the same content linked: what the Default profile uses.</summary>
    public ContentSource Source { get; }
    public ContentDatabase Base { get; }
    /// <summary>Identifies the default values: two runs are only comparable when it matches.</summary>
    public string Fingerprint { get; }

    public IReadOnlyList<TuneParameter> Parameters => _parameters;
    public TuneParameter? Find(string path) => _byPath.GetValueOrDefault(path);
    public TuneParameter this[string path] => Find(path) ?? throw new KeyNotFoundException($"Unknown tunable value '{path}'");

    internal JsonObject Root { get; }
    internal IReadOnlyDictionary<string, Type> Groups { get; }

    /// <summary>[TuneGroup] classes of the game and of the balance tools.</summary>
    public static IEnumerable<Type> GroupTypes() => new[] { typeof(TuneAttribute).Assembly, typeof(TuneCatalog).Assembly }
        .SelectMany(a => a.GetTypes()).Where(t => t.IsDefined(typeof(TuneGroupAttribute))).OrderBy(t => t.Name, StringComparer.Ordinal);

    // ------------------------------------------------------------------ sources

    private void AddBalance(BalanceConfig balance)
    {
        foreach (var section in typeof(BalanceConfig).GetProperties())
        {
            var key = Key(section);
            Walk(section.GetValue(balance)!, new Place(key, [BalanceRoot, key], TuneSource.Balance, "balance.json"));
        }
    }

    private void AddCode()
    {
        foreach (var (id, type) in Groups)
            Walk(Activator.CreateInstance(type)!, new Place($"{CodeRoot}.{id}", [CodeRoot, id], TuneSource.Code, null));
    }

    private void AddGenomes(IReadOnlyList<GenomeDto> genomes)
    {
        for (var i = 0; i < genomes.Count; i++)
        {
            var g = genomes[i];
            var d = Base.Genomes[g.Id];
            var place = new Place($"{GenomesRoot}.{g.Id}", [GenomesRoot, i], TuneSource.Content, "genomes.json")
            {
                Item = d.Name, ItemHelp = d.Description,
            };
            // Value-like fields use the genome's own unit; the rest (cost, params) describe themselves.
            Walk(g, place, (p, name) => name is "baseValue" or "min" or "max" ? WithGenomeUnit(p, d) : p);
            foreach (var key in typeof(GenomeDto).GetProperty(nameof(GenomeDto.Params))!.GetCustomAttributes<TuneKeyAttribute>())
                if (g.Params is not null && g.Params.TryGetValue(key.Key, out var v) && v.ValueKind == JsonValueKind.Number)
                    Add(key, v.GetDouble(), place with { Path = $"{place.Path}.params", Pointer = [.. place.Pointer, "params"] }, key.Key);
        }
    }

    private void AddSpecies(IReadOnlyList<SpeciesDto> species)
    {
        for (var i = 0; i < species.Count; i++)
        {
            var s = species[i];
            var place = new Place($"{SpeciesRoot}.{s.Id}", [SpeciesRoot, i], TuneSource.Content, "species.json") { Item = s.Name, ItemHelp = s.Description ?? "" };
            AddRefs(s.Physicals, place, "physicals", "Body");
            AddRefs(s.Passives, place, "passives", "Passives");
            var seen = new Dictionary<string, int>();
            for (var t = 0; t < (s.Traits?.Count ?? 0); t++)
            {
                var trait = s.Traits![t];
                // Traits are addressed by what they are, not by position: reordering the file keeps overrides valid.
                var key = Unique(seen, $"{trait.Trigger.Id}>{trait.Action.Id}");
                var heading = $"{Base.Genomes[trait.Trigger.Id].Name} → {Base.Genomes[trait.Action.Id].Name}";
                var tp = place with { Path = $"{place.Path}.traits.{key}", Pointer = [.. place.Pointer, "traits", t] };
                AddRefs(trait.PreTriggers, tp, "preTriggers", heading);
                AddRef(trait.Trigger, tp with { Pointer = [.. tp.Pointer, "trigger"] }, "trigger", heading);
                AddRef(trait.Action, tp with { Pointer = [.. tp.Pointer, "action"] }, "action", heading);
                AddRefs(trait.Modifiers, tp, "modifiers", heading);
            }
        }
    }

    private void AddRefs(List<GenomeRefDto>? refs, Place place, string list, string heading)
    {
        var seen = new Dictionary<string, int>();
        for (var i = 0; i < (refs?.Count ?? 0); i++)
            AddRef(refs![i], place with { Pointer = [.. place.Pointer, list, i] }, $"{list}.{Unique(seen, refs[i].Id)}", heading);
    }

    /// <summary>A species' own value for a genome. Name, unit and limits come from the genome.</summary>
    private void AddRef(GenomeRefDto r, Place place, string suffix, string heading)
    {
        if (r.Value is not { } value) return;
        var d = Base.Genomes[r.Id];
        var attribute = new TuneAttribute(d.Name, TuneCategory.Species, "species.json", 0) { Max = d.Clamp(double.MaxValue), Min = d.Min };
        Add(attribute, value, place, "value", p => WithGenomeUnit(p, d) with
        {
            Path = $"{place.Path}.{suffix}",
            Section = heading,
            Help = d.Description.Length == 0 ? $"Strength of {d.Name} on this monster."
                : d.Description.Contains('X') ? $"The X in \"{d.Description}\"" : d.Description,
        });
    }

    private void AddScenarios(ContentSource source)
    {
        var scenarios = source.Scenarios.Scenarios;
        for (var i = 0; i < scenarios.Count; i++)
            Walk(scenarios[i], new Place($"{ScenariosRoot}.{scenarios[i].Id}", [ScenariosRoot, i], TuneSource.Content, "scenarios.json")
            {
                Item = scenarios[i].Name, ItemHelp = scenarios[i].Description,
            });
    }

    // ------------------------------------------------------------------ walking

    private sealed record Place(string Path, object[] Pointer, TuneSource Source, string? Location)
    {
        public string Item { get; init; } = "";
        public string ItemHelp { get; init; } = "";
        public (string path, string name, string help, string row, bool advanced)? Table { get; init; }
    }

    private void Walk(object owner, Place place, Func<TuneParameter, string, TuneParameter>? adjust = null)
    {
        foreach (var property in owner.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            var tune = property.GetCustomAttributes<TuneAttribute>().FirstOrDefault(a => a is not TuneKeyAttribute);
            if (tune is null || tune.Locked || property.GetValue(owner) is not { } value) continue;
            var key = Key(property);
            var path = $"{place.Path}.{key}";
            object[] pointer = [.. place.Pointer, key];
            Place Row(object step, string row) =>
                place with { Path = $"{path}.{step}", Pointer = [.. pointer, step], Table = (path, tune.Name, tune.Help, row, tune.Advanced) };
            switch (value)
            {
                case IDictionary dictionary:
                    foreach (DictionaryEntry e in dictionary)
                        AddRow(tune, e.Value!, Row(e.Key, TuneParameter.Humanize((string)e.Key)));
                    break;
                case IList list:
                    for (var i = 0; i < list.Count; i++) AddRow(tune, list[i]!, Row(i, $"Level {i + 1}"));
                    break;
                default:
                    Add(tune, value, place, key, adjust is null ? null : p => adjust(p, key));
                    break;
            }
        }
    }

    private void AddRow(TuneAttribute table, object value, Place row)
    {
        if (value.GetType().IsPrimitive) Add(table, value, row, null);
        else Walk(value, row);
    }

    /// <param name="key">Last path segment, or null when the place already points at the value (table cells).</param>
    private void Add(TuneAttribute tune, object value, Place place, string? key, Func<TuneParameter, TuneParameter>? adjust = null)
    {
        var (kind, start) = value switch
        {
            int i => (TuneKind.Integer, TuneValue.Of(i)),
            float f => (TuneKind.Number, TuneValue.Of(Math.Round(f, 6))),
            double d => (TuneKind.Number, TuneValue.Of(d)),
            bool b => (TuneKind.Toggle, TuneValue.Of(b)),
            Enum e => (TuneKind.Choice, TuneValue.Of(e.ToString())),
            _ => throw new InvalidOperationException($"[Tune] on '{place.Path}.{key}' does not support {value.GetType().Name}"),
        };
        var p = new TuneParameter
        {
            Path = key is null ? place.Path : $"{place.Path}.{key}",
            Pointer = key is null ? place.Pointer : [.. place.Pointer, key],
            Name = tune.Name,
            Help = tune.Help,
            Category = tune.Category,
            Source = place.Source,
            Location = place.Location ?? tune.Location,
            Kind = kind,
            Editor = tune.Editor,
            Default = start,
            Min = tune.Min,
            Max = tune.Max,
            NormalMin = tune.NormalMin,
            NormalMax = tune.NormalMax,
            Step = tune.Step,
            Unit = tune.Unit,
            DisplayScale = tune.DisplayScale,
            Advanced = tune.Advanced || place.Table?.advanced == true,
            Options = value is Enum ? Enum.GetNames(value.GetType()) : [],
            Item = place.Item,
            Band = tune.Band is null ? null : $"{place.Path}#{tune.Band}",
            Part = tune.Part,
            Table = place.Table?.path,
            TableName = place.Table?.name ?? "",
            TableHelp = place.Table?.help ?? "",
            Row = place.Table?.row ?? "",
            Column = place.Table is null || key is null ? "" : tune.Name,
        };
        _parameters.Add(Complete(adjust is null ? p : adjust(p)));
    }

    /// <summary>Fills in what the attribute left open: slider span, step and editor.</summary>
    private static TuneParameter Complete(TuneParameter p)
    {
        if (!p.IsNumeric) return p with { Editor = p.Kind == TuneKind.Toggle ? TuneEditor.Toggle : TuneEditor.Choice };
        var min = double.IsNaN(p.NormalMin) ? p.Min : p.NormalMin;
        // Content values vary too much for one span: three times the default covers normal tuning.
        var max = !double.IsNaN(p.NormalMax) ? p.NormalMax
            : p.Source == TuneSource.Content && p.Default.Number > 0 && p.Max > p.Default.Number * 3 ? p.Default.Number * 3 : p.Max;
        var step = p.Kind == TuneKind.Integer ? 1
            : p.Step > 0 ? p.Step
            : Math.Pow(10, Math.Floor(Math.Log10(Math.Max((max - min) * p.DisplayScale, 1e-6))) - 2) / p.DisplayScale;
        var editor = p.Editor != TuneEditor.Auto ? p.Editor
            : TuneEditor.Slider;
        return p with { NormalMin = min, NormalMax = max, Step = step, Editor = editor };
    }

    private static TuneParameter WithGenomeUnit(TuneParameter p, GenomeDefinition d) => d.Scale switch
    {
        ValueScale.Percent => p with { Unit = "%", Max = d.IsChance ? 100 : p.Max },
        ValueScale.Seconds => p with { Unit = "s" },
        ValueScale.Intensity => p with { Editor = TuneEditor.Multiplier },
        _ => p,
    };

    private static string Unique(Dictionary<string, int> seen, string key) =>
        (seen[key] = seen.GetValueOrDefault(key) + 1) is var n && n > 1 ? $"{key}#{n}" : key;

    private static string Key(PropertyInfo p) => JsonNamingPolicy.CamelCase.ConvertName(p.Name);
    private static JsonNode? ToNode(object value) => JsonSerializer.SerializeToNode(value, value.GetType(), ContentLoader.JsonOptions);
}
