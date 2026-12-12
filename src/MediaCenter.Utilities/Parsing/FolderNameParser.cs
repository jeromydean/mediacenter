using MediaCenter.Common.Enums;

namespace MediaCenter.Utilities.Parsing
{
  public sealed record FolderNameInfo(string UniqueTitle, long Year, VideoType VideoType, VideoCodec VideoCodec);

  /// <summary>
  /// Port of MovieViewerCore's ParseTitleYearVideoTypeAndCodec. The behavior, including the exceptions it throws, is pinned by
  /// golden-master tests recorded from MovieViewerCore, so keep the culture-sensitive IndexOf and long.TryParse calls as they are.
  /// </summary>
  public static class FolderNameParser
  {
    public static FolderNameInfo Parse(string folderName, bool tryToParseYear, IReadOnlyList<string> ripTypes)
    {
      long year = 0;
      var index = 0;

      foreach (var ripType in ripTypes)
      {
        index = folderName.IndexOf(ripType, StringComparison.CurrentCulture);

        if (index > 0)
        {
          break;
        }
      }

      // Throws ArgumentOutOfRangeException when no rip type is found (index -1), as MovieViewerCore did.
      var pieces = folderName.Substring(0, index).Split('.');

      if (tryToParseYear)
      {
        var foundYear = false;

        foreach (var piece in pieces.Where(piece => piece.Length == 4))
        {
          if (long.TryParse(piece, out var parsedYear))
          {
            year = parsedYear;
            foundYear = true;
          }
        }

        if (!foundYear)
        {
          throw new Exception($"Failed to parse year for {folderName}.");
        }
      }

      var uniquePieces = new List<string>();
      var yearText = year.ToString();

      foreach (var piece in pieces.Where(piece => piece.Length > 0))
      {
        uniquePieces.Add(piece);

        if (piece == yearText)
        {
          break;
        }
      }

      return new FolderNameInfo(string.Join(".", uniquePieces), year, GetVideoType(folderName), GetVideoCodec(folderName));
    }

    private static VideoType GetVideoType(string folderName)
    {
      if (folderName.Contains("720p"))
      {
        return VideoType._720p;
      }
      else if (folderName.Contains("1080p"))
      {
        return VideoType._1080p;
      }
      else if (folderName.Contains("2160p"))
      {
        return VideoType._2160p;
      }

      return VideoType._480i;
    }

    private static VideoCodec GetVideoCodec(string folderName)
    {
      if (folderName.Contains("x264"))
      {
        return VideoCodec.X264;
      }
      else if (folderName.Contains("XviD"))
      {
        return VideoCodec.XviD;
      }
      else if (folderName.Contains("MPEG"))
      {
        return VideoCodec.MPEG;
      }
      else if (folderName.Contains("x265"))
      {
        return VideoCodec.X265;
      }

      return VideoCodec.DivX;
    }
  }
}
