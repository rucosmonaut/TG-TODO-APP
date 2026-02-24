using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace NotificationWorker.Data.Models;

public class ApplicationDbContext(
    DbContextOptions<ApplicationDbContext> options) 
    : DbContext(options)
{
    public DbSet<UserConnection> UserConnections { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ConfigureUserConnection(modelBuilder.Entity<UserConnection>());
    }

    private static void ConfigureUserConnection(
        EntityTypeBuilder<UserConnection> userConnectionEntityTypeBuilder)
    {
        userConnectionEntityTypeBuilder.HasKey(e => e.UserId);
            
        userConnectionEntityTypeBuilder
            .Property(e => e.UserId)
            .ValueGeneratedNever();
            
        userConnectionEntityTypeBuilder
            .Property(e => e.ChatId)
            .IsRequired();
            
        userConnectionEntityTypeBuilder
            .Property(e => e.Username)
            .HasMaxLength(100);
            
        userConnectionEntityTypeBuilder
            .Property(e => e.ConnectedAt)
            .HasDefaultValueSql("NOW()");
            
        userConnectionEntityTypeBuilder
            .HasIndex(e => e.ChatId)
            .IsUnique();
            
        userConnectionEntityTypeBuilder.HasIndex(e => e.Username);
    }
}