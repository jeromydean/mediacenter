using System.Globalization;
using System.IO.Compression;
using System.Net.Http;

namespace MediaCenter.Common.Imdb
{
  public sealed record ImdbDatasetRating(decimal Rating, long Votes);

  public sealed record ImdbDatasetCrew(IReadOnlyList<string> Directors, IReadOnlyList<string> Writers);

  /// <summary>
  /// What a datasets run needs: ratings by title ID, and director/writer names for the titles that were missing them.
  /// </summary>
  public sealed class ImdbDatasetData
  {
    public IReadOnlyDictionary<string, ImdbDatasetRating> Ratings { get; init; } = new Dictionary<string, ImdbDatasetRating>();
    public IReadOnlyDictionary<string, ImdbDatasetCrew> Crew { get; init; } = new Dictionary<string, ImdbDatasetCrew>();
  }

  /// <summary>
  /// IMDb's daily data files (https://datasets.imdbws.com/, personal and non-commercial use): downloaded into a cache folder and
  /// reused for a day (updater decision D5), then read once each, keeping only the rows the run needs (D3).
  /// </summary>
  public static class ImdbDatasets
  {
    public const string RATINGS_FILE = "title.ratings.tsv.gz";
    public const string CREW_FILE = "title.crew.tsv.gz";
    public const string NAMES_FILE = "name.basics.tsv.gz";

    private const string BASE_URL = "https://datasets.imdbws.com/";
    private const string MISSING = "\\N";
    private const int CACHE_HOURS = 24;
    private const int BUFFER_SIZE = 81920;

    private static readonly HttpClient CLIENT = new() { Timeout = Timeout.InfiniteTimeSpan };

    /// <summary>
    /// Downloads every file the run needs (unless cached), then reads them. Crew and name files are only used when some title is
    /// missing directors or writers.
    /// </summary>
    public static async Task<ImdbDatasetData> LoadAsync(string cacheFolder, IReadOnlyCollection<string> titleIds, IReadOnlyCollection<string> titleIdsMissingCrew, IProgress<string>? status, CancellationToken cancellationToken)
    {
      var ratingsPath = await EnsureFileAsync(cacheFolder, RATINGS_FILE, status, cancellationToken);
      status?.Report($"Reading {RATINGS_FILE}...");
      var ratings = await Task.Run(() => ReadRatings(OpenText(ratingsPath), titleIds.ToHashSet(StringComparer.Ordinal), cancellationToken), cancellationToken);
      var crew = new Dictionary<string, ImdbDatasetCrew>(StringComparer.Ordinal);

      if (titleIdsMissingCrew.Count > 0)
      {
        var crewPath = await EnsureFileAsync(cacheFolder, CREW_FILE, status, cancellationToken);
        var namesPath = await EnsureFileAsync(cacheFolder, NAMES_FILE, status, cancellationToken);
        status?.Report($"Reading {CREW_FILE}...");
        var crewIds = await Task.Run(() => ReadCrew(OpenText(crewPath), titleIdsMissingCrew.ToHashSet(StringComparer.Ordinal), cancellationToken), cancellationToken);
        var personIds = crewIds.Values.SelectMany(row => row.Directors.Concat(row.Writers)).ToHashSet(StringComparer.Ordinal);
        status?.Report($"Reading {NAMES_FILE}...");
        var names = await Task.Run(() => ReadNames(OpenText(namesPath), personIds, cancellationToken), cancellationToken);

        foreach (var (titleId, row) in crewIds)
        {
          crew[titleId] = new ImdbDatasetCrew(ToNames(row.Directors, names), ToNames(row.Writers, names));
        }
      }

      status?.Report(string.Empty);

      return new ImdbDatasetData
      {
        Ratings = ratings,
        Crew = crew
      };
    }

