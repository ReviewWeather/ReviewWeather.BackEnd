using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Octokit;
using ReviewWeather.Application.Interfaces;
using ReviewWeather.Infrastructure.Common;
using ReviewWeather.Infrastructure.GitHubAPI;

namespace ReviewWeather.Infrastructure
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddInfrastructure(
            this IServiceCollection services,
            IConfiguration config)
        {
            var connectionString = GetRequired(config, "ConnectionStrings:defaultConnection");
            services.AddDbContext<ReviewWeatherDbContext>(options => options.UseNpgsql(connectionString));

            services.AddScoped<IRepository, EfRepository>();

            var github = new GitHubClient(new ProductHeaderValue("ReviewWeather"))
            {
                Credentials = new Credentials(GetRequired(config, "GitHub:Token"))
            };

            services.AddSingleton<IGitHubClient>(github);
            services.AddScoped<IGitHubGateway, OctokitGitHubGateway>();

            return services;
        }

        /// <summary>Stops the app at startup, with a clear message, when a setting is missing or empty.</summary>
        private static string GetRequired(IConfiguration config, string key)
        {
            var value = config[key];

            return string.IsNullOrWhiteSpace(value)
                ? throw new InvalidOperationException($"The setting '{key}' is not configured.")
                : value;
        }
    }
}
