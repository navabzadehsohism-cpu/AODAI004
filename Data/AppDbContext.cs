using Microsoft.EntityFrameworkCore;
using AODAI004.Models;

namespace AODAI004.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public AppDbContext() : base()
    {
    }

    public DbSet<User> Users { get; set; }
    public DbSet<Role> Roles { get; set; }
    public DbSet<UserRole> UserRoles { get; set; }
    public DbSet<SystemLog> SystemLogs { get; set; }
    public DbSet<UserSectionAccess> UserSectionAccesses { get; set; }
    public DbSet<Customer> Customers { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        if (!optionsBuilder.IsConfigured)
        {
            var connectionString = "Data Source=PC-AOD;Initial Catalog=AODAI004_DB;Integrated Security=True;Encrypt=True;TrustServerCertificate=True";
            optionsBuilder.UseSqlServer(connectionString);
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(e => e.UserID);
            entity.HasIndex(e => e.Username).IsUnique();
            entity.HasIndex(e => e.NationalCode).IsUnique();
            entity.Property(e => e.Username).HasMaxLength(50).IsRequired();
            entity.Property(e => e.PasswordHash).HasMaxLength(255).IsRequired();
            entity.Property(e => e.FullName).HasMaxLength(100).IsRequired();
            entity.Property(e => e.NationalCode).HasMaxLength(10).IsRequired();
            entity.Property(e => e.Email).HasMaxLength(100);
            entity.Property(e => e.Phone).HasMaxLength(20);
            entity.Property(e => e.Section).HasMaxLength(50);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.CreatedDate).HasDefaultValueSql("GETDATE()");
        });

        modelBuilder.Entity<Role>(entity =>
        {
            entity.HasKey(e => e.RoleID);
            entity.HasIndex(e => e.RoleName).IsUnique();
            entity.Property(e => e.RoleName).HasMaxLength(50).IsRequired();
        });

        modelBuilder.Entity<UserRole>(entity =>
        {
            entity.HasKey(e => e.UserRoleID);
            entity.HasOne(e => e.User)
                  .WithMany(e => e.UserRoles)
                  .HasForeignKey(e => e.UserID);
            entity.HasOne(e => e.Role)
                  .WithMany(e => e.Roles)
                  .HasForeignKey(e => e.RoleID);
        });

        modelBuilder.Entity<SystemLog>(entity =>
        {
            entity.HasKey(e => e.LogID);
            entity.Property(e => e.LogDate).HasDefaultValueSql("GETDATE()");
            entity.Property(e => e.ActionType).HasMaxLength(50);
            entity.Property(e => e.Action).HasMaxLength(500);
            entity.Property(e => e.IPAddress).HasMaxLength(50);
            entity.Property(e => e.UserAgent).HasMaxLength(50);
            entity.HasOne(e => e.User)
                  .WithMany(e => e.SystemLogs)
                  .HasForeignKey(e => e.UserID);
        });

        modelBuilder.Entity<UserSectionAccess>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.ToTable("UserSectionAccesses");
            entity.Property(e => e.SectionName).HasMaxLength(50).IsRequired();
            entity.Property(e => e.AccessLevel).HasMaxLength(50).IsRequired();
            entity.HasOne(e => e.User)
                  .WithMany(e => e.UserSectionAccesses)
                  .HasForeignKey(e => e.UserID);
        });

        modelBuilder.Entity<Customer>(entity =>
        {
            entity.HasKey(e => e.CustomerID);
            entity.HasIndex(e => e.NationalCode).IsUnique();
            
            // بخش سخا
            entity.Property(e => e.SakaFullName).HasMaxLength(100);
            entity.Property(e => e.NationalCode).HasMaxLength(10);
            entity.Property(e => e.SakaPhone).HasMaxLength(11);
            entity.Property(e => e.IdNumber).HasMaxLength(20);
            entity.Property(e => e.IssuePlace).HasMaxLength(50);
            entity.Property(e => e.FatherName).HasMaxLength(50);
            entity.Property(e => e.SakaPostalCode).HasMaxLength(10);
            entity.Property(e => e.Province).HasMaxLength(50);
            entity.Property(e => e.City).HasMaxLength(50);
            entity.Property(e => e.SakaAddress).HasMaxLength(500);
            
            // بخش فرم درخواست
            entity.Property(e => e.RequestMobile).HasMaxLength(11);
            entity.Property(e => e.RequestPhone).HasMaxLength(11);
            entity.Property(e => e.RequestPostalCode).HasMaxLength(10);
            entity.Property(e => e.RequestAddress).HasMaxLength(500);
            entity.Property(e => e.Description).HasMaxLength(1000);
            
            // بخش وکیل
            entity.Property(e => e.LawyerFullName).HasMaxLength(100);
            entity.Property(e => e.LawyerPhone).HasMaxLength(11);
            entity.Property(e => e.DocumentId).HasMaxLength(50);
            entity.Property(e => e.VerificationCode).HasMaxLength(50);

              // ========== بخش سایر ==========
        entity.Property(e => e.SpecialCases).HasMaxLength(1000);
        entity.Property(e => e.VeteranPercent).HasMaxLength(20);
        entity.Property(e => e.DisabilityType).HasMaxLength(100);
        entity.Property(e => e.SpecialDisease).HasMaxLength(200);
        entity.Property(e => e.IsSacredDefender);
        // ====== پایان بخش سایر ======

            entity.HasOne(e => e.Creator)
                  .WithMany()
                  .HasForeignKey(e => e.CreatedBy);
            entity.HasOne(e => e.Modifier)
                  .WithMany()
                  .HasForeignKey(e => e.ModifiedBy);
        });
    }
}