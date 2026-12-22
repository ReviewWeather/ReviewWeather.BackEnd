using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ReviewWeather.Application.Interfaces;
using ReviewWeather.Application.Services;

namespace ReviewWeather.Application
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddApplication(
            this IServiceCollection services,
            IConfiguration config)
        {
            services.AddScoped<IRepositoryService, RepositoryService>();
            services.AddScoped<ISyncService, SyncService>();
            return services;
        }
    }
}
