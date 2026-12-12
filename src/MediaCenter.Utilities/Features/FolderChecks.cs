using System.IO;
using MediaCenter.Utilities.Parsing;

namespace MediaCenter.Utilities.Features
{
  /// <summary>
  /// "Verify Folder and IMDB" from MovieViewerCore's MovieUtilities.
  /// Changes from MovieViewerCore (decisions 11 and 23): both lists are shown, and an error is reported instead of being overwritten.
  /// </summary>
  public static class FolderChecks
  {
    private const string ALL_PASSED = "All folders passed.";

    public static string Verify(IEnumerable<string> movieFolders, IReadOnlyList<string> ripTypes)
    {
      var missingLinks = new OrderedSet();
      var failedDirectories = new OrderedSet();
      Exception? error = null;

      try
      {
        foreach (var folder in movieFolders)
        {
          foreach (var directory in new DirectoryInfo(folder).GetDirectories())
          {
            var files = directory.GetFiles();

            if (string.IsNullOrWhiteSpace(NfoImdbLinkReader.TryGetImdbLink(files)))
            {
              missingLinks.Add(directory.FullName);
            }

            try
            {
              FolderNameParser.Parse(directory.Name, true, ripTypes);
            }
            catch
            {
              failedDirectories.Add(directory.FullName);
            }
          }
        }
      }
      catch (Exception caught)
      {
        error = caught;
      }

      var sections = new List<string>();

      if (missingLinks.Count > 0)
      {
        sections.Add($"Missing Links:{Environment.NewLine}{string.Join(Environment.NewLine, missingLinks)}");
      }

      if (failedDirectories.Count > 0)
      {
        sections.Add($"Failed Directories:{Environment.NewLine}{string.Join(Environment.NewLine, failedDirectories)}");
      }

      return Combine(sections, error);
    }

    private static string Combine(List<string> sections, Exception? error)
    {
      if (error != null)
      {
        sections.Add(error.ToString());
      }

      return sections.Count == 0 ? ALL_PASSED : string.Join(Environment.NewLine + Environment.NewLine, sections);
    }

    /// <summary>
    /// MovieViewerCore used HashSet&lt;string&gt; and listed entries in the order they were added.
    /// </summary>
    private sealed class OrderedSet : IEnumerable<string>
    {
      private readonly HashSet<string> _seen = [];
      private readonly List<string> _items = [];

      public int Count => _items.Count;

      public void Add(string item)
      {
        if (_seen.Add(item))
        {
          _items.Add(item);
        }
      }

      public IEnumerator<string> GetEnumerator()
      {
        return _items.GetEnumerator();
      }

      System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator()
      {
        return GetEnumerator();
      }
    }
  }
}
