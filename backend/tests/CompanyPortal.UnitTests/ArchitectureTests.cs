using System.Xml.Linq;

namespace CompanyPortal.UnitTests;

// Reads the project files, so a forbidden reference fails even before any code uses it.
public class ArchitectureTests
{
    [Theory]
    [InlineData("CompanyPortal.Domain", new string[] { })]
    [InlineData("CompanyPortal.Application", new[] { "CompanyPortal.Domain" })]
    [InlineData("CompanyPortal.Infrastructure", new[] { "CompanyPortal.Application" })]
    [InlineData("CompanyPortal.Api", new[] { "CompanyPortal.Application", "CompanyPortal.Infrastructure" })]
    public void Project_References_OnlyAllowedLayers(string project, string[] allowed)
    {
        var projectFile = Path.Combine(FindBackendRoot(), "src", project, $"{project}.csproj");

        var references = XDocument.Load(projectFile)
            .Descendants("ProjectReference")
            .Select(r => r.Attribute("Include")!.Value.Replace('\\', '/'))
            .Select(path => Path.GetFileNameWithoutExtension(path));

        Assert.Equal(allowed.Order(), references.Order());
    }

    private static string FindBackendRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "CompanyPortal.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName
            ?? throw new InvalidOperationException("CompanyPortal.slnx not found above the test output.");
    }
}
