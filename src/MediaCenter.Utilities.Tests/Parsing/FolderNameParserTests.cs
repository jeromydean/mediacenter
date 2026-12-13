using MediaCenter.Utilities.Parsing;
using MediaCenter.Utilities.Tests.GoldenData;

namespace MediaCenter.Utilities.Tests.Parsing
{
  public class FolderNameParserTests
  {
    private const int MAX_REPORTED_MISMATCHES = 20;

    [Fact]
    public void MatchesMovieViewerCoreForEveryRecordedFolderName()
    {
      using var culture = Golden.UseRecordingCulture();
      var records = Golden.ReadGzipJsonLines<FolderRecord>("folder-parsing.jsonl.gz").ToList();
      var mismatches = new List<string>();

      foreach (var record in records)
      {
        var actual = Describe(() =>
        {
          var info = FolderNameParser.Parse(record.Name, record.TryToParseYear, Golden.RIP_TYPES);

          return $"{info.UniqueTitle}|{info.Year}|{(long)info.VideoType}|{(long)info.VideoCodec}";
        });

        var expected = record.ErrorType == null
          ? $"{record.UniqueTitle}|{record.Year}|{record.VideoType}|{record.VideoCodec}"
          : $"{record.ErrorType}: {record.ErrorMessage}";

        if (actual != expected)
        {
          mismatches.Add($"'{record.Name}' (year {record.TryToParseYear}): expected [{expected}] got [{actual}]");
        }
      }

      Assert.True(records.Count > 28000, $"Golden data looks truncated: {records.Count} records.");
      Assert.True(mismatches.Count == 0, $"{mismatches.Count} of {records.Count} differ:{Environment.NewLine}{string.Join(Environment.NewLine, mismatches.Take(MAX_REPORTED_MISMATCHES))}");
    }

    [Fact]
    public void RecordsIncludeMovieViewerCoreFailures()
    {
      var records = Golden.ReadGzipJsonLines<FolderRecord>("folder-parsing.jsonl.gz").ToList();

      Assert.Contains(records, record => record.ErrorType == "System.Exception" && record.ErrorMessage!.StartsWith("Failed to parse year for "));
      Assert.Contains(records, record => record.ErrorType == "System.ArgumentOutOfRangeException");
    }

    private static string Describe(Func<string> parse)
    {
      try
      {
        return parse();
      }
      catch (Exception error)
      {
        return $"{error.GetType().FullName}: {error.Message}";
      }
    }

    private sealed record FolderRecord(string Name, bool TryToParseYear, string? UniqueTitle, long? Year, long? VideoType, long? VideoCodec, string? ErrorType, string? ErrorMessage);
  }
}
