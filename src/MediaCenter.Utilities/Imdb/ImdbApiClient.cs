using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace MediaCenter.Utilities.Imdb
{
  /// <summary>
  /// Port of MovieViewerCore's IMDBAPI.GetImdbContentByIDAsync. The RapidAPI key comes from App.config (decision 9).
  /// </summary>
  public sealed class ImdbApiClient
  {
    private const string API_HOST = "imdb236.p.rapidapi.com";
    private const int TIMEOUT_SECONDS = 30;

    private static readonly HttpClient CLIENT = new() { Timeout = TimeSpan.FromSeconds(TIMEOUT_SECONDS) };
    private static readonly JsonSerializerOptions JSON_OPTIONS = new() { PropertyNameCaseInsensitive = true };

    private readonly string _apiKey;

    public ImdbApiClient(string apiKey)
    {
      _apiKey = apiKey;
    }

    public async Task<ImdbTitleDetails?> GetTitleAsync(string imdbLink)
    {
      if (string.IsNullOrWhiteSpace(_apiKey))
      {
        throw new InvalidOperationException("App.config has no ImdbApiKey; add the RapidAPI key to use the IMDb API (UseAPI=True).");
      }

      var id = ToTitleId(imdbLink);
      using var request = new HttpRequestMessage(HttpMethod.Get, $"https://{API_HOST}/api/imdb/{id}");
      request.Headers.Add("x-rapidapi-key", _apiKey);
      request.Headers.Add("x-rapidapi-host", API_HOST);

      using var response = await CLIENT.SendAsync(request).ConfigureAwait(false);
      response.EnsureSuccessStatusCode();

      return await response.Content.ReadFromJsonAsync<ImdbTitleDetails>(JSON_OPTIONS).ConfigureAwait(false);
    }

    /// <summary>
    /// "http://www.imdb.com/title/tt0061452/" (or https) becomes "tt0061452", as MovieViewerCore did.
    /// </summary>
    internal static string ToTitleId(string imdbLink)
    {
      return Regex.Replace(imdbLink, "https", "http").Replace("http://www.imdb.com/title/", "").Replace("/", "");
    }
  }
}
