using Microsoft.EntityFrameworkCore;
using ReviewWeather.Domain.Entities;

namespace ReviewWeather.Infrastructure
{
    public class ReviewWeatherDbContext(DbContextOptions<ReviewWeatherDbContext> options) : DbContext(options)
    {
        public DbSet<User> Users { get; set; }
        public DbSet<PullRequest> PullRequests { get; set; }
        public DbSet<Repository> Repositories { get; set; }
        public DbSet<Review> Reviews { get; set; }
        public DbSet<SyncRun> SyncRuns { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Review>()
                .Property(r => r.Id)
                .ValueGeneratedNever();

            modelBuilder.Entity<Review>()
                .HasOne(r => r.PullRequest)
                .WithMany(p => p.Reviews)
                .HasForeignKey(r => r.PullRequestId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Review>()
                .HasOne(r => r.Reviewer)
                .WithMany(u => u.Reviews)
                .HasForeignKey(r => r.ReviewerId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<PullRequest>()
                .Property(p => p.Id)
                .ValueGeneratedNever();

            modelBuilder.Entity<PullRequest>()
                .HasOne(p => p.Repository)
                .WithMany(r => r.PullRequests)
                .HasForeignKey(p => p.RepositoryId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<PullRequest>()
                .HasOne(p => p.Author)
                .WithMany(u => u.AuthoredPullRequests)
                .HasForeignKey(p => p.AuthorId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<SyncRun>()
                .HasOne(s => s.Repository)
                .WithMany(r => r.SyncRuns)
                .HasForeignKey(s => s.RepositoryId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<User>()
                .Property(u => u.Id)
                .ValueGeneratedNever();

            modelBuilder.Entity<Repository>()
                .Property(r => r.Id)
                .ValueGeneratedNever();

            modelBuilder.Entity<PullRequest>().HasIndex(pr => new { pr.RepositoryId, pr.Number }).IsUnique();
            modelBuilder.Entity<Repository>().HasIndex(r => new { r.Owner, r.Name }).IsUnique();

            // Not unique: people can rename their account, and someone else can then take the old login.
            // The ID is what identifies a user.
            modelBuilder.Entity<User>().HasIndex(u => u.Login);
        }
    }
}
