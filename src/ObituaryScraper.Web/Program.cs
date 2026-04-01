using Microsoft.EntityFrameworkCore;
using ObituaryScraper.Domain.Interfaces;
using ObituaryScraper.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorPages();

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found. Set it via user secrets.");

builder.Services.AddDbContext<ObituaryDbContext>(options =>
    options.UseSqlServer(connectionString));

builder.Services.AddScoped<IObituaryRepository, ObituaryRepository>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.MapRazorPages();

app.Run();
