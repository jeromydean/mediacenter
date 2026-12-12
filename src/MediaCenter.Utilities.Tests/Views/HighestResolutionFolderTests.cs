using MediaCenter.Common.Enums;
using MediaCenter.Common.Models.Utilities;

namespace MediaCenter.Utilities.Tests.Views
{
  public class HighestResolutionFolderTests
  {
    [Fact]
    public void PicksTheHighestResolutionWhereverItIs()
    {
      var movie = Movie(("Film.2012.2160p.UHD.BluRay.REMUX.x265", VideoType._2160p), ("Film.2012.BDRip.x264", VideoType._480i), ("Film.2012.1080p.BluRay.x264", VideoType._1080p));

      Assert.Equal("Film.2012.2160p.UHD.BluRay.REMUX.x265", movie.HighestResolutionFolder);
    }

    [Fact]
    public void PicksTheLaterFolderOnATie()
    {
      var movie = Movie(("Film.2012.BDRip.x264-A", VideoType._480i), ("Film.2012.DVDRip.XviD-B", VideoType._480i));

      Assert.Equal("Film.2012.DVDRip.XviD-B", movie.HighestResolutionFolder);
    }

    [Fact]
    public void NoFoldersShowsNothing()
    {
      Assert.Equal(string.Empty, Movie().HighestResolutionFolder);
    }

    private static CatalogMovie Movie(params (string Folder, VideoType Type)[] folders)
    {
      var movie = new CatalogMovie();

      foreach (var (folder, type) in folders)
      {
        movie.Folders.Add(folder);
        movie.FolderVideoTypes.Add(type);
      }

      return movie;
    }
  }
}
