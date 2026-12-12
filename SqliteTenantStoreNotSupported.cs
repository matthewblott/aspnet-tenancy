namespace Todos;

using Finbuckle.MultiTenant.Abstractions;

public partial class SqliteTenantStore
{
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
}
