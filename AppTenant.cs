namespace Todos;

using Finbuckle.MultiTenant.Abstractions;

public class AppTenant : TenantInfo<string>
{
  public string? ConnectionString { get; set; }
  public string Name { get; init; } = "Private Notes";
}

