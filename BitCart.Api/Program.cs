using BitCart.Api.Data;
using BitCart.Api.Endpoints;
using BitCart.Api.Models;
using BitCart.Api.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

//builder.Services.AddDbContext<BitCartDbContext>(options =>
//    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));
var dbProvider = builder.Configuration["DatabaseProvider"] ?? "SqlServer";
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");

builder.Services.AddDbContext<BitCartDbContext>(options =>
{
    if (dbProvider.Equals("Sqlite", StringComparison.OrdinalIgnoreCase))
    {
        options.UseSqlite(connectionString);
    }
    else
    {
        options.UseSqlServer(connectionString);
    }
});

builder.Services.AddScoped<CartService>();
builder.Services.AddScoped<OrderService>();

builder.Services.AddIdentityApiEndpoints<ApplicationUser>()
    .AddEntityFrameworkStores<BitCartDbContext>();

builder.Services.AddAuthorization();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "BitCart v1");
    });
}
app.UseHttpsRedirection();

app.MapGet("/", () => "Welcome to BitCart API!");

app.MapProductEndpoints();
app.MapCartEndpoints();

app.UseAuthentication();
app.UseAuthorization();

app.MapOrderEndpoints();

app.MapIdentityApi<ApplicationUser>();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<BitCartDbContext>();
    if (db.Database.IsSqlServer())
    {
        db.Database.Migrate();

        var seedFolder = Path.Combine(AppContext.BaseDirectory, "SeedData");
        if (Directory.Exists(seedFolder))
        {
            foreach (var file in Directory.GetFiles(seedFolder, "*.sql").OrderBy(f => f))
            {
                var sql = File.ReadAllText(file);
                if (!string.IsNullOrWhiteSpace(sql))
                {
                    db.Database.ExecuteSqlRaw(sql);
                }
            }
        }
    }
    else if (db.Database.IsSqlite())
    {
        if (!app.Environment.IsEnvironment("Testing"))
        {
            var dataDir = Path.Combine(AppContext.BaseDirectory, "data");
            Directory.CreateDirectory(dataDir);

            db.Database.EnsureCreated();

            if (!db.Products.Any())
            {
                var seedFile = Path.Combine(AppContext.BaseDirectory, "SeedData", "MasterData.sql");
                if (File.Exists(seedFile))
                {
                    var rawSql = File.ReadAllText(seedFile);
                    var sqliteInsert = rawSql
                        .Replace("IF NOT EXISTS (SELECT 1 FROM [Products])\r\nBEGIN", "")
                        .Replace("IF NOT EXISTS (SELECT 1 FROM [Products])\nBEGIN", "")
                        .Replace("END", "")
                        .Replace("INSERT INTO [Products]", "INSERT OR IGNORE INTO [Products]")
                        .Replace(", N'", ", '")
                        .Replace("(N'", "('");

                    db.Database.ExecuteSqlRaw(sqliteInsert);
                }
            }
        }
    }
}

app.Run();

public partial class Program { }