using MediaCenter.Common.Enums;
using MediaCenter.Common.Models.Utilities;
using MediaCenter.Utilities.Imdb;

namespace MediaCenter.Utilities.Tests.Imdb
{
  public class CastPickerTests
  {
    private const long THIS_MOVIE_ID = 500;

    private static readonly CastMember LEAD = new("Lead Actor", "nm0000001");
    private static readonly CastMember SECOND = new("Second Actor", "nm0000002");
    private static readonly CastMember UNKNOWN = new("Unknown Actor", "nm0000003");
    private static readonly CastMember FAMOUS = new("Famous Actor", "nm0000004");

    private static readonly CastMember[] IMDB_CAST = [LEAD, SECOND, UNKNOWN, FAMOUS];

    [Fact]
    public void ActorsWithMostLibraryTitlesComeFirstAndTiesKeepBillingOrder()
    {
      var picker = NewPicker(IMDB_CAST.Select(member => member.Name).ToArray());

      Assert.Equal(["Famous Actor", "Lead Actor", "Second Actor", "Unknown Actor"], picker.Actors.Select(actor => actor.Member.Name));
      Assert.Equal("Famous Actor (2 movies, 1 show)", picker.Actors[0].DisplayText);
      Assert.Equal("Lead Actor (1 movie, 0 shows)", picker.Actors[1].DisplayText);
      Assert.Equal("Unknown Actor (0 movies, 0 shows)", picker.Actors[3].DisplayText);
      Assert.False(picker.Actors[3].HasTitles);
    }

    [Fact]
    public void UneditedBoxStartsWithActorsInTheLibraryChecked()
    {
      var picker = NewPicker(["unknown actor", "Lead Actor", "Famous Actor", "Second Actor"]);

      Assert.Equal(["Famous Actor", "Lead Actor", "Second Actor"], picker.SelectedNames);
      Assert.Equal("3 selected", picker.SelectedText);
    }

    [Fact]
    public void EditedBoxKeepsItsOwnChoice()
    {
      var picker = NewPicker(["Unknown Actor", "Lead Actor", "Typed By Hand"]);

      Assert.Equal(["Lead Actor", "Unknown Actor"], picker.SelectedNames);
    }

    [Fact]
    public void CheckingAndUncheckingUpdatesTheSelection()
    {
      var picker = NewPicker(IMDB_CAST.Select(member => member.Name).ToArray());

      picker.Actors.Single(actor => actor.Member == UNKNOWN).IsChecked = true;
      picker.Actors.Single(actor => actor.Member == LEAD).IsChecked = false;

      Assert.Equal(["Famous Actor", "Second Actor", "Unknown Actor"], picker.SelectedNames);
      Assert.Equal(3, picker.SelectedCount);
      Assert.True(picker.HasSelection);

      foreach (var actor in picker.Actors)
      {
        actor.IsChecked = false;
      }

      Assert.False(picker.HasSelection);
    }

    [Fact]
    public void TheTitleBeingValidatedIsLeftOutAndListsAreNewestFirst()
    {
      var picker = NewPicker(IMDB_CAST.Select(member => member.Name).ToArray());
      var famous = picker.Actors.Single(actor => actor.Member == FAMOUS);

      Assert.Equal(["Newer Movie", "Older Movie"], famous.Movies.Select(title => title.Title));
      Assert.Equal(["A Show"], famous.Shows.Select(title => title.Title));
      Assert.DoesNotContain(picker.Actors.SelectMany(actor => actor.Movies), title => title.Id == THIS_MOVIE_ID);
    }

    [Fact]
    public void AShowWithTheSameIdAsTheMovieIsNotLeftOut()
    {
      var titles = new[] { Title(SECOND, ContentType.TVShows, THIS_MOVIE_ID, "Same Id Show", 2001) };
      var picker = new CastPicker(IMDB_CAST, [], titles, ContentType.Movies, THIS_MOVIE_ID);

      Assert.Equal("Second Actor (0 movies, 1 show)", picker.Actors[0].DisplayText);
    }

    private static CastPicker NewPicker(IReadOnlyCollection<string> boxNames)
    {
      var titles = new[]
      {
        Title(LEAD, ContentType.Movies, 1, "Lead Movie", 2010),
        Title(LEAD, ContentType.Movies, THIS_MOVIE_ID, "This Movie", 2024),
        Title(SECOND, ContentType.TVShows, 2, "Second Show", 2015),
        Title(FAMOUS, ContentType.Movies, 3, "Older Movie", 1999),
        Title(FAMOUS, ContentType.Movies, 4, "Newer Movie", 2020),
        Title(FAMOUS, ContentType.TVShows, 5, "A Show", 2005)
      };

      return new CastPicker(IMDB_CAST, boxNames, titles, ContentType.Movies, THIS_MOVIE_ID);
    }

    private static CastLibraryTitle Title(CastMember actor, ContentType contentType, long id, string title, long year)
    {
      return new CastLibraryTitle(actor.Name, actor.ImdbId, contentType, id, title, year, 7.5m, 1000);
    }
  }
}
