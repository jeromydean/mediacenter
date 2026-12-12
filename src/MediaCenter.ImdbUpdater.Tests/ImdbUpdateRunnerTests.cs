using System.Net;
using System.Net.Http;
using MediaCenter.Common.Enums;
using MediaCenter.ImdbUpdater.Updating;

namespace MediaCenter.ImdbUpdater.Tests
{
  public sealed class ImdbUpdateRunnerTests
  {
    private static ImdbUpdaterSettings Settings(bool useApi = true, int maxItems = 0, bool newReleaseOnly = false)
    {
      return new ImdbUpdaterSettings
      {
        MinMinutesBetweenImdbCalls = 1,
        MaxMinutesBetweenImdbCalls = 3,
        SecondsBetweenApiCalls = 120,
        OnlyUpdateNewRelease = newReleaseOnly,
        UseApi = useApi,
        UpdateOlderThanDays = 75,
        MaxItemsPerRun = maxItems
      };
    }

    private static Task<RunStopReason> Run(FakeBackend backend, ImdbUpdaterSettings settings, CancellationToken cancellationToken = default)
    {
      return new ImdbUpdateRunner(backend, settings, new Random(1)).RunAsync(cancellationToken);
    }

    [Fact]
    public async Task UpdatesOnlyDueTitlesWithLinksThenStopsWhenNothingIsDue()
    {
      var backend = new FakeBackend();
      var due = backend.AddMovie("Due.2001", 76);
      backend.AddMovie("Recent.2002", 10);
      backend.AddMovie("NoLink.2003", 200, link: " ");
      var tvShow = backend.AddTvShow("Show.2004", 90);

      var reason = await Run(backend, Settings());

      Assert.Equal(RunStopReason.NothingDue, reason);
      Assert.Equal(2, backend.Saved.Count);
      Assert.Contains(due.Content, backend.Saved);
      Assert.Contains(tvShow.Content, backend.Saved);
      Assert.Equal(7.5m, due.Content.Rating);
      Assert.Equal(1234, due.Content.Votes);
      Assert.Equal(2, backend.Delays.Count);
      Assert.All(backend.Delays, delay => Assert.Equal(TimeSpan.FromSeconds(120), delay));
    }

    [Fact]
    public async Task NothingDueAtStartStopsWithoutCalls()
    {
      var backend = new FakeBackend();
      backend.AddMovie("Recent.2002", 10);

      Assert.Equal(RunStopReason.NothingDue, await Run(backend, Settings()));
      Assert.Empty(backend.Requests);
    }

    [Fact]
    public async Task NewReleaseOnlySkipsOtherMoviesAndTvShows()
    {
      var backend = new FakeBackend();
      var newRelease = backend.AddMovie("New.2026", 80, newRelease: true);
      backend.AddMovie("Old.1990", 80);
      backend.AddTvShow("Show.2004", 90);

      await Run(backend, Settings(newReleaseOnly: true));

      Assert.Equal([newRelease.Content], backend.Saved);
    }

    [Fact]
    public async Task RunLimitTakesTheOldestTitlesAndSkipsTheRest()
    {
      var backend = new FakeBackend();
      var oldest = backend.AddMovie("Oldest.1990", 300);
      var older = backend.AddMovie("Older.1991", 200);
      backend.AddMovie("Old.1992", 100);
      backend.AddMovie("Due.1993", 80);

      var reason = await Run(backend, Settings(maxItems: 2));

      Assert.Equal(RunStopReason.RunLimitDone, reason);
      Assert.Equal(2, backend.Saved.Count);
      Assert.Contains(oldest.Content, backend.Saved);
      Assert.Contains(older.Content, backend.Saved);

      // No wait after the last title of a limited run.
      Assert.Single(backend.Delays);
    }

