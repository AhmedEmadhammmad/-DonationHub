using DonationHub.Api;
using DonationHub.Api.Extensions;
using DonationHub.Application;
using DonationHub.Application.Common.Options;
using DonationHub.Infrastructure;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddApiServices(builder.Configuration)
    .AddApplicationServices()
    .AddInfrastructureServices(builder.Configuration);

var app = builder.Build();

app.UseExceptionHandler();
app.UseRequestLocalization();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference(options =>
    {
        options.WithTitle("DonationHub API - Sprint 3")
               .AddDocument("v1", "DonationHub API v1")
               .EnablePersistentAuthentication()
               .AddHttpAuthentication("Bearer", auth => auth.WithToken(string.Empty));
    });
    app.MapGet("/", () => Results.Redirect("/scalar/v1"));
}

app.UseHttpsRedirection();
app.UseCors(CorsOptions.PolicyName);
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapControllers();

await app.SeedAdminUserAsync();
await app.SeedDefaultCategoriesAsync();
await app.SeedDevelopmentDataAsync();

app.Run();
