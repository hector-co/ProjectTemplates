using [[ApplicationName]].DataAceess;
using [[ApplicationName]].[[ModuleName]].Infrastructure;
using [[ApplicationName]].[[ModuleName]].WebApi;
using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Scalar.AspNetCore;
using Serilog;
using Shared.Application.ExceptionHandling;
using Shared.Infrastructure;
using Shared.Infrastructure.DataAccess;

var builder = WebApplication.CreateBuilder(args);
builder.Host.UseSerilog((ctx, cfg) =>
{
    cfg.ReadFrom.Configuration(ctx.Configuration);
});
builder.Services.AddOpenApi();
var connectionString = builder.Configuration.GetConnectionString("[[ApplicationName]]");
builder.Services.AddDbContext<[[ApplicationName]]Context>(options =>
{
	if (string.IsNullOrWhiteSpace(connectionString))
		options.UseInMemoryDatabase("[[ApplicationName]]Example");
	else
		options.UseNpgsql(connectionString);
});
builder.Services.AddScoped<IDbContext>(provider => provider.GetRequiredService<[[ApplicationName]]Context>());
builder.Services.AddSharedInfrastructure();
builder.Services.Add[[ModuleName]]Infrastructure();

var app = builder.Build();
if (!string.IsNullOrWhiteSpace(connectionString) && app.Configuration.GetValue<bool>("[[ApplicationName]]:InitializeDatabase"))
{
	await using var scope = app.Services.CreateAsyncScope();
	await scope.ServiceProvider.GetRequiredService<IDbContext>().Database.EnsureCreatedAsync();
}

app.UseSerilogRequestLogging();

app.UseMiddleware<ExceptionHandlerMiddleware>();
if (app.Environment.IsDevelopment())
{
	app.MapOpenApi();
	app.MapScalarApiReference();
}
app.Map[[ModuleName]]Endpoints();

app.Run();

public partial class Program { }