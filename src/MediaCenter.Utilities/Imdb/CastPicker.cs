using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using MediaCenter.Common.Enums;
using MediaCenter.Common.Models.Utilities;

namespace MediaCenter.Utilities.Imdb
{
  /// <summary>
  /// One actor in the cast picker: "Name (4 movies, 3 shows)", a checkbox, and the library titles shown when expanded.
  /// </summary>
  public sealed partial class CastPickerActor : ObservableObject
  {
    [ObservableProperty]
    private bool _isChecked;

    [ObservableProperty]
    private bool _isExpanded;

    public CastPickerActor(CastMember member, int billingOrder, IEnumerable<CastLibraryTitle> titles)
    {
      Member = member;
      BillingOrder = billingOrder;
      Movies = SortTitles(titles, ContentType.Movies);
      Shows = SortTitles(titles, ContentType.TVShows);
    }

    public CastMember Member { get; }

    /// <summary>
    /// The actor's position in IMDb's billing order; breaks ties between actors with the same number of library titles.
    /// </summary>
    public int BillingOrder { get; }

    public IReadOnlyList<CastLibraryTitle> Movies { get; }

    public IReadOnlyList<CastLibraryTitle> Shows { get; }

    public int TitleCount => Movies.Count + Shows.Count;

    public bool HasTitles => TitleCount > 0;

    public bool HasMovies => Movies.Count > 0;

    public bool HasShows => Shows.Count > 0;

    public string DisplayText => $"{Member.Name} ({Plural(Movies.Count, "movie")}, {Plural(Shows.Count, "show")})";

    private static IReadOnlyList<CastLibraryTitle> SortTitles(IEnumerable<CastLibraryTitle> titles, ContentType contentType)
    {
      return titles
        .Where(title => title.ContentType == contentType)
        .OrderByDescending(title => title.Year)
        .ThenBy(title => title.Title, StringComparer.OrdinalIgnoreCase)
        .ToArray();
    }

    private static string Plural(int count, string noun)
    {
      return count == 1 ? $"1 {noun}" : $"{count} {noun}s";
    }
  }

  /// <summary>
  /// The cast picker opened from Validate IMDB: every actor IMDb listed for the title, with the movies and TV shows in the
  /// library that each one is in. Actors with the most library titles come first, ties in IMDb billing order. The title
  /// being validated is left out of its own counts.
  /// </summary>
  public sealed partial class CastPicker : ObservableObject
  {
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SelectedText))]
    [NotifyPropertyChangedFor(nameof(HasSelection))]
    private int _selectedCount;

    /// <param name="imdbCast">Every actor from the IMDb fill, in billing order.</param>
    /// <param name="boxNames">The names in the Cast box now.</param>
    /// <param name="libraryTitles">dbo.GetCastLibraryTitles for imdbCast.</param>
    /// <param name="contentType">The title being validated, left out of the counts.</param>
    /// <param name="contentId">The title being validated, left out of the counts.</param>
    public CastPicker(IReadOnlyList<CastMember> imdbCast, IReadOnlyCollection<string> boxNames, IEnumerable<CastLibraryTitle> libraryTitles, ContentType contentType, long contentId)
    {
      var titlesByActor = libraryTitles
        .Where(title => title.ContentType != contentType || title.Id != contentId)
        .ToLookup(title => (title.ActorName, title.ImdbId));

      Actors = imdbCast
        .DistinctBy(member => (member.Name, member.ImdbId))
        .Select((member, billingOrder) => new CastPickerActor(member, billingOrder, titlesByActor[(member.Name, member.ImdbId)]))
        .OrderByDescending(actor => actor.TitleCount)
        .ThenBy(actor => actor.BillingOrder)
        .ToArray();

      // Until the Cast box is edited it holds every IMDb actor, so start with the ones in the library; otherwise keep the box's choice.
      var boxSet = new HashSet<string>(boxNames.Where(name => name.Length > 0), StringComparer.OrdinalIgnoreCase);
      var boxIsUnedited = boxSet.SetEquals(Actors.Select(actor => actor.Member.Name));

      foreach (var actor in Actors)
      {
        actor.IsChecked = boxIsUnedited ? actor.HasTitles : boxSet.Contains(actor.Member.Name);
        actor.PropertyChanged += Actor_PropertyChanged;
      }

      UpdateSelectedCount();
    }

    public IReadOnlyList<CastPickerActor> Actors { get; }

    public string SelectedText => $"{SelectedCount} selected";

    public bool HasSelection => SelectedCount > 0;

    /// <summary>
    /// The checked actors in the picker's order, for the Cast box.
    /// </summary>
    public IReadOnlyList<string> SelectedNames => Actors.Where(actor => actor.IsChecked).Select(actor => actor.Member.Name).ToArray();

    private void Actor_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
      if (e.PropertyName == nameof(CastPickerActor.IsChecked))
      {
        UpdateSelectedCount();
      }
    }

    private void UpdateSelectedCount()
    {
      SelectedCount = Actors.Count(actor => actor.IsChecked);
    }
  }
}
