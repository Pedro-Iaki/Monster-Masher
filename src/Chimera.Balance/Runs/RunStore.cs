namespace Chimera.Balance.Runs;

/// <summary>
/// Run storage (FR-64, D-048): each run is a folder with run, fights, offspring and overrides tables.
/// run.parquet is written last, so a folder without it is an interrupted run and is not listed.
/// </summary>
public sealed class RunStore(string directory)
{
    public string Directory { get; } = directory;

    public string RunDir(string runId) => Path.Combine(Directory, runId);
    public string File(string runId, string table) => Path.Combine(RunDir(runId), table + ".parquet");

    /// <summary>Stores a run and returns its metadata: the id changes if that folder already exists.</summary>
    public RunInfo Write(RunData run)
    {
        var id = run.Info.RunId;
        for (var i = 2; System.IO.Directory.Exists(RunDir(id)); i++) id = $"{run.Info.RunId}-{i}";
        var info = run.Info with { RunId = id };
        ParquetTable.Write(File(id, "fights"), run.Fights);
        ParquetTable.Write(File(id, "offspring"), run.Offspring);
        ParquetTable.Write(File(id, "overrides"), run.Overrides);
        ParquetTable.Write(File(id, "run"), [info]);
        return info;
    }

    /// <summary>All stored runs, newest first. Unreadable ones are reported, not fatal.</summary>
    public List<RunInfo> ListRuns(List<string>? warnings = null)
    {
        var runs = new List<RunInfo>();
        if (!System.IO.Directory.Exists(Directory)) return runs;
        foreach (var dir in System.IO.Directory.GetDirectories(Directory))
        {
            var id = Path.GetFileName(dir);
            if (!System.IO.File.Exists(File(id, "run"))) continue;
            // Parquet.Net reports damaged files with many exception types.
            try { runs.Add(ParquetTable.Read<RunInfo>(File(id, "run")).Single() with { RunId = id }); }
            catch (Exception e) { warnings?.Add($"Could not read run '{id}': {e.Message}"); }
        }
        return runs.OrderByDescending(r => r.CreatedUtc).ToList();
    }

    public RunData Read(RunInfo info)
    {
        var id = info.RunId;
        return new RunData(info,
            ParquetTable.Read<FightRow>(File(id, "fights")),
            System.IO.File.Exists(File(id, "offspring")) ? ParquetTable.Read<OffspringRow>(File(id, "offspring")) : [],
            System.IO.File.Exists(File(id, "overrides")) ? ParquetTable.Read<OverrideRow>(File(id, "overrides")) : LegacyOverrides(File(id, "run")));
    }

    public void Delete(string runId)
    {
        var dir = RunDir(runId);
        if (System.IO.Directory.Exists(dir)) System.IO.Directory.Delete(dir, recursive: true);
    }

    /// <summary>Runs from before the overrides table hold them as text: "sim.steerRate=1; sim.defaultHp=45".</summary>
    private static List<OverrideRow> LegacyOverrides(string runFile) =>
        (ParquetTable.ReadColumns(runFile)[0].GetValueOrDefault("overrides") as string ?? "")
        .Split("; ", StringSplitOptions.RemoveEmptyEntries)
        .Select(o => o.Split('=', 2)).Where(o => o.Length == 2).Select(o => new OverrideRow(o[0], o[1], "")).ToList();
}
