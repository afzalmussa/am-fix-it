using System.Xml.Linq;
using AMFixIt.Tests.Support;

namespace AMFixIt.Tests.Repository;

public class RepositoryFileTests
{
    private static readonly XNamespace V3 = "urn:schemas-microsoft-com:asm.v3";

    [Fact]
    public void The_app_opens_without_asking_for_administrator_rights()
    {
        // Running as administrator can mean running as a different account, which would see the wrong person's settings.
        var manifest = XDocument.Parse(RepoFiles.Read("src", "AMFixIt", "app.manifest"));
        var level = manifest.Descendants(V3 + "requestedExecutionLevel").Single().Attribute("level")?.Value;

        Assert.Equal("asInvoker", level);
    }

    [Fact]
    public void Core_has_no_Windows_only_code_so_it_tests_on_any_PC()
    {
        var project = XDocument.Parse(RepoFiles.Read("src", "AMFixIt.Core", "AMFixIt.Core.csproj"));

        Assert.Equal("net10.0", project.Descendants("TargetFramework").Single().Value);
    }

    [Fact]
    public void The_build_workflow_tests_Core_on_Linux_and_builds_the_app_on_Windows()
    {
        var workflow = RepoFiles.Read(".github", "workflows", "build.yml");

        Assert.Contains("runs-on: ubuntu-latest", workflow);
        Assert.Contains("runs-on: windows-latest", workflow);
        Assert.Contains("dotnet publish src/AMFixIt", workflow);
    }

    [Fact]
    public void A_release_has_the_file_the_download_link_asks_for()
    {
        var workflow = RepoFiles.Read(".github", "workflows", "release.yml");

        Assert.Contains("https://github.com/afzalmussa/am-fix-it/releases/latest/download/AMFixIt.exe", RepoFiles.Read("README.md"));
        Assert.Contains("'publish/AMFixIt.exe', 'publish/AMFixIt.exe.sha256'", workflow);
        Assert.Contains("- \"v*\"", workflow);
    }

    [Fact]
    public void Every_fix_in_the_list_has_a_break_it_on_purpose_check()
    {
        // The real-PC checks are how fixes get tried on hardware the build server doesn't have.
        var testing = RepoFiles.Read("TESTING.md");

        foreach (var kind in Enum.GetValues<AMFixIt.Core.Fixing.FixKind>())
        {
            Assert.Contains($"`{kind}`", testing);
        }
    }

    [Fact]
    public void Every_picture_in_the_README_is_in_the_repository()
    {
        foreach (System.Text.RegularExpressions.Match picture in System.Text.RegularExpressions.Regex.Matches(RepoFiles.Read("README.md"), @"!\[[^\]]*\]\(([^)]+)\)"))
        {
            Assert.True(File.Exists(Path.Combine([RepoFiles.Root, .. picture.Groups[1].Value.Split('/')])), picture.Value);
        }
    }
}
