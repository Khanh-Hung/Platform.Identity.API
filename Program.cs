using Platform.Application.DependencyInjection;
using Platform.Api.Extensions;
using Platform.Identity.API.Infrastructure.Data;
using Platform.Identity.API.Infrastructure.DependencyInjection;
using Platform.Identity.API.Presentation.Grpc;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplication(typeof(Program).Assembly);
builder.Services.AddIdentityInfrastructure(builder.Configuration);
builder.Services.AddControllers();
builder.Services.AddGrpc();
builder.Services.AddPlatformRuntime();
builder.Services.AddPlatformAuthentication(builder.Configuration);
builder.Services.AddPlatformSwaggerJwt("Platform Identity API");

var app = builder.Build();

await app.ApplyMigrationsAsync<IdentityDbContext>();

app.UsePlatformRuntime();
app.UseHttpsRedirection();
app.UsePlatformSwagger();
app.UsePlatformAuthentication();

app.MapControllers();
app.MapGrpcService<IdentityIntegrationService>();

app.Run();

