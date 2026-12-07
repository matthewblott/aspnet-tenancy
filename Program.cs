using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Serialization;
using Dapper;
using Finbuckle.MultiTenant.Abstractions;
using Finbuckle.MultiTenant.AspNetCore.Extensions;
using Finbuckle.MultiTenant.AspNetCore.Strategies;
using Finbuckle.MultiTenant.Extensions;
using Finbuckle.MultiTenant.Stores;
using Microsoft.Data.Sqlite;

[module: DapperAot]

TenantInfo[] tenants =
[
  new() { Id = "acme", Identifier = "acme" },
  new() { Id = "globex", Identifier = "globex" }
];

var builder = WebApplication.CreateSlimBuilder(args);

builder.Services.ConfigureHttpJsonOptions(o =>
  o.SerializerOptions.TypeInfoResolverChain.Insert(0, AppJson.Default));

AddTenancy(builder.Services, tenants);

var app = builder.Build();

app.UseMultiTenant();

// Finbuckle creates these by reflection, so stop the AOT trimmer removing their constructors
[DynamicDependency(DynamicallyAccessedMemberTypes.PublicConstructors, typeof(HeaderStrategy))]
[DynamicDependency(DynamicallyAccessedMemberTypes.PublicConstructors, typeof(InMemoryStore<TenantInfo>))]
static void AddTenancy(IServiceCollection services, TenantInfo[] tenants) =>
  services.AddMultiTenant<TenantInfo>()
    .WithHeaderStrategy("X-Tenant")
    .WithInMemoryStore(o => { foreach (var t in tenants) o.Tenants.Add(t); });

// One database file per tenant
static SqliteConnection Open(TenantInfo tenant) => new($"Data Source=data/{tenant.Id}.db");

Directory.CreateDirectory("data");

foreach (var tenant in tenants)
{
  using var db = Open(tenant);

  db.Execute("""
    CREATE TABLE IF NOT EXISTS todos (
      id    INTEGER PRIMARY KEY,
      title TEXT NOT NULL,
      done  INTEGER NOT NULL DEFAULT 0
    )
    """);
}

var todos = app.MapGroup("/todos").AddEndpointFilter(async (context, next) =>
  context.HttpContext.GetTenantInfo<TenantInfo>() is null
    ? Results.NotFound()
    : await next(context));

todos.MapGet("/", async (HttpContext http) =>
{
  await using var db = Open(http.GetTenantInfo<TenantInfo>()!);
  var rows = await db.QueryAsync<Todo>("SELECT id, title, done FROM todos");
  return rows.ToList();
});

todos.MapPost("/", async (NewTodo input, HttpContext http) =>
{
  await using var db = Open(http.GetTenantInfo<TenantInfo>()!);
  return await db.QuerySingleAsync<Todo>(
    "INSERT INTO todos (title) VALUES (@Title) RETURNING id, title, done",
    new { input.Title });
});

app.Run();

public class Todo
{
  public long Id { get; set; }
  public string Title { get; set; } = "";
  public bool Done { get; set; }
}

public record NewTodo(string Title);

[JsonSerializable(typeof(Todo))]
[JsonSerializable(typeof(List<Todo>))]
[JsonSerializable(typeof(NewTodo))]
internal partial class AppJson : JsonSerializerContext;
