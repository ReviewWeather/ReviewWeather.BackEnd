using Microsoft.Extensions.DependencyInjection;
using ReviewWeather.Application.Interfaces;
using ReviewWeather.Application.Services;

namespace ReviewWeather.Application
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddApplication(this IServiceCollection services)
        {
            services.AddScoped<IRepositoryService, RepositoryService>();
            services.AddScoped<ISyncService, SyncService>();
            services.AddScoped<ISyncAllService, SyncAllService>();

            return services;
        }
    }
}
