using Chimera.Core.Content;

namespace Chimera.Core.Tests;

public class ArchitectureTests
{
    [Fact] // AC-9
    public void CoreReferencesNothingButTheRuntime() =>
        Assert.All(typeof(ContentDatabase).Assembly.GetReferencedAssemblies(), a => Assert.StartsWith("System", a.Name));
}