    [Fact]
    public async Task CompletedTitleIsLoggedLikeMovieViewerCore()
    {
      var backend = new FakeBackend();
      backend.AddMovie("First.2001", 100);
      backend.AddMovie("Second.2002", 100);

      await Run(backend, Settings(maxItems: 2));

      var newLine = Environment.NewLine;
      Assert.Equal($"{backend.Saved[0].UniqueTitle}{newLine}Old Rating: 6.0/10{newLine}New Rating: 7.5/10{newLine}Old Votes: 100{newLine}New Votes: 1,234{newLine}{newLine}", backend.Output[0]);
      Assert.Equal(3, backend.Output.Count);
      Assert.StartsWith("tSpan1120, tSpan2120, tSpan30", backend.Output[2]);
    }

    [Fact]
    public async Task DirectorsAndWritersAreFilledOnlyWhenMissing()
    {
      var backend = new FakeBackend();
      var withCredits = backend.AddMovie("Credits.2001", 100);
      var withoutCredits = backend.AddMovie("NoCredits.2002", 100, hasCredits: false);

      await Run(backend, Settings());

      Assert.Equal(["Existing Director"], withCredits.Content.Directors);
      Assert.Equal(["Dir One"], withoutCredits.Content.Directors);
      Assert.Equal(["Writer One"], withoutCredits.Content.Writers);
    }

    [Fact]
    public async Task MissingRatingIsAFailureAndNotSaved()
    {
      var backend = new FakeBackend { Api = _ => FakeBackend.Details(rating: null) };
      backend.AddMovie("NoRating.2001", 100);

      var runner = new ImdbUpdateRunner(backend, Settings(maxItems: 1), new Random(1));
      await runner.RunAsync(CancellationToken.None);

      Assert.Empty(backend.Saved);
      Assert.Equal(1, runner.FailureCount);
      Assert.Equal(1, runner.FailureCountInRow);
      Assert.Equal($"{Environment.NewLine}Failed for: http://www.imdb.com/title/tt0000001/{Environment.NewLine}failed to retrieve rating/votes.{Environment.NewLine}{Environment.NewLine}", backend.Failures[0]);
    }

    [Fact]
    public async Task HttpErrorIsOneLineAndTheTitleIsRetried()
    {
      var calls = 0;
      var backend = new FakeBackend();
      backend.Api = _ => ++calls == 1 ? throw new HttpRequestException("Response status code does not indicate success: 429 (Too Many Requests).", null, HttpStatusCode.TooManyRequests) : FakeBackend.Details();
      var movie = backend.AddMovie("Throttled.2001", 100);

      var runner = new ImdbUpdateRunner(backend, Settings(maxItems: 1), new Random(1));
      await runner.RunAsync(CancellationToken.None);

      Assert.Equal([movie.Content], backend.Saved);
      Assert.Equal(1, runner.FailureCount);
      Assert.Equal(0, runner.FailureCountInRow);
      Assert.Equal($"{Environment.NewLine}Failed for: http://www.imdb.com/title/tt0000001/{Environment.NewLine}Response status code does not indicate success: 429 (Too Many Requests).{Environment.NewLine}{Environment.NewLine}", backend.Failures[0]);
    }

    [Fact]
    public async Task OtherExceptionsLogTheirFullText()
    {
      var calls = 0;
      var backend = new FakeBackend();
      backend.Api = _ => ++calls == 1 ? throw new InvalidOperationException("boom") : FakeBackend.Details();
      backend.AddMovie("Broken.2001", 100);

      await Run(backend, Settings(maxItems: 1));

      Assert.Contains("System.InvalidOperationException: boom", backend.Failures[0]);
    }

    [Fact]
    public async Task TenFailuresInARowStopTheRun()
    {
      var backend = new FakeBackend { Api = _ => throw new InvalidOperationException("down") };
      backend.AddMovie("Down.2001", 100);

      var runner = new ImdbUpdateRunner(backend, Settings(), new Random(1));
      var reason = await runner.RunAsync(CancellationToken.None);

      Assert.Equal(RunStopReason.TooManyFailures, reason);
      Assert.Equal(10, runner.FailureCount);
      Assert.Equal(9, backend.Delays.Count);
    }

