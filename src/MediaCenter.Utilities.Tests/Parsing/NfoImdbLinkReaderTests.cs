using MediaCenter.Utilities.Parsing;
using MediaCenter.Utilities.Tests.GoldenData;

namespace MediaCenter.Utilities.Tests.Parsing
{
  public class NfoImdbLinkReaderTests
  {
    public static TheoryData<string> CaseNames()
    {
      return new TheoryData<string>(Golden.ReadJson<List<NfoRecord>>("nfo-imdb-links.json").Select(record => record.Name));
    }

    [Theory]
    [MemberData(nameof(CaseNames))]
    public void MatchesMovieViewerCore(string caseName)
    {
      using var culture = Golden.UseRecordingCulture();
      var record = Golden.ReadJson<List<NfoRecord>>("nfo-imdb-links.json").Single(candidate => candidate.Name == caseName);
      var directory = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "nfo-test-" + Guid.NewGuid().ToString("N")));

      try
      {
        foreach (var file in record.Files)
        {
          File.WriteAllText(Path.Combine(directory.FullName, file.Name), file.Content);
        }

        Assert.Equal(record.Link, NfoImdbLinkReader.TryGetImdbLink(directory.GetFiles()));
      }
      finally
      {
        directory.Delete(true);
      }
    }

    private sealed record NfoFile(string Name, string Content);

    private sealed record NfoRecord(string Name, List<NfoFile> Files, string Link);
  }
}
