namespace Todos;

using Microsoft.Data.Sqlite;
using Finbuckle.MultiTenant.Abstractions;

public class SqliteTenantStore : IMultiTenantStore<AppTenant, string>
{
  public Task<bool> AddAsync(AppTenant tenantInfo, CancellationToken cancellationToken = default) =>
      throw new NotSupportedException("Tenant records are provisioned with their account.");

  public Task<bool> UpdateAsync(AppTenant tenantInfo, CancellationToken cancellationToken = default) =>
      throw new NotSupportedException("Tenant identifiers are immutable.");

  public Task<bool> RemoveAsync(string id, CancellationToken cancellationToken = default) =>
      throw new NotSupportedException("Tenant records are removed with their account.");

  public Task<bool> RemoveByIdentifierAsync(string identifier, CancellationToken cancellationToken = default) =>
      throw new NotSupportedException("Tenant records are removed with their account.");

  // Todo
  public Task<AppTenant?> GetByIdentifierAsync(string identifier, CancellationToken cancellationToken = default) =>
      FindAsync(identifier, cancellationToken);

  public Task<AppTenant?> GetAsync(string id, CancellationToken cancellationToken = default) =>
      FindAsync(id, cancellationToken);

  public Task<IEnumerable<AppTenant>> GetAllAsync(CancellationToken cancellationToken = default) =>
      GetAllAsync(int.MaxValue, 0, cancellationToken);

  public async Task<IEnumerable<AppTenant>> GetAllAsync(
      int take,
      int skip,
      CancellationToken cancellationToken = default)
  {
    throw new NotSupportedException();
  }

  // Todo
  // private async Task<AppTenant?> FindAsync(
  //     string value,
  //     CancellationToken cancellationToken)
  // {
  //   throw new NotSupportedException();
  // }

  private async Task<AppTenant?> FindAsync(string value, CancellationToken cancellationToken)
  {
    await using var db = new SqliteConnection(_cs);
    await db.OpenAsync(cancellationToken);

    await using var cmd = db.CreateCommand();
    cmd.CommandText = "SELECT Id, Identifier, Name, ConnectionString FROM Tenants WHERE Identifier = $v";
    cmd.Parameters.AddWithValue("$v", value);

    await using var r = await cmd.ExecuteReaderAsync(cancellationToken);
    if (!await r.ReadAsync(cancellationToken)) return null;

    return new AppTenant
    {
      Id = r.GetString(0),
      Identifier = r.GetString(1),
      Name = r.IsDBNull(2) ? null : r.GetString(2),
      ConnectionString = r.IsDBNull(3) ? null : r.GetString(3)
    };
  }

  private readonly string _cs;

  public SqliteTenantStore(string connectionString)
  {
    _cs = connectionString;
    using var db = Open();
    Exec(db, """
      CREATE TABLE IF NOT EXISTS Tenants (
        Id TEXT PRIMARY KEY,
        Identifier TEXT NOT NULL UNIQUE,
        Name TEXT,
        ConnectionString TEXT
      );
      """);
  }

  public Task<bool> TryAddAsync(AppTenant t)
  {
    try
    {
      using var db = Open();
      Exec(db, "INSERT INTO Tenants VALUES ($id, $ident, $name, $cs)", t);
      return Task.FromResult(true);
    }
    catch (SqliteException e) when (e.SqliteErrorCode == 19) // constraint violation
    {
      return Task.FromResult(false);
    }
  }

  public Task<bool> TryUpdateAsync(AppTenant t)
  {
    using var db = Open();
    var n = Exec(db, "UPDATE Tenants SET Identifier=$ident, Name=$name, ConnectionString=$cs WHERE Id=$id", t);
    return Task.FromResult(n > 0);
  }

  public Task<bool> TryRemoveAsync(string identifier)
  {
    using var db = Open();
    using var cmd = db.CreateCommand();
    cmd.CommandText = "DELETE FROM Tenants WHERE Identifier = $ident";
    cmd.Parameters.AddWithValue("$ident", identifier);
    return Task.FromResult(cmd.ExecuteNonQuery() > 0);
  }

  public Task<AppTenant?> TryGetAsync(string id) =>
      Task.FromResult(Query("WHERE Id=$v", id).FirstOrDefault());

  public Task<AppTenant?> TryGetByIdentifierAsync(string identifier) =>
      Task.FromResult(Query("WHERE Identifier=$v", identifier).FirstOrDefault());

  public Task<IEnumerable<AppTenant>> GetAllAsync() =>
      Task.FromResult<IEnumerable<AppTenant>>(Query("", null).ToList());

  public Task<IEnumerable<AppTenant>> GetAllAsync(int take, int skip) =>
      Task.FromResult<IEnumerable<AppTenant>>(Query("LIMIT $take OFFSET $skip", null, take, skip).ToList());

  // --- helpers ---
  private SqliteConnection Open()
  {
    var db = new SqliteConnection(_cs);
    db.Open();
    return db;
  }

  private static int Exec(SqliteConnection db, string sql, AppTenant? t = null)
  {
    using var cmd = db.CreateCommand();
    cmd.CommandText = sql;
    if (t is not null)
    {
      cmd.Parameters.AddWithValue("$id", t.Id ?? (object)DBNull.Value);
      cmd.Parameters.AddWithValue("$ident", t.Identifier ?? (object)DBNull.Value);
      cmd.Parameters.AddWithValue("$name", t.Name ?? (object)DBNull.Value);
      cmd.Parameters.AddWithValue("$cs", t.ConnectionString ?? (object)DBNull.Value);
    }
    return cmd.ExecuteNonQuery();
  }

  private IEnumerable<AppTenant> Query(string clause, string? value, int take = 0, int skip = 0)
  {
    using var db = Open();
    using var cmd = db.CreateCommand();
    cmd.CommandText = "SELECT Id, Identifier, Name, ConnectionString FROM Tenants " + clause;
    if (value is not null) cmd.Parameters.AddWithValue("$v", value);
    if (take > 0) { cmd.Parameters.AddWithValue("$take", take); cmd.Parameters.AddWithValue("$skip", skip); }

    using var r = cmd.ExecuteReader();
    while (r.Read())
      yield return new AppTenant
      {
        Id = r.GetString(0),
        Identifier = r.GetString(1),
        Name = r.IsDBNull(2) ? null : r.GetString(2),
        ConnectionString = r.IsDBNull(3) ? null : r.GetString(3)
      };
  }
}
