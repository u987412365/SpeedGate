using System.Reflection;
using Xunit;

namespace SpeedGate.Network.Tests;

public class DependencyTests
{
    [Fact]
    public void EngineDoesNotDependOnHostsOrWpf()
    {
        var references = Assembly.Load("SpeedGate.Network").GetReferencedAssemblies();
        Assert.DoesNotContain(references, assembly => assembly.Name is
            "SpeedGate.App" or "SpeedGate.Service" or "PresentationFramework" or "PresentationCore");
    }
}
