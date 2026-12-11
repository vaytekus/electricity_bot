using ElecticityBot.App.Domain;
using Microsoft.EntityFrameworkCore;

namespace ElecticityBot.App.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Schedule> Schedules => Set<Schedule>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(entity => {
            entity.ToTable("users");

            entity.HasKey(u => u.Id);
            entity.Property(u => u.Id).ValueGeneratedOnAdd();

            entity.HasIndex(u => u.TelegramChatId).IsUnique();

            entity.Property(u => u.CreatedAt).ValueGeneratedOnAdd();
        });

        modelBuilder.Entity<Schedule>(entity => {
            entity.ToTable("schedules");

            entity.HasKey(s => s.Id);
            entity.Property(s => s.Id).ValueGeneratedOnAdd();

            entity.HasIndex(s => new {s.QueueId, s.Date}).IsUnique();
        });
    }
}
