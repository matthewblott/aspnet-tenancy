using Finbuckle.MultiTenant.Abstractions;
using Finbuckle.MultiTenant.AspNetCore.Extensions;
using Finbuckle.MultiTenant.Extensions;
using Microsoft.Data.Sqlite;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddMultiTenant<AppTenant, string>()
  .WithRouteStrategy()
  .WithConfigurationStore();

var app = builder.Build();

app.UseRouting();
app.UseMultiTenant<string>();

app.MapGet("/{__tenant__}/notes", (HttpContext ctx) =>
{
  var tenant = ctx.GetTenantContext<AppTenant, string>().TenantInfo;

  if (tenant is null) return Results.BadRequest("Unknown tenant");

  using var db = new SqliteConnection(tenant.ConnectionString);

  db.Open();

  using var cmd = db.CreateCommand();

  cmd.CommandText = """
    CREATE TABLE IF NOT EXISTS Notes (Id INTEGER PRIMARY KEY, Text TEXT);
    INSERT INTO Notes (Text) VALUES ($t);
    SELECT Id, Text FROM Notes;
    """;

  cmd.Parameters.AddWithValue("$t", $"Hello from {tenant.Name}");

  var rows = new List<object>();
  using var r = cmd.ExecuteReader();
  while (r.Read()) rows.Add(new { Id = r.GetInt64(0), Text = r.GetString(1) });
  return Results.Ok(new { tenant = tenant.Identifier, rows });
});

app.Run();

public class AppTenant : TenantInfo<string>
{
  public string? ConnectionString { get; set; }
  public string Name { get; init; } = "Private Notes";
}
