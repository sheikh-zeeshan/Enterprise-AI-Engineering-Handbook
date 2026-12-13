using System.Xml.Linq;
using Xunit;

namespace AlphaCarDetailing.Booking.ArchitectureTests;

public class LayerDependencyTests
{
    [Theory]
    [InlineData("Domain", "")]
    [InlineData("Application", "Domain")]
    [InlineData("Infrastructure", "Application Domain")]
    [InlineData("Api", "Application Infrastructure")]
    public void Booking_project_references_follow_the_layer_rules(string layer, string allowedLayers)
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (root != null && !File.Exists(Path.Combine(root.FullName, "AlphaCarDetailing.sln")))
        {
            root = root.Parent;
        }

        Assert.NotNull(root);
        var services = Path.Combine(root.FullName, "src", "Services", "Booking");
        string ProjectPath(string name) => Path.Combine(services,
            $"AlphaCarDetailing.Booking.{name}", $"AlphaCarDetailing.Booking.{name}.csproj");
        var path = ProjectPath(layer);
        var project = XDocument.Load(path);
        var allowed = allowedLayers.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(ProjectPath);
        foreach (var reference in project.Descendants("ProjectReference"))
        {
            var include = (string?)reference.Attribute("Include");
            Assert.False(string.IsNullOrWhiteSpace(include));
            Assert.Contains(Path.GetFullPath(include!, Path.GetDirectoryName(path)!), allowed);
        }
    }
}
