namespace Todos;

using Microsoft.Data.Sqlite;
using Finbuckle.MultiTenant.Abstractions;

public partial class SqliteTenantStore(string connectionString) : IMultiTenantStore<TenantInfo<string>, string>
{
  private readonly string _connectionString = connectionString;

  public Task<TenantInfo<string>?> GetByIdentifierAsync(string identifier, CancellationToken cancellationToken = default) =>
    FindAsync(identifier, cancellationToken);

  public Task<bool> TryAddAsync(TenantInfo<string> t)
  {
    try
    {
      using var db = Open();
      Exec(db, "INSERT INTO Tenants VALUES ($id, $ident)", t);
      return Task.FromResult(true);
    }
    catch (SqliteException e) when (e.SqliteErrorCode == 19) // constraint violation
    {
      return Task.FromResult(false);
    }
  }

  private async Task<TenantInfo<string>?> FindAsync(string value, CancellationToken cancellationToken)
  {
    await using var db = new SqliteConnection(_connectionString);
    await db.OpenAsync(cancellationToken);

    await using var cmd = db.CreateCommand();
    cmd.CommandText = "SELECT Id, Identifier FROM Tenants WHERE Identifier = $v";
    cmd.Parameters.AddWithValue("$v", value);

    await using var r = await cmd.ExecuteReaderAsync(cancellationToken);
    if (!await r.ReadAsync(cancellationToken)) return null;

    return new TenantInfo<string>
    {
      Id = r.GetString(0),
      Identifier = r.GetString(1),
    };
  }

  // --- helpers ---
  private SqliteConnection Open()
  {
    var db = new SqliteConnection(_connectionString);
    db.Open();
    return db;
  }

  private static int Exec(SqliteConnection db, string sql, TenantInfo<string>? t = null)
  {
    using var cmd = db.CreateCommand();
    cmd.CommandText = sql;
    if (t is not null)
    {
      cmd.Parameters.AddWithValue("$id", t.Id ?? (object)DBNull.Value);
      cmd.Parameters.AddWithValue("$ident", t.Identifier ?? (object)DBNull.Value);
    }
    return cmd.ExecuteNonQuery();
  }
}