    /// <summary>
    /// The cached file when it is less than a day old; otherwise a fresh download, written to a temporary name and renamed when complete.
    /// </summary>
    public static async Task<string> EnsureFileAsync(string cacheFolder, string fileName, IProgress<string>? status, CancellationToken cancellationToken)
    {
      Directory.CreateDirectory(cacheFolder);
      var path = Path.Combine(cacheFolder, fileName);

      if (File.Exists(path)
          && File.GetLastWriteTime(path) > DateTime.Now.AddHours(-CACHE_HOURS))
      {
        return path;
      }

      var partialPath = path + ".download";
      status?.Report($"Downloading {fileName}...");

      using (var response = await CLIENT.GetAsync(BASE_URL + fileName, HttpCompletionOption.ResponseHeadersRead, cancellationToken))
      {
        response.EnsureSuccessStatusCode();
        var total = response.Content.Headers.ContentLength;

        await using var source = await response.Content.ReadAsStreamAsync(cancellationToken);
        await using var target = new FileStream(partialPath, FileMode.Create, FileAccess.Write, FileShare.None, BUFFER_SIZE, true);
        var buffer = new byte[BUFFER_SIZE];
        long received = 0;
        var lastPercent = -1;
        int read;

        while ((read = await source.ReadAsync(buffer, cancellationToken)) > 0)
        {
          await target.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
          received += read;

          if (total is > 0)
          {
            var percent = (int)(received * 100 / total.Value);

            if (percent != lastPercent)
            {
              status?.Report($"Downloading {fileName}... {percent}%");
              lastPercent = percent;
            }
          }
        }
      }

      File.Move(partialPath, path, true);

      return path;
    }

    /// <summary>
    /// title.ratings: tconst, averageRating, numVotes.
    /// </summary>
    public static Dictionary<string, ImdbDatasetRating> ReadRatings(TextReader reader, ISet<string> titleIds, CancellationToken cancellationToken = default)
    {
      var ratings = new Dictionary<string, ImdbDatasetRating>(StringComparer.Ordinal);

      foreach (var columns in ReadRows(reader, cancellationToken))
      {
        if (columns.Length >= 3
            && titleIds.Contains(columns[0])
            && decimal.TryParse(columns[1], NumberStyles.Number, CultureInfo.InvariantCulture, out var rating)
            && long.TryParse(columns[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out var votes))
        {
          ratings[columns[0]] = new ImdbDatasetRating(rating, votes);
        }
      }

      return ratings;
    }

    /// <summary>
    /// title.crew: tconst, directors, writers (comma-separated nconst person IDs, or \N).
    /// </summary>
    public static Dictionary<string, (string[] Directors, string[] Writers)> ReadCrew(TextReader reader, ISet<string> titleIds, CancellationToken cancellationToken = default)
    {
      var crew = new Dictionary<string, (string[] Directors, string[] Writers)>(StringComparer.Ordinal);

      foreach (var columns in ReadRows(reader, cancellationToken))
      {
        if (columns.Length >= 3
            && titleIds.Contains(columns[0]))
        {
          crew[columns[0]] = (SplitIds(columns[1]), SplitIds(columns[2]));
        }
      }

      return crew;
    }

    /// <summary>
    /// name.basics: nconst, primaryName, ... Keeps only the requested people.
    /// </summary>
    public static Dictionary<string, string> ReadNames(TextReader reader, ISet<string> personIds, CancellationToken cancellationToken = default)
    {
      var names = new Dictionary<string, string>(StringComparer.Ordinal);

      foreach (var columns in ReadRows(reader, cancellationToken))
      {
        if (columns.Length >= 2
            && personIds.Contains(columns[0])
            && columns[1] != MISSING)
        {
          names[columns[0]] = columns[1];
        }
      }

      return names;
    }

    private static TextReader OpenText(string gzipPath)
    {
      var file = new FileStream(gzipPath, FileMode.Open, FileAccess.Read, FileShare.Read, BUFFER_SIZE);

      return new StreamReader(new GZipStream(file, CompressionMode.Decompress));
    }

    /// <summary>
    /// Data rows split on tabs; the header row is skipped.
    /// </summary>
    private static IEnumerable<string[]> ReadRows(TextReader reader, CancellationToken cancellationToken)
    {
      using (reader)
      {
        reader.ReadLine();
        string? line;
        var count = 0;

        while ((line = reader.ReadLine()) != null)
        {
          if (++count % 100000 == 0)
          {
            cancellationToken.ThrowIfCancellationRequested();
          }

          yield return line.Split('\t');
        }
      }
    }

    private static string[] SplitIds(string value)
    {
      return value == MISSING ? [] : value.Split(',', StringSplitOptions.RemoveEmptyEntries);
    }

    private static IReadOnlyList<string> ToNames(IEnumerable<string> personIds, IReadOnlyDictionary<string, string> names)
    {
      return personIds.Select(id => names.GetValueOrDefault(id)).OfType<string>().ToArray();
    }
  }
}
