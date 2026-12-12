using MediaCenter.Utilities.Features;
using MediaCenter.Utilities.Tests.GoldenData;

namespace MediaCenter.Utilities.Tests.Features
{
  public sealed class FolderChecksTests : IDisposable
  {
    private const string LINK_NFO = "x http://www.imdb.com/title/tt0061452/ y";

    private readonly DirectoryInfo _root = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "folder-checks-" + Guid.NewGuid().ToString("N")));

    public void Dispose()
    {
      _root.Delete(true);
    }

    [Fact]
    public void VerifyPassesWhenEveryFolderHasALinkAndParses()
    {
      AddMovie("Good.Movie.2001.BluRay.x264-GRP", ("movie.nfo", LINK_NFO));

      Assert.Equal("All folders passed.", FolderChecks.Verify([_root.FullName], Golden.RIP_TYPES));
    }

    [Fact]
    public void VerifyShowsBothListsWhenBothHaveEntries()
    {
      var missing = AddMovie("Missing.Link.2002.BluRay.x264-GRP");
      var failed = AddMovie("No.Year.Here.BluRay.x264-GRP", ("movie.nfo", LINK_NFO));
      var both = AddMovie("No.Rip.Type.2003");

      // NTFS lists folders alphabetically: Missing.Link, No.Rip.Type, No.Year.Here.
      var expected = string.Join(Environment.NewLine,
        "Missing Links:", missing.FullName, both.FullName,
        "",
        "Failed Directories:", both.FullName, failed.FullName);

      Assert.Equal(expected, FolderChecks.Verify([_root.FullName], Golden.RIP_TYPES));
    }

    [Fact]
    public void VerifyReportsAMissingFolderInsteadOfPassing()
    {
      var output = FolderChecks.Verify([Path.Combine(_root.FullName, "does-not-exist")], Golden.RIP_TYPES);

      Assert.Contains("DirectoryNotFoundException", output);
      Assert.DoesNotContain("All folders passed.", output);
    }

    private DirectoryInfo AddMovie(string name, params (string Name, string Content)[] files)
    {
      var directory = _root.CreateSubdirectory(name);

      foreach (var (fileName, content) in files)
      {
        File.WriteAllText(Path.Combine(directory.FullName, fileName), content);
      }

      return directory;
    }
  }
}
