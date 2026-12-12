using System.IO;
using System.Text;

namespace MediaCenter.Utilities.Parsing
{
  /// <summary>
  /// Port of MovieViewerCore's TryGetIMDBLink, pinned by golden-master tests. Quirks kept on purpose:
  /// only lowercase ".nfo" files count, a link at the very start of a file is ignored, a short digit run keeps
  /// scanning forward, and any error (such as a too-short "Title?" link) ends the search across all files.
  /// </summary>
  public static class NfoImdbLinkReader
  {
    private const string IMDB_FORMAT1 = "imdb.com/title/";
    private const string IMDB_FORMAT2 = "imdb.com/Title?";
    private const string NFO_EXTENSION = ".nfo";
    private const int FORMAT2_ID_LENGTH = 7;
    private const int MINIMUM_ID_DIGITS = 5;

    public static string TryGetImdbLink(IEnumerable<FileInfo> files)
    {
      var imdb = string.Empty;

      try
      {
        foreach (var file in files.Where(file => file.Extension == NFO_EXTENSION))
        {
          var fileText = File.ReadAllText(file.FullName);
          var index = fileText.IndexOf(IMDB_FORMAT1, StringComparison.CurrentCulture);

          if (index > 0)
          {
            var digits = new StringBuilder();

            for (var i = index + IMDB_FORMAT1.Length; i < fileText.Length; i++)
            {
              var current = fileText[i];

              if (char.IsNumber(current))
              {
                digits.Append(current);
              }
              else if (digits.Length > MINIMUM_ID_DIGITS)
              {
                break;
              }
            }

            imdb = $"http://www.{IMDB_FORMAT1}tt{digits}/";

            break;
          }

          index = fileText.IndexOf(IMDB_FORMAT2, StringComparison.CurrentCulture);

          if (index > 0)
          {
            imdb = $"http://www.imdb.com/title/tt{fileText.Substring(index + IMDB_FORMAT2.Length, FORMAT2_ID_LENGTH)}/";

            break;
          }
        }
      }
      catch
      {
      }

      return imdb;
    }
  }
}
