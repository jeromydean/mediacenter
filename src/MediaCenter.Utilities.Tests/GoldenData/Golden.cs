using System.Globalization;
using System.IO.Compression;
using System.Text.Json;

namespace MediaCenter.Utilities.Tests.GoldenData
{
  internal static class Golden
  {
    public static readonly IReadOnlyList<string> RIP_TYPES = ["DSR", "PDTV", "HDTV", "WEBRip", "DVDRip", "BDRip", "LDRip", "VHSRip", "HDDVD", "BluRay"];

    private static readonly JsonSerializerOptions JSON_OPTIONS = new() { PropertyNameCaseInsensitive = true };

    public static string PathOf(string fileName)
    {
      return Path.Combine(AppContext.BaseDirectory, "GoldenData", fileName);
    }

    public static IEnumerable<T> ReadGzipJsonLines<T>(string fileName)
    {
      using var file = File.OpenRead(PathOf(fileName));
      using var gzip = new GZipStream(file, CompressionMode.Decompress);
      using var reader = new StreamReader(gzip);

      while (reader.ReadLine() is { } line)
      {
        yield return JsonSerializer.Deserialize<T>(line, JSON_OPTIONS)!;
      }
    }

    public static T ReadJson<T>(string fileName)
    {
      return JsonSerializer.Deserialize<T>(File.ReadAllText(PathOf(fileName)), JSON_OPTIONS)!;
    }

    /// <summary>
    /// The golden data was recorded under en-US; MovieViewerCore's parsing used culture-sensitive string and number calls.
    /// </summary>
    public static IDisposable UseRecordingCulture()
    {
      var previous = CultureInfo.CurrentCulture;
      CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");

      return new CultureScope(previous);
    }

    private sealed class CultureScope(CultureInfo previous) : IDisposable
    {
      public void Dispose()
      {
        CultureInfo.CurrentCulture = previous;
      }
    }
  }
}
