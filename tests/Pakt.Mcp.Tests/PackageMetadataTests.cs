using System.Text.Json;
using System.Xml.Linq;

namespace Pakt.Mcp.Tests;

/// <summary>The NuGet package and its MCP registry description must name the same package and version.</summary>
public class PackageMetadataTests
{
    private static string RepoFile(params string[] parts)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Pakt.slnx")))
        {
            dir = dir.Parent;
        }

        Assert.NotNull(dir);
        return Path.Combine([dir.FullName, .. parts]);
    }

    [Fact]
    public void Server_json_matches_the_project_file()
    {
        var project = XDocument.Load(RepoFile("src", "Pakt.Mcp", "Pakt.Mcp.csproj"));
        string Property(string name) => project.Descendants(name).Single().Value;
        using var server = JsonDocument.Parse(File.ReadAllText(RepoFile("src", "Pakt.Mcp", ".mcp", "server.json")));
        var root = server.RootElement;
        var package = root.GetProperty("packages").EnumerateArray().Single();

        Assert.Equal(Property("Version"), root.GetProperty("version").GetString());
        Assert.Equal(Property("Version"), package.GetProperty("version").GetString());
        Assert.Equal(Property("PackageId"), package.GetProperty("identifier").GetString());
        Assert.Equal("nuget", package.GetProperty("registryType").GetString());
        Assert.Equal(Property("RepositoryUrl"), root.GetProperty("repository").GetProperty("url").GetString());
    }

    [Fact]
    public void Server_reports_the_package_version()
    {
        var project = XDocument.Load(RepoFile("src", "Pakt.Mcp", "Pakt.Mcp.csproj"));

        Assert.Equal(project.Descendants("Version").Single().Value, ServerInfo.Version);
    }
}
