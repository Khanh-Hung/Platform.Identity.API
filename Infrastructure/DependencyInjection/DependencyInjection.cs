using Microsoft.EntityFrameworkCore;
using Platform.Application.DependencyInjection;
using Platform.Identity.API.Infrastructure.Data;
using Platform.Infrastructure.DependencyInjection;
using Platform.SystemContext.DependencyInjection;
using System.Reflection;
using Platform.BuildingBlocks.DependencyInjection;
using Platform.Infrastructure.Data;
using Platform.Identity.API.Application.Abstractions.Users;
using Platform.Identity.API.Application.Abstractions.Integrations.Wallets;
using Platform.Identity.API.Application.Features.Users.Services;
using Platform.Identity.API.Infrastructure.Keycloak;
using Platform.Identity.API.Infrastructure.Configurations;
using Platform.Identity.API.Infrastructure.Integrations.Wallets;
using Platform.Wallet.Grpc;

namespace Platform.Identity.API.Infrastructure.DependencyInjection
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddIdentityServices(this IServiceCollection services, IConfiguration configuration, Assembly assembly)
        {
            services.AddDbContext<IdentityDbContext>(options =>
                options.UseNpgsql(configuration.GetConnectionString("DefaultConnection")));

            services.AddScoped<BaseDbContext>(sp => sp.GetRequiredService<IdentityDbContext>());

            services.AddBuildingBlocks();
            services.AddApplication(assembly);
            services.AddSystemContext();
            services.AddScoped<IUserReadService, UserReadService>();
            services.AddOptions<WalletClientOptions>()
                .Bind(configuration.GetSection("Integrations:Wallet"))
                .Validate(options => !string.IsNullOrWhiteSpace(options.Address), "Integrations:Wallet:Address is required.")
                .ValidateOnStart();
            services.AddGrpcClient<WalletIntegration.WalletIntegrationClient>((sp, options) =>
            {
                var walletOptions = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<WalletClientOptions>>().Value;
                options.Address = new Uri(walletOptions.Address);
            });
            services.AddScoped<IWalletClient, WalletClient>();
            services.Configure<KeycloakAdminOptions>(configuration.GetSection(KeycloakAdminOptions.SectionName));
            services.AddHttpClient<IKeycloakAdminClient, KeycloakAdminClient>((sp, client) =>
            {
                var options = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<KeycloakAdminOptions>>().Value;
                client.BaseAddress = new Uri(options.BaseUrl.TrimEnd('/'));
            });

            services.AddInfrastructure(configuration);
            return services;
        }
    }
}
