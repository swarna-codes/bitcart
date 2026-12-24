using BitCart.Api.Data;
using BitCart.Api.Endpoints;
using BitCart.Api.Models;
using BitCart.Api.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

builder.Services.AddDbContext<BitCartDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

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
}

app.Run();

public partial class Program { }