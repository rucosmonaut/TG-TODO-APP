using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Api.Data.Models;

public class ApplicationDbContext
    : DbContext
{
    public ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options) 
        : base(options)
    {
    }

    public DbSet<TaskItem> Tasks { get; set; }
    
    public DbSet<ApplicationUser> ApplicationUsers { get; set; }
    
    public DbSet<TelegramUser> TelegramUsers { get; set; }
    
    public DbSet<ConnectionToken> ConnectionTokens { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ConfigureTaskItem(modelBuilder.Entity<TaskItem>());
        
        ConfigureApplicationUser(modelBuilder.Entity<ApplicationUser>());
        
        ConfigureConnectionTokens(modelBuilder.Entity<ConnectionToken>());
    }

    private static void ConfigureTaskItem(
        EntityTypeBuilder<TaskItem> taskItemEntityTypeBuilder)
    {
        taskItemEntityTypeBuilder.HasKey(e => e.Id);

        taskItemEntityTypeBuilder
            .Property(e => e.Title)
            .IsRequired()
            .HasMaxLength(200);

        taskItemEntityTypeBuilder
            .Property(e => e.Description)
            .HasMaxLength(1000);

        taskItemEntityTypeBuilder
            .Property(e => e.State)
            .HasConversion<int>();

        taskItemEntityTypeBuilder
            .Property(e => e.CreatedAt)
            .HasDefaultValueSql("NOW()");

        taskItemEntityTypeBuilder.HasIndex(e => e.State);
        
        taskItemEntityTypeBuilder.HasIndex(e => e.UserId);

        taskItemEntityTypeBuilder
            .HasOne(e => e.ApplicationUser)
            .WithMany(u => u.Tasks)
            .HasForeignKey(e => e.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }

    private static void ConfigureApplicationUser(
        EntityTypeBuilder<ApplicationUser> applicationUserEntityTypeBuilder)
    {
        applicationUserEntityTypeBuilder.HasKey(e => e.Id);

        applicationUserEntityTypeBuilder
            .Property(e => e.Username)
            .IsRequired()
            .HasMaxLength(50);

        applicationUserEntityTypeBuilder
            .Property(e => e.Email)
            .IsRequired()
            .HasMaxLength(100);

        applicationUserEntityTypeBuilder
            .Property(e => e.TelegramUsername)
            .HasMaxLength(50);

        applicationUserEntityTypeBuilder
            .HasIndex(e => e.Username)
            .IsUnique();
        
        applicationUserEntityTypeBuilder
            .HasIndex(e => e.Email)
            .IsUnique();
        
        applicationUserEntityTypeBuilder
            .HasOne(e => e.TelegramConnection)
            .WithOne(e => e.ApplicationUser)
            .HasForeignKey<TelegramUser>(e => e.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }

    private static void ConfigureTelegramUser(
        EntityTypeBuilder<TelegramUser> telegramUserEntityTypeBuilder)
    {
        telegramUserEntityTypeBuilder.HasKey(e => e.Id);
            
        telegramUserEntityTypeBuilder
            .Property(e => e.ChatId)
            .IsRequired();
            
        telegramUserEntityTypeBuilder
            .Property(e => e.UserId)
            .IsRequired();
            
        telegramUserEntityTypeBuilder.HasIndex(e => e.ChatId).IsUnique();
        telegramUserEntityTypeBuilder.HasIndex(e => e.UserId).IsUnique();
    }
    
    private static void ConfigureConnectionTokens(EntityTypeBuilder<ConnectionToken> entity)
    {
        entity.HasKey(e => e.Id);
    
        entity
            .Property(e => e.Token)
            .IsRequired()
            .HasMaxLength(100);
    
        entity
            .HasIndex(e => e.Token)
            .IsUnique();
    
        entity
            .Property(e => e.CreatedAt)
            .HasDefaultValueSql("NOW()");
    
        entity.HasIndex(e => e.ExpiresAt);
        entity.HasIndex(e => e.IsUsed);
    
        entity
            .HasOne(e => e.User)
            .WithMany()
            .HasForeignKey(e => e.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}