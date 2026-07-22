using Application.DependencyInjection;
using Api.Extensions;
using Identity.API.Infrastructure.Data;
using Identity.API.Infrastructure.DependencyInjection;
using Identity.API.Presentation.Grpc;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplication(typeof(Program).Assembly);
builder.Services.AddIdentityInfrastructure(builder.Configuration);
builder.Services.AddControllers();
builder.Services.AddGrpc();
builder.Services.AddRuntime();
builder.Services.AddAuthentication(builder.Configuration);
builder.Services.AddSwaggerJwt("Identity API");

var app = builder.Build();

await app.ApplyMigrationsAsync<IdentityDbContext>();

app.UseRuntime();
app.UseHttpsRedirection();
app.UseSwagger();
app.UseAuthenticationAndAuthorization();

app.MapControllers();
app.MapGrpcService<IdentityIntegrationService>();

app.Run();

