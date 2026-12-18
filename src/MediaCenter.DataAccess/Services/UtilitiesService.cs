using System.Data;
using Dapper;
using MediaCenter.Common.Models.Utilities;
using Microsoft.Data.SqlClient;

namespace MediaCenter.DataAccess.Services
{
  /// <summary>
  /// IUtilitiesService over the existing MovieDB stored procedures. Parameter handling follows MovieViewerCore's DataSQL:
  /// blank strings are sent as NULL, enums as their BIGINT values, and the user-defined table types carry lists.
  /// </summary>
  public partial class UtilitiesService : IUtilitiesService
  {
    private const string MISSING_TITLE = "[MISSING]";

    private readonly IUnitOfWorkProvider _unitOfWorkProvider;

    public UtilitiesService(IUnitOfWorkProvider unitOfWorkProvider)
    {
      _unitOfWorkProvider = unitOfWorkProvider;
    }

    private Task<T> Query<T>(Func<SqlConnection, Task<T>> work)
    {
      return _unitOfWorkProvider.ExecuteAsync(work);
    }

    private Task Execute(string procedure, object? parameters)
    {
      return InTransaction(async (connection, transaction) =>
      {
        await connection.ExecuteAsync(procedure, parameters, transaction, commandType: CommandType.StoredProcedure);
      });
    }

    private Task InTransaction(Func<SqlConnection, SqlTransaction, Task> work)
    {
      return _unitOfWorkProvider.ExecuteAsync(async connection =>
      {
        using var transaction = connection.BeginTransaction();
        await work(connection, transaction);
        await transaction.CommitAsync();

        return true;
      });
    }

    private static string? NullIfBlank(string? value)
    {
      return string.IsNullOrWhiteSpace(value) ? null : value;
    }

    private static SqlMapper.ICustomQueryParameter BigIntTable(IEnumerable<long> ids)
    {
      var table = new DataTable();
      table.Columns.Add("id", typeof(long));

      foreach (var id in ids)
      {
        table.Rows.Add(id);
      }

      return table.AsTableValuedParameter("dbo.udt_bigint");
    }

    private static SqlMapper.ICustomQueryParameter NameTable(string typeName, string columnName, IEnumerable<string> names)
    {
      var table = new DataTable();
      table.Columns.Add(columnName, typeof(string));

      foreach (var name in names)
      {
        table.Rows.Add(name);
      }

      return table.AsTableValuedParameter(typeName);
    }

    private static SqlMapper.ICustomQueryParameter CastTable(IEnumerable<CastMember> cast)
    {
      var table = new DataTable();
      table.Columns.Add("actor_name", typeof(string));
      table.Columns.Add("imdb_id", typeof(string));

      foreach (var member in cast)
      {
        table.Rows.Add(member.Name, member.ImdbId);
      }

      return table.AsTableValuedParameter("dbo.udt_cast");
    }

    private static SqlMapper.ICustomQueryParameter IdTypeTable(IEnumerable<(long Id, long Type)> rows)
    {
      var table = new DataTable();
      table.Columns.Add("id", typeof(long));
      table.Columns.Add("type", typeof(long));

      foreach (var (id, type) in rows)
      {
        table.Rows.Add(id, type);
      }

      return table.AsTableValuedParameter("dbo.udt_id_type");
    }

    private static SqlMapper.ICustomQueryParameter MoviePositionTable(IEnumerable<Common.Models.Utilities.MoviePosition> positions)
    {
      var table = new DataTable();
      table.Columns.Add("movie_id", typeof(long));
      table.Columns.Add("position", typeof(long));

      foreach (var position in positions)
      {
        table.Rows.Add(position.MovieId, position.Position);
      }

      return table.AsTableValuedParameter("dbo.udt_movie_position");
    }
  }
}
