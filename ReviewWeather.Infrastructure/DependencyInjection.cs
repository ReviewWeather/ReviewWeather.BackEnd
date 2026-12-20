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
            services.AddDbContext<ReviewWeatherDbContext>(options =>
                options.UseNpgsql(config.GetConnectionString("defaultConnection")));

            services.AddScoped<IRepository, EfRepository>();

            var token = config["GitHub:Token"]
                        ?? throw new InvalidOperationException("Github token is not configured");

            GitHubClient github = new GitHubClient(new ProductHeaderValue("ReviewWeather"));
            github.Credentials = new Credentials(token);

            services.AddSingleton<IGitHubClient>(github);

            services.AddScoped<IGitHubGateway, OctokitGitHubGateway>();

           
            return services;
        }
    }
}