    [Fact]
    public async Task ASuccessTakesOneOffTheInARowCount()
    {
      var calls = 0;
      var backend = new FakeBackend();
      backend.Api = _ => ++calls <= 3 ? throw new InvalidOperationException("down") : FakeBackend.Details();
      backend.AddMovie("Flaky.2001", 100);

      var runner = new ImdbUpdateRunner(backend, Settings(), new Random(1));
      await runner.RunAsync(CancellationToken.None);

      Assert.Equal(3, runner.FailureCount);
      Assert.Equal(2, runner.FailureCountInRow);
    }

    [Fact]
    public async Task JumpingPastTenDoesNotStopTheRunLikeMovieViewerCore()
    {
      // Nine single failures, then a title that fails rating/votes, directors and writers: 9 + 3 = 12, not exactly 10.
      var calls = 0;
      var backend = new FakeBackend();
      backend.Api = _ => ++calls <= 9 ? throw new InvalidOperationException("down") : FakeBackend.Details(rating: null, directors: [], writers: []);
      backend.AddMovie("Bad.2001", 100, hasCredits: false);
      backend.AddMovie("Next.2002", 100, hasCredits: false);

      var runner = new ImdbUpdateRunner(backend, Settings(maxItems: 2), new Random(1));
      await runner.RunAsync(CancellationToken.None);

      Assert.True(runner.FailureCountInRow > 10);
      Assert.True(calls > 10);
    }

    [Fact]
    public async Task StopDuringTheWaitEndsTheRunAtOnce()
    {
      using var cancellation = new CancellationTokenSource();
      var backend = new FakeBackend { OnDelay = cancellation.Cancel };
      backend.AddMovie("First.2001", 100);
      backend.AddMovie("Second.2002", 100);

      var reason = await Run(backend, Settings(), cancellation.Token);

      Assert.Equal(RunStopReason.Stopped, reason);
      Assert.Single(backend.Saved);
    }

    [Fact]
    public async Task StopDuringAnImdbCallEndsTheRunAtOnceWithoutAFailure()
    {
      using var cancellation = new CancellationTokenSource();
      var backend = new FakeBackend { PendingApiCall = new TaskCompletionSource<Common.Imdb.ImdbTitleDetails?>().Task };
      var movie = backend.AddMovie("Slow.2001", 100);

      var runner = new ImdbUpdateRunner(backend, Settings(), new Random(1));
      var running = runner.RunAsync(cancellation.Token);
      cancellation.Cancel();

      Assert.Equal(RunStopReason.Stopped, await running.WaitAsync(TimeSpan.FromSeconds(5)));
      Assert.Equal(0, runner.FailureCount);
      Assert.Empty(backend.Failures);
      Assert.Empty(backend.Saved);
      Assert.Equal([movie.Content], runner.Queue);
    }

    [Fact]
    public async Task PageScrapingFillsAMissingMpaaRatingForMovies()
    {
      const string PAGE = "\"AggregateRating\",\"ratingValue\":7}, \"ratingCount\":12345, \"contentRating\":\"PG-13\",";
      var backend = new FakeBackend { Page = _ => PAGE };
      var movie = backend.AddMovie("Scraped.2001", 100);

      await Run(backend, Settings(useApi: false, maxItems: 1));

      Assert.Equal([movie.Content], backend.Saved);
      Assert.Equal(7.0m, movie.Content.Rating);
      Assert.Equal(12345, movie.Content.Votes);
      Assert.Equal(MPAARating.PG13, movie.Content.MpaaRating);
    }

    [Fact]
    public async Task ApiPathLeavesTheMpaaRatingAlone()
    {
      var backend = new FakeBackend();
      var movie = backend.AddMovie("Api.2001", 100);

      await Run(backend, Settings(maxItems: 1));

      Assert.Equal(MPAARating.None, movie.Content.MpaaRating);
    }

    [Fact]
    public async Task PageScrapingWaitsBetweenOneAndThreeMinutes()
    {
      const string PAGE = "\"AggregateRating\",\"ratingValue\":7}, \"ratingCount\":12345,";
      var backend = new FakeBackend { Page = _ => PAGE };
      backend.AddMovie("First.2001", 100);
      backend.AddMovie("Second.2002", 100);

      await Run(backend, Settings(useApi: false));

      Assert.All(backend.Delays, delay => Assert.InRange(delay.TotalSeconds, 60, 179));
    }
  }
}
