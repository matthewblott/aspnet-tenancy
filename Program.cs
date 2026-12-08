// using Finbuckle.MultiTenant.Abstractions;
using Finbuckle.MultiTenant.AspNetCore.Extensions;
using Finbuckle.MultiTenant.Extensions;
using Microsoft.Data.Sqlite;
using System.Text.RegularExpressions;

using Todos;

var builder = WebApplication.CreateBuilder(args);

// builder.Services.AddMultiTenant<AppTenant, string>()
//   .WithRouteStrategy()
//   .WithStore<SqliteTenantStore>(ServiceLifetime.Singleton, "Data Source=tenants.db");

builder.Services.AddSingleton(new SqliteTenantStore("Data Source=tenants.db"));

builder.Services.AddMultiTenant<AppTenant, string>()
    .WithRouteStrategy()
    .WithStore(ServiceLifetime.Singleton, sp => sp.GetRequiredService<SqliteTenantStore>());

var app = builder.Build();

app.UseRouting();
app.UseMultiTenant<string>();

// Provision a new tenant: register it, then create its database
// app.MapPost("/tenants/{id}", async (string id, IMultiTenantStore<AppTenant, string> store) =>
app.MapPost("/tenants/{id}", async (string id, SqliteTenantStore store) =>
{
  if (!Regex.IsMatch(id, "^[a-z0-9-]{1,32}$"))   // id becomes a filename, so keep it strict
    return Results.BadRequest("Invalid tenant id");

  var tenant = new AppTenant
  {
    Id = id,
    Identifier = id,
    Name = id,
    ConnectionString = $"Data Source={id}.db"
  };

  if (!await store.TryAddAsync(tenant))
    return Results.Conflict("Tenant already exists");

  using var db = new SqliteConnection(tenant.ConnectionString);
  db.Open();
  using var cmd = db.CreateCommand();
  cmd.CommandText = "CREATE TABLE IF NOT EXISTS Notes (Id INTEGER PRIMARY KEY, Text TEXT);";
  cmd.ExecuteNonQuery();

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

// app.MapGet("/{__tenant__}/notes", async (HttpContext ctx, SqliteTenantStore store) =>
// {
//   var mtc = ctx.GetTenantContext<AppTenant, string>();
//   var direct = await store.TryGetByIdentifierAsync("initech");
//    
//   return Results.Ok(new
//   {
//     resolved = mtc.IsResolved,
//     store = mtc.TenantInfo?.ToString(),
//     directLookupFound = direct is not null
//   });
// });

app.Run();
