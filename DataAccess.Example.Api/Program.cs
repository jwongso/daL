using DataAccess.Core.Configuration;
using DataAccess.Example.Api.Configuration;
using DataAccess.Example.Api.Services;

var builder = WebApplication.CreateBuilder(args);

// Initialize Dapper to handle snake_case columns
DapperConfiguration.Initialize();

// Add services to the container.
builder.Services.AddControllers();
builder.Services.AddScoped<IBenchmarkService, BenchmarkService>();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
    {
        Title = "Medical Device DataAccess Example API",
        Version = "v1",
        Description = "A demonstration of database-agnostic data access patterns with medical IoT devices"
    });
});

// Add Data Access with provider from configuration
builder.Services.AddDataAccess(builder.Configuration);

// IMPORTANT: Also register all providers for benchmarking
builder.Services.AddAllDataAccessProvidersForBenchmark(builder.Configuration);

// Add CORS for development
builder.Services.AddCors(options =>
{
    options.AddPolicy("Development",
        policy => policy.AllowAnyOrigin()
            .AllowAnyMethod()
            .AllowAnyHeader());
});

// Add health checks
builder.Services.AddHealthChecks();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "Medical Device DataAccess Example API v1");
        c.RoutePrefix = "swagger";
    });
    app.UseCors("Development");
}

app.UseHttpsRedirection();
app.UseDefaultFiles(); // Serves index.html as default
app.UseStaticFiles();  // Serves static files from wwwroot
app.UseAuthorization();

// Map health check endpoint
app.MapHealthChecks("/health");

// Map controllers
app.MapControllers();

// Root endpoint - redirect to benchmark dashboard
app.MapGet("/", () => Results.Redirect("/index.html"));

app.Run();

// Make the Program class accessible for testing
public partial class Program { }
