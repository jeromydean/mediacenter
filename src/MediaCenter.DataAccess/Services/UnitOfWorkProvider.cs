using System.Diagnostics;
using MediaCenter.Common;
using System.Configuration;
using Microsoft.Data.SqlClient;

namespace MediaCenter.DataAccess.Services
{
  public class UnitOfWorkProvider : IUnitOfWorkProvider
  {
    public async Task<TReturn> ExecuteAsync<TReturn>(Func<SqlConnection, Task<TReturn>> work)
    {
      TReturn returnValue;
      string connectionString = ConfigurationManager.ConnectionStrings["ConnectionString"].ConnectionString;

      using (SqlConnection con = new SqlConnection(connectionString))
      {
        SearchDiagnostics.Write("SQL connection opening.");
        var connectionTimer = Stopwatch.StartNew();

        try
        {
          await con.OpenAsync();

          connectionTimer.Stop();
          SearchDiagnostics.Write($"SQL connection opened in {connectionTimer.ElapsedMilliseconds} ms.");

          returnValue = await work(con);
          await con.CloseAsync();
        }
        catch (Exception e)
        {
          if (connectionTimer.IsRunning)
          {
            SearchDiagnostics.Write($"SQL connection failed after {connectionTimer.ElapsedMilliseconds} ms: {e.Message}");
          }

          Console.WriteLine(e);
          throw;
        }
      }

      return returnValue;
    }
  }
}