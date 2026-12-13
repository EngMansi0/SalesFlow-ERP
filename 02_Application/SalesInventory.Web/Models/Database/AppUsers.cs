namespace SalesInventory.Web.Models.Database;

/// <summary>Application user (schema v2, table dbo.AppUsers).</summary>
public partial class AppUsers
{
    public int UserID { get; set; }
    public string UserName { get; set; } = null!;
    public string FullName { get; set; } = null!;
    public string PasswordHash { get; set; } = null!;
    public string Role { get; set; } = null!;
    public bool IsActive { get; set; }
    public DateTime? LastLoginAt { get; set; }
    public DateTime CreatedAt { get; set; }
}

/// <summary>Audit trail of critical operations (schema v2, table dbo.AuditLogs).</summary>
public partial class AuditLogs
{
    public long AuditLogID { get; set; }
    public string UserName { get; set; } = null!;
    public string Action { get; set; } = null!;
    public string EntityName { get; set; } = null!;
    public string? EntityID { get; set; }
    public string? Details { get; set; }
    public DateTime CreatedAt { get; set; }
}
