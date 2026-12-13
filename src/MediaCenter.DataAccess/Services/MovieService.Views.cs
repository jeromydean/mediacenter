using System.Data;
using Dapper;
using MediaCenter.Common.Models;
using Microsoft.Data.SqlClient;

namespace MediaCenter.DataAccess.Services
{
  public partial class MovieService
  {
    public Task<IReadOnlyList<CatalogView>> GetCatalogViews()
    {
      return _unitOfWorkProvider.ExecuteAsync<IReadOnlyList<CatalogView>>(async connection =>
      {
        var movieViews = await ReadCatalogViews(connection, "dbo.GetMovieViews", new { movieId = (long?)null, userId = (long?)null }, false);
        var tvViews = await ReadCatalogViews(connection, "dbo.GetTVShowSeasonViews", new { tvShowSeasonId = (long?)null, userId = (long?)null }, true);

        return movieViews.Concat(tvViews).OrderByDescending(view => view.ViewedAt).ToArray();
      });
    }

    private static async Task<CatalogView[]> ReadCatalogViews(SqlConnection connection, string procedure, object parameters, bool isTvSeason)
    {
      using var results = await connection.QueryMultipleAsync(procedure, parameters, commandType: CommandType.StoredProcedure);

      var views = await results.ReadAsync<MovieViewEntry>();
      var viewers = (await results.ReadAsync<MovieViewerEntry>()).ToLookup(viewer => viewer.movie_view_id ?? viewer.tv_show_season_view_id);

      return views.Select(view => new CatalogView(
        isTvSeason ? view.tv_show_season_id : view.movie_id,
        isTvSeason,
        view.view_date,
        viewers[view.id].Select(viewer => viewer.user_id).ToArray())).ToArray();
    }
  }
}
