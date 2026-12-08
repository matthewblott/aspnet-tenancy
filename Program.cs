using Finbuckle.MultiTenant.AspNetCore.Extensions;
using Finbuckle.MultiTenant.Extensions;
using Microsoft.Data.Sqlite;
using System.Text.RegularExpressions;

using Todos;

var builder = WebApplication.CreateBuilder(args);

var appFolder = Directory.GetCurrentDirectory();
var storagePath = Path.Combine(appFolder, "storage");
var databasePath = Path.Combine(storagePath, "tenants.sqlite3");
var connectionString = $"Data Source={databasePath}";

builder.Services.AddSingleton(new SqliteTenantStore(connectionString));

builder.Services.AddMultiTenant<AppTenant, string>()
  .WithRouteStrategy()
  .WithStore(ServiceLifetime.Singleton, sp => sp.GetRequiredService<SqliteTenantStore>());

var app = builder.Build();

app.UseRouting();
app.UseMultiTenant<string>();

// Provision a new tenant: register it, then create its database
app.MapPost("/tenants/{id}", async (string id, SqliteTenantStore store) =>
{
  if (!Regex.IsMatch(id, "^[a-z0-9-]{1,32}$"))   // id becomes a filename, so keep it strict
    return Results.BadRequest("Invalid tenant id");

  var tenant = new AppTenant
  {
    Id = id,
    Identifier = id,
    Name = id,
    ConnectionString = $"Data Source=storage/{id}.sqlite3"
  };

  if (!await store.TryAddAsync(tenant))
    return Results.Conflict("Tenant already exists");

  var sourceFile = Path.Combine(storagePath, "notes.sqlite3");
  var destinationFile = Path.Combine(storagePath, $"{id}.sqlite3");

  File.Copy(sourceFile, destinationFile);

  return Results.Created($"/{id}/notes", new { tenant = id });
});

app.MapGet("/{__tenant__}/notes", (HttpContext ctx) =>
{
  var tenant = ctx.GetTenantContext<AppTenant, string>().TenantInfo;

  if (tenant is null) return Results.BadRequest("Unknown tenant");

  using var db = new SqliteConnection(tenant.ConnectionString);

  db.Open();

  using var cmd = db.CreateCommand();

  cmd.CommandText = """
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
