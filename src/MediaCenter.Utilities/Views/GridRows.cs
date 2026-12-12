using CommunityToolkit.Mvvm.ComponentModel;
using MediaCenter.Common.Models;
using MediaCenter.Common.Models.Utilities;

namespace MediaCenter.Utilities.Views
{
  /// <summary>
  /// A movie row in the grid windows: the title with year, a folder, and (in some grids) a position or ownership.
  /// MovieViewerCore showed the first folder; the grids show the highest-resolution one (decision 34), and type-ahead and sorting follow it.
  /// </summary>
  public sealed partial class MovieRow : ObservableObject
  {
    [ObservableProperty]
    private long _position;

    [ObservableProperty]
    private string _ownership = string.Empty;

    public MovieRow(CatalogMovie movie, long position = 0)
    {
      Movie = movie;
      _position = position;
      _ownership = MovieModel.GetDescription(movie.Ownership);
    }

    public CatalogMovie Movie { get; }

    public string TitleWithYear => Movie.TitleWithYear;

    public string Folder => Movie.HighestResolutionFolder;
  }

  public sealed class SeriesRow
  {
    public SeriesRow(MovieSeriesEdit series)
    {
      Series = series;
    }

    public MovieSeriesEdit Series { get; }

    public string SeriesTitle => Series.SeriesTitle;
  }

  public sealed class TvShowRow
  {
    public TvShowRow(CatalogTvShow show)
    {
      Show = show;
    }

    public CatalogTvShow Show { get; }

    public string Title => string.IsNullOrWhiteSpace(Show.TitleWithYear) ? Show.UniqueTitle : Show.TitleWithYear;
  }

  /// <summary>
  /// A TV season row: position and custom label are editable in Edit TV Series; ownership shows in the ownership grids.
  /// </summary>
  public sealed partial class TvSeasonRow : ObservableObject
  {
    [ObservableProperty]
    private long _position;

    [ObservableProperty]
    private string _customLabel;

    [ObservableProperty]
    private string _ownership = string.Empty;

    public TvSeasonRow(CatalogTvSeason season)
    {
      Season = season;
      _position = season.Position;
      _customLabel = season.DisplayLabel;
      _ownership = MovieModel.GetDescription(season.Ownership);
    }

    public CatalogTvSeason Season { get; }

    public string Label => Season.Label;

    public string OwnershipTitle => Season.OwnershipTitle;
  }
}
