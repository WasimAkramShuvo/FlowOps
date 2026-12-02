using FlowOps.API.ExceptionHandling;
using FlowOps.Application.Services;
using FlowOps.Infrastructure;
using FlowOps.Infrastructure.Identity;

var builder = WebApplication.CreateBuilder(args);

// Infrastructure
builder.Services.AddInfrastructure(builder.Configuration);

// Application Services
builder.Services.AddScoped<WorkItemService>();

// Controllers
builder.Services.AddControllers();

// Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Global Exception Handling
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

var app = builder.Build();

// Seed Identity roles
if (!app.Environment.IsEnvironment("Testing"))
{
    await IdentitySeeder.SeedRolesAsync(app.Services);
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();

    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint(
            "/swagger/v1/swagger.json",
            "FlowOps API v1");

        options.DocumentTitle = "FlowOps API";
    });
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.UseExceptionHandler();

//if (app.Environment.IsDevelopment())
//{
//    app.MapGet("/api/test/error", () =>
//    {
//        throw new InvalidOperationException(
//            "Testing global exception handling");
//    });
//}

app.Run();

public partial class Program { }
