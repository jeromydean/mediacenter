using MediaCenter.Common.Imdb;
using MediaCenter.ImdbUpdater.Updating;

namespace MediaCenter.ImdbUpdater.Tests
{
  public sealed class DatasetsTests
  {
    private const string LINK_1 = "http://www.imdb.com/title/tt0000001/";
    private const string LINK_2 = "https://www.imdb.com/title/tt0000002/";
    private const string LINK_3 = "http://www.imdb.com/title/tt0000003/";

    private static ImdbUpdaterSettings Settings(bool newReleaseOnly = false)
    {
      return new ImdbUpdaterSettings
      {
        SecondsBetweenApiCalls = 120,
        OnlyUpdateNewRelease = newReleaseOnly,
        UseApi = false,
        UpdateOlderThanDays = 75,
        MaxItemsPerRun = 1
      };
    }

    private static Task<RunStopReason> Run(FakeBackend backend, ImdbUpdaterSettings settings, CancellationToken cancellationToken = default)
    {
      return new ImdbUpdateRunner(backend, settings, new Random(1)).RunAsync(cancellationToken);
    }

    [Fact]
    public async Task UpdatesEveryTitleWithALinkIgnoringAgeAndLimit()
    {
      var backend = new FakeBackend
      {
        Datasets = new ImdbDatasetData
        {
          Ratings = new Dictionary<string, ImdbDatasetRating>
          {
            ["tt0000001"] = new(8.1m, 5000),
            ["tt0000002"] = new(6.4m, 70)
          }
        }
      };
      var recent = backend.AddMovie("Recent.2026", 1, LINK_1);
      var show = backend.AddTvShow("Show.2004", 400);
      show.Content.ImdbLink = LINK_2;
      backend.AddMovie("NoLink.2003", 200, link: null);

      var reason = await Run(backend, Settings());

      Assert.Equal(RunStopReason.DatasetsDone, reason);
      Assert.Equal([recent.Content, show.Content], backend.Saved);
      Assert.Equal(8.1m, recent.Content.Rating);
      Assert.Equal(5000, recent.Content.Votes);
      Assert.Equal(6.4m, show.Content.Rating);
      Assert.Empty(backend.Delays);
      Assert.Empty(backend.Requests);
      Assert.Equal(["tt0000001", "tt0000002"], backend.DatasetLoads.Single().TitleIds);
    }

    [Fact]
    public async Task WaitsTheConfiguredSecondsBetweenTitlesButNotAfterTheLast()
    {
      var backend = new FakeBackend { Datasets = new ImdbDatasetData { Ratings = new Dictionary<string, ImdbDatasetRating> { ["tt0000001"] = new(7m, 1), ["tt0000002"] = new(7m, 1), ["tt0000003"] = new(7m, 1) } } };
      backend.AddMovie("One.2001", 1, LINK_1);
      backend.AddMovie("Two.2002", 1, LINK_2);
      backend.AddMovie("Three.2003", 1, LINK_3);
      var settings = new ImdbUpdaterSettings { UseApi = false, SecondsBetweenDatasetUpdates = 2 };

      await Run(backend, settings);

      Assert.Equal(3, backend.Saved.Count);
      Assert.Equal([TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(2)], backend.Delays);
    }

    [Fact]
    public async Task StopDuringTheWaitBetweenTitlesEndsTheRun()
    {
      using var cancellation = new CancellationTokenSource();
      var backend = new FakeBackend { OnDelay = cancellation.Cancel, Datasets = new ImdbDatasetData { Ratings = new Dictionary<string, ImdbDatasetRating> { ["tt0000001"] = new(7m, 1), ["tt0000002"] = new(7m, 1) } } };
      backend.AddMovie("One.2001", 1, LINK_1);
      backend.AddMovie("Two.2002", 1, LINK_2);

      var reason = await Run(backend, new ImdbUpdaterSettings { UseApi = false, SecondsBetweenDatasetUpdates = 2 }, cancellation.Token);

      Assert.Equal(RunStopReason.Stopped, reason);
      Assert.Single(backend.Saved);
    }

    [Fact]
    public async Task NewValuesAreShownWhileTheTitleIsSaving()
    {
      var backend = new FakeBackend { Datasets = new ImdbDatasetData { Ratings = new Dictionary<string, ImdbDatasetRating> { ["tt0000001"] = new(8.1m, 5000) } } };
      backend.AddMovie("One.2001", 1, LINK_1);
      var runner = new ImdbUpdateRunner(backend, Settings(), new Random(1));
      (decimal Rating, long Votes) shownDuringSave = default;
      backend.OnSave = _ => shownDuringSave = (runner.NewRating, runner.NewVotes);

      await runner.RunAsync(CancellationToken.None);

      Assert.Equal((8.1m, 5000L), shownDuringSave);
    }

    [Fact]
    public async Task NewReleaseOnlyStillApplies()
    {
      var backend = new FakeBackend { Datasets = new ImdbDatasetData { Ratings = new Dictionary<string, ImdbDatasetRating> { ["tt0000001"] = new(7m, 1), ["tt0000002"] = new(7m, 1) } } };
      var newRelease = backend.AddMovie("New.2026", 1, LINK_1, newRelease: true);
      backend.AddMovie("Old.1990", 1, LINK_2);

      await Run(backend, Settings(newReleaseOnly: true));

      Assert.Equal([newRelease.Content], backend.Saved);
    }

