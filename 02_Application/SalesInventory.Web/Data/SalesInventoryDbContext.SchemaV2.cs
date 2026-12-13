using Microsoft.EntityFrameworkCore;
using SalesInventory.Web.Models.Database;

namespace SalesInventory.Web.Data;

// Schema v2 tables. Kept apart from the scaffolded file so a re-scaffold does not lose them.
public partial class SalesInventoryDbContext
{
    public virtual DbSet<AppUsers> AppUsers { get; set; }
    public virtual DbSet<AuditLogs> AuditLogs { get; set; }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AppUsers>(entity =>
        {
            entity.HasKey(e => e.UserID);
            entity.HasIndex(e => e.UserName, "UQ_AppUsers_UserName").IsUnique();
            entity.Property(e => e.UserName).HasMaxLength(50);
            entity.Property(e => e.FullName).HasMaxLength(150);
            entity.Property(e => e.PasswordHash).HasMaxLength(500);
            entity.Property(e => e.Role).HasMaxLength(30);
            entity.Property(e => e.IsActive).HasDefaultValue(true, "DF_AppUsers_IsActive");
            entity.Property(e => e.LastLoginAt).HasPrecision(0);
            entity.Property(e => e.CreatedAt).HasPrecision(0).HasDefaultValueSql("(sysdatetime())", "DF_AppUsers_CreatedAt");
        });

        modelBuilder.Entity<AuditLogs>(entity =>
        {
            entity.HasKey(e => e.AuditLogID);
            entity.Property(e => e.UserName).HasMaxLength(50);
            entity.Property(e => e.Action).HasMaxLength(50);
            entity.Property(e => e.EntityName).HasMaxLength(50);
            entity.Property(e => e.EntityID).HasMaxLength(50);
            entity.Property(e => e.Details).HasMaxLength(1000);
            entity.Property(e => e.CreatedAt).HasPrecision(0).HasDefaultValueSql("(sysdatetime())", "DF_AuditLogs_CreatedAt");
        });
    }
}
