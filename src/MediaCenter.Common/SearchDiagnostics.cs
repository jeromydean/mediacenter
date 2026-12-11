using System.Diagnostics;

namespace MediaCenter.Common
{
  public static class SearchDiagnostics
  {
    private static readonly object WriteLock = new();
    private static readonly string LogDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MediaCenter");
    private static readonly string LogPath = Path.Combine(LogDirectory, "startup-search.log");

    public static void Write(string message)
    {
      try
      {
        lock (WriteLock)
        {
          Directory.CreateDirectory(LogDirectory);
          File.AppendAllText(LogPath, $"[{DateTimeOffset.Now:O}] [PID {Environment.ProcessId}] {message}{Environment.NewLine}");
        }
      }
      catch (Exception error) when (error is IOException or UnauthorizedAccessException or System.Security.SecurityException)
      {
        Trace.WriteLine($"MediaCenter could not write {LogPath}: {error.Message}");
      }
    }
  }
}