    [Fact]
    public async Task TitleMissingFromTheRatingsFileIsLoggedAndSkippedWithoutAFailure()
    {
      var backend = new FakeBackend { Datasets = new ImdbDatasetData { Ratings = new Dictionary<string, ImdbDatasetRating> { ["tt0000002"] = new(7m, 1) } } };
      var missing = backend.AddMovie("Unrated.2026", 1, LINK_1);
      backend.AddMovie("Rated.2001", 1, LINK_2);

      var runner = new ImdbUpdateRunner(backend, Settings(), new Random(1));
      await runner.RunAsync(CancellationToken.None);

      Assert.DoesNotContain(missing.Content, backend.Saved);
      Assert.Equal(0, runner.FailureCount);
      Assert.Equal(1, runner.SkippedCount);
      Assert.Equal(1, runner.CompletedCount);
      Assert.Equal($"{Environment.NewLine}Failed for: {LINK_1}{Environment.NewLine}not in IMDb ratings dataset.{Environment.NewLine}{Environment.NewLine}", backend.Failures.Single());
    }

    [Fact]
    public async Task MissingCrewIsFilledFromTheCrewData()
    {
      var backend = new FakeBackend
      {
        Datasets = new ImdbDatasetData
        {
          Ratings = new Dictionary<string, ImdbDatasetRating> { ["tt0000001"] = new(7m, 1), ["tt0000002"] = new(7m, 1) },
          Crew = new Dictionary<string, ImdbDatasetCrew> { ["tt0000001"] = new(["Director A"], ["Writer A", "Writer B"]) }
        }
      };
      var noCrew = backend.AddMovie("NoCrew.2001", 1, LINK_1, hasCredits: false);
      var withCrew = backend.AddMovie("Crew.2002", 1, LINK_2);

      await Run(backend, Settings());

      Assert.Equal(["Director A"], noCrew.Content.Directors);
      Assert.Equal(["Writer A", "Writer B"], noCrew.Content.Writers);
      Assert.Equal(["Existing Director"], withCrew.Content.Directors);
      Assert.Equal(["tt0000001"], backend.DatasetLoads.Single().MissingCrew);
    }

    [Fact]
    public async Task CrewStillMissingIsAFailureLikeTheApiPath()
    {
      var backend = new FakeBackend { Datasets = new ImdbDatasetData { Ratings = new Dictionary<string, ImdbDatasetRating> { ["tt0000001"] = new(7m, 1) } } };
      var movie = backend.AddMovie("NoCrew.2001", 1, LINK_1, hasCredits: false);

      var runner = new ImdbUpdateRunner(backend, Settings(), new Random(1));
      await runner.RunAsync(CancellationToken.None);

      Assert.Empty(backend.Saved);
      Assert.Equal(2, runner.FailureCount);
      Assert.Contains(backend.Failures, text => text.Contains("failed to retrieve directors."));
      Assert.Contains(backend.Failures, text => text.Contains("failed to retrieve writers."));
      Assert.Equal(7m, movie.Content.Rating);
    }

    [Fact]
    public async Task StopBeforeTheDatasetsLoadEndsTheRun()
    {
      using var cancellation = new CancellationTokenSource();
      cancellation.Cancel();
      var backend = new FakeBackend();
      backend.AddMovie("Any.2001", 1, LINK_3);

      Assert.Equal(RunStopReason.Stopped, await Run(backend, Settings(), cancellation.Token));
      Assert.Empty(backend.Saved);
    }

    [Fact]
    public void RatingsReaderKeepsOnlyRequestedTitles()
    {
      var text = "tconst\taverageRating\tnumVotes\ntt0000001\t5.7\t2165\ntt0000002\t5.5\t297\ntt0000003\t6.4\t2190\n";

      var ratings = ImdbDatasets.ReadRatings(new StringReader(text), new HashSet<string> { "tt0000001", "tt0000003", "tt9999999" });

      Assert.Equal(2, ratings.Count);
      Assert.Equal(new ImdbDatasetRating(5.7m, 2165), ratings["tt0000001"]);
      Assert.Equal(new ImdbDatasetRating(6.4m, 2190), ratings["tt0000003"]);
    }

    [Fact]
    public void CrewReaderSplitsIdsAndHandlesMissingValues()
    {
      var text = "tconst\tdirectors\twriters\ntt0000001\tnm0005690\t\\N\ntt0000002\tnm0721526,nm0000001\tnm0002\n";

      var crew = ImdbDatasets.ReadCrew(new StringReader(text), new HashSet<string> { "tt0000001", "tt0000002" });

      Assert.Equal(["nm0005690"], crew["tt0000001"].Directors);
      Assert.Empty(crew["tt0000001"].Writers);
      Assert.Equal(["nm0721526", "nm0000001"], crew["tt0000002"].Directors);
    }

    [Fact]
    public void NamesReaderKeepsOnlyRequestedPeople()
    {
      var text = "nconst\tprimaryName\tbirthYear\nnm0000001\tFred Astaire\t1899\nnm0000002\tLauren Bacall\t1924\n";

      var names = ImdbDatasets.ReadNames(new StringReader(text), new HashSet<string> { "nm0000002" });

      Assert.Equal(new Dictionary<string, string> { ["nm0000002"] = "Lauren Bacall" }, names);
    }
  }
}
