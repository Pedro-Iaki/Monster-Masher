namespace Chimera.Core.Content;

/// <summary>Thrown at load time with every content problem found (fail fast, readable).</summary>
public sealed class ContentException(IReadOnlyList<string> problems)
    : Exception("Content is invalid:\n - " + string.Join("\n - ", problems))
{
    public IReadOnlyList<string> Problems { get; } = problems;
}
