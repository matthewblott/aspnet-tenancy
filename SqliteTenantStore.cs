namespace Todos;

using Microsoft.Data.Sqlite;
using Finbuckle.MultiTenant.Abstractions;

public class SqliteTenantStore(string connectionString) : IMultiTenantStore<TenantInfo<string>, string>
{
  private readonly string _connectionString = connectionString;

  public Task<bool> AddAsync(TenantInfo<string> tenantInfo, CancellationToken cancellationToken = default) =>
    throw new NotSupportedException("Tenant records are provisioned with their account.");

  public Task<bool> UpdateAsync(TenantInfo<string> tenantInfo, CancellationToken cancellationToken = default) =>
    throw new NotSupportedException("Tenant identifiers are immutable.");

  public Task<bool> RemoveAsync(string id, CancellationToken cancellationToken = default) =>
    throw new NotSupportedException("Tenant records are removed with their account.");

  public Task<bool> RemoveByIdentifierAsync(string identifier, CancellationToken cancellationToken = default) =>
    throw new NotSupportedException("Tenant records are removed with their account.");

  public async Task<IEnumerable<TenantInfo<string>>> GetAllAsync(int take, int skip, CancellationToken cancellationToken = default) =>
    throw new NotSupportedException();

  public Task<bool> TryUpdateAsync(TenantInfo<string> t) =>
    throw new NotSupportedException();

  public Task<IEnumerable<TenantInfo<string>>> GetAllAsync(int take, int skip) =>
    throw new NotSupportedException();

  public Task<IEnumerable<TenantInfo<string>>> GetAllAsync() =>
    throw new NotSupportedException();  

  public Task<IEnumerable<TenantInfo<string>>> GetAllAsync(CancellationToken cancellationToken = default) =>
    throw new NotSupportedException();

  public Task<bool> TryRemoveAsync(string identifier) =>
    throw new NotSupportedException();

  public Task<TenantInfo<string>?> TryGetAsync(string id) =>
    throw new NotSupportedException();

  public Task<TenantInfo<string>?> TryGetByIdentifierAsync(string identifier) =>
    throw new NotSupportedException();

  public Task<TenantInfo<string>?> GetAsync(string id, CancellationToken cancellationToken = default) =>
    throw new NotSupportedException();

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
