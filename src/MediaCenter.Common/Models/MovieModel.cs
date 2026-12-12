using System.ComponentModel;
using System.Reflection;
using MediaCenter.Common.Enums;

namespace MediaCenter.Common.Models
{
  public class MovieModel : INotifyPropertyChanged
  {
    private long? _topListPosition;

    public event PropertyChangedEventHandler? PropertyChanged;

    public long? TopListPosition
    {
      get => _topListPosition;
      set
      {
        if (_topListPosition != value)
        {
          _topListPosition = value;
          PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(TopListPosition)));
        }
      }
    }

    public Movie? Movie { get; set; }
    public long? TvRuntimeMinutes { get; set; }

    public bool IsTvShow => TvRuntimeMinutes.HasValue;

    public TvSeason? TvSeason { get; set; }
    public List<MovieFile> MovieFiles { get; set; } = new List<MovieFile>();
    public List<MovieCategory> MovieCategories { get; set; } = new List<MovieCategory>();
    public List<MovieCast> MovieCast { get; set; } = new List<MovieCast>();
    public List<MovieDirector> MovieDirectors { get; set; } = new List<MovieDirector>();
    public List<MovieWriter> MovieWriters { get; set; } = new List<MovieWriter>();
    public List<MovieGenre> MovieGenres { get; set; } = new List<MovieGenre>();
    public List<MovieLanguage> MovieLanguages { get; set; } = new List<MovieLanguage>();
    public MovieSeries? MovieSeries { get; set; }
    public MovieSeriesPosition? MovieSeriesPosition { get; set; }

    public long Year
    {
      get { return Movie?.year ?? 0; }
    }
    public string Title
    {
      get { return Movie?.unique_movie_title ?? ""; }
    }
    public MPAARating Rating
    {
      get { return (MPAARating)(Movie?.mpaa_rating_id ?? 0); }
    }
    public string ActorList
    {
      get { return string.Join(", ", MovieCast.Select(m => m.actor_name)); }
    }
    public string DirectorList
    {
      get { return string.Join(", ", MovieDirectors.Select(director => director.DirectorName)); }
    }
    public string WriterList
    {
      get { return string.Join(", ", MovieWriters.Select(writer => writer.WriterName)); }
    }
    public string CategoryList
    {
      get { return string.Join(", ", MovieCategories.Select(m =>(Category)m.category_id)); }
    }
    public string Summary
    {
      get { return Movie?.summary ?? ""; }
    }

    public string TitleWithYear => $"{Movie?.title} ({Year})";

    public long RuntimeMinutes => TvRuntimeMinutes ?? MovieFiles.FirstOrDefault()?.runtime ?? 0;

    public string MpaaRatingDescription => GetDescription(Rating);

    public string GenreList => string.Join(", ", MovieGenres.Select(genre => GetDescription((Genre)genre.genre_id)));

    public string LanguageList => string.Join(", ", MovieLanguages.Select(language => GetDescription((Language)language.language_id)));

    public static string GetDescription(Enum value)
    {
      var name = value.ToString();
      var field = value.GetType().GetField(name);

      return field?.GetCustomAttribute<DescriptionAttribute>()?.Description ?? name;
    }

    public Uri? ImageUri { get; set; }
  }
}