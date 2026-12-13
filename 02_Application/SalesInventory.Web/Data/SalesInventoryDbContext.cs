using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;
using SalesInventory.Web.Models.Database;

namespace SalesInventory.Web.Data;

public partial class SalesInventoryDbContext : DbContext
{
    public SalesInventoryDbContext(DbContextOptions<SalesInventoryDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<Categories> Categories { get; set; }

    public virtual DbSet<Customers> Customers { get; set; }

    public virtual DbSet<Products> Products { get; set; }

    public virtual DbSet<PurchaseInvoiceItems> PurchaseInvoiceItems { get; set; }

    public virtual DbSet<PurchaseInvoices> PurchaseInvoices { get; set; }

    public virtual DbSet<PurchasePayments> PurchasePayments { get; set; }

    public virtual DbSet<SalesInvoiceItems> SalesInvoiceItems { get; set; }

    public virtual DbSet<SalesInvoices> SalesInvoices { get; set; }

    public virtual DbSet<SalesReceipts> SalesReceipts { get; set; }

    public virtual DbSet<SchemaVersion> SchemaVersion { get; set; }

    public virtual DbSet<StockMovements> StockMovements { get; set; }

    public virtual DbSet<Suppliers> Suppliers { get; set; }

    public virtual DbSet<Units> Units { get; set; }

    public virtual DbSet<Warehouses> Warehouses { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Categories>(entity =>
        {
            entity.HasKey(e => e.CategoryID);

            entity.HasIndex(e => e.CategoryCode, "UQ_Categories_Code").IsUnique();

            entity.HasIndex(e => e.CategoryName, "UQ_Categories_Name").IsUnique();

            entity.Property(e => e.CategoryCode).HasMaxLength(20);
            entity.Property(e => e.CategoryName).HasMaxLength(100);
            entity.Property(e => e.CreatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysdatetime())", "DF_Categories_CreatedAt");
            entity.Property(e => e.Description).HasMaxLength(250);
            entity.Property(e => e.IsActive).HasDefaultValue(true, "DF_Categories_IsActive");
        });

        modelBuilder.Entity<Customers>(entity =>
        {
            entity.HasKey(e => e.CustomerID);

            entity.HasIndex(e => e.CustomerName, "IX_Customers_Name");

            entity.HasIndex(e => e.CustomerCode, "UQ_Customers_Code").IsUnique();

            entity.Property(e => e.Address).HasMaxLength(250);
            entity.Property(e => e.CreatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysdatetime())", "DF_Customers_CreatedAt");
            entity.Property(e => e.CustomerCode).HasMaxLength(30);
            entity.Property(e => e.CustomerName).HasMaxLength(150);
            entity.Property(e => e.Email).HasMaxLength(150);
            entity.Property(e => e.IsActive).HasDefaultValue(true, "DF_Customers_IsActive");
            entity.Property(e => e.OpeningBalance).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.Phone).HasMaxLength(30);
        });

        modelBuilder.Entity<Products>(entity =>
        {
            entity.HasKey(e => e.ProductID);

            entity.HasIndex(e => e.CategoryID, "IX_Products_Category");

            entity.HasIndex(e => e.ProductName, "IX_Products_Name");

            entity.HasIndex(e => e.ProductCode, "UQ_Products_Code").IsUnique();

            entity.HasIndex(e => e.Barcode, "UX_Products_Barcode")
                .IsUnique()
                .HasFilter("([Barcode] IS NOT NULL)");

            entity.Property(e => e.Barcode).HasMaxLength(50);
            entity.Property(e => e.CreatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysdatetime())", "DF_Products_CreatedAt");
            entity.Property(e => e.IsActive).HasDefaultValue(true, "DF_Products_IsActive");
            entity.Property(e => e.MinimumStock).HasColumnType("decimal(18, 3)");
            entity.Property(e => e.ProductCode).HasMaxLength(30);
            entity.Property(e => e.ProductName).HasMaxLength(150);
            entity.Property(e => e.PurchasePrice).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.SalePrice).HasColumnType("decimal(18, 2)");

            entity.HasOne(d => d.Category).WithMany(p => p.Products)
                .HasForeignKey(d => d.CategoryID)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Products_Categories");

            entity.HasOne(d => d.Unit).WithMany(p => p.Products)
                .HasForeignKey(d => d.UnitID)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Products_Units");
        });

        modelBuilder.Entity<PurchaseInvoiceItems>(entity =>
        {
            entity.HasKey(e => e.PurchaseInvoiceItemID);

            entity.HasIndex(e => e.PurchaseInvoiceID, "IX_PurchaseInvoiceItems_Invoice");

            entity.Property(e => e.DiscountAmount).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.LineTotal)
                .HasComputedColumnSql("(CONVERT([decimal](18,2),[Quantity]*[UnitPrice]-[DiscountAmount]))", true)
                .HasColumnType("decimal(18, 2)");
            entity.Property(e => e.Quantity).HasColumnType("decimal(18, 3)");
            entity.Property(e => e.UnitPrice).HasColumnType("decimal(18, 2)");

            entity.HasOne(d => d.Product).WithMany(p => p.PurchaseInvoiceItems)
                .HasForeignKey(d => d.ProductID)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_PurchaseInvoiceItems_Products");

            entity.HasOne(d => d.PurchaseInvoice).WithMany(p => p.PurchaseInvoiceItems)
                .HasForeignKey(d => d.PurchaseInvoiceID)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_PurchaseInvoiceItems_Invoices");
        });

        modelBuilder.Entity<PurchaseInvoices>(entity =>
        {
            entity.HasKey(e => e.PurchaseInvoiceID);

            entity.HasIndex(e => e.InvoiceDate, "IX_PurchaseInvoices_Date");

            entity.HasIndex(e => e.SupplierID, "IX_PurchaseInvoices_Supplier");

            entity.HasIndex(e => e.InvoiceNumber, "UQ_PurchaseInvoices_Number").IsUnique();

            entity.Property(e => e.CreatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysdatetime())", "DF_PurchaseInvoices_CreatedAt");
            entity.Property(e => e.DiscountAmount).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.InvoiceDate)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysdatetime())", "DF_PurchaseInvoices_Date");
            entity.Property(e => e.InvoiceNumber).HasMaxLength(30);
            entity.Property(e => e.Notes).HasMaxLength(500);
            entity.Property(e => e.Status)
                .HasMaxLength(20)
                .HasDefaultValue("Draft", "DF_PurchaseInvoices_Status");
            entity.Property(e => e.SubTotal).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.TaxAmount).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.TotalAmount).HasColumnType("decimal(18, 2)");

            entity.HasOne(d => d.Supplier).WithMany(p => p.PurchaseInvoices)
                .HasForeignKey(d => d.SupplierID)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_PurchaseInvoices_Suppliers");

            entity.HasOne(d => d.Warehouse).WithMany(p => p.PurchaseInvoices)
                .HasForeignKey(d => d.WarehouseID)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_PurchaseInvoices_Warehouses");
        });

        modelBuilder.Entity<PurchasePayments>(entity =>
        {
            entity.HasKey(e => e.PurchasePaymentID);

            entity.HasIndex(e => e.PurchaseInvoiceID, "IX_PurchasePayments_Invoice");

            entity.HasIndex(e => e.PaymentNumber, "UQ_PurchasePayments_Number").IsUnique();

            entity.Property(e => e.Amount).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.Notes).HasMaxLength(300);
            entity.Property(e => e.PaymentDate)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysdatetime())", "DF_PurchasePayments_Date");
            entity.Property(e => e.PaymentMethod)
                .HasMaxLength(20)
                .HasDefaultValue("Cash", "DF_PurchasePayments_Method");
            entity.Property(e => e.PaymentNumber).HasMaxLength(30);

            entity.HasOne(d => d.PurchaseInvoice).WithMany(p => p.PurchasePayments)
                .HasForeignKey(d => d.PurchaseInvoiceID)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_PurchasePayments_Invoices");
        });

        modelBuilder.Entity<SalesInvoiceItems>(entity =>
        {
            entity.HasKey(e => e.SalesInvoiceItemID);

            entity.HasIndex(e => e.SalesInvoiceID, "IX_SalesInvoiceItems_Invoice");

            entity.Property(e => e.DiscountAmount).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.LineTotal)
                .HasComputedColumnSql("(CONVERT([decimal](18,2),[Quantity]*[UnitPrice]-[DiscountAmount]))", true)
                .HasColumnType("decimal(18, 2)");
            entity.Property(e => e.Quantity).HasColumnType("decimal(18, 3)");
            entity.Property(e => e.UnitPrice).HasColumnType("decimal(18, 2)");

            entity.HasOne(d => d.Product).WithMany(p => p.SalesInvoiceItems)
                .HasForeignKey(d => d.ProductID)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_SalesInvoiceItems_Products");

            entity.HasOne(d => d.SalesInvoice).WithMany(p => p.SalesInvoiceItems)
                .HasForeignKey(d => d.SalesInvoiceID)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_SalesInvoiceItems_Invoices");
        });

        modelBuilder.Entity<SalesInvoices>(entity =>
        {
            entity.HasKey(e => e.SalesInvoiceID);

            entity.HasIndex(e => e.CustomerID, "IX_SalesInvoices_Customer");

            entity.HasIndex(e => e.InvoiceDate, "IX_SalesInvoices_Date");

            entity.HasIndex(e => e.InvoiceNumber, "UQ_SalesInvoices_Number").IsUnique();

            entity.Property(e => e.CreatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysdatetime())", "DF_SalesInvoices_CreatedAt");
            entity.Property(e => e.DiscountAmount).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.InvoiceDate)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysdatetime())", "DF_SalesInvoices_InvoiceDate");
            entity.Property(e => e.InvoiceNumber).HasMaxLength(30);
            entity.Property(e => e.Notes).HasMaxLength(500);
            entity.Property(e => e.Status)
                .HasMaxLength(20)
                .HasDefaultValue("Draft", "DF_SalesInvoices_Status");
            entity.Property(e => e.SubTotal).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.TaxAmount).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.TotalAmount).HasColumnType("decimal(18, 2)");

            entity.HasOne(d => d.Customer).WithMany(p => p.SalesInvoices)
                .HasForeignKey(d => d.CustomerID)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_SalesInvoices_Customers");

            entity.HasOne(d => d.Warehouse).WithMany(p => p.SalesInvoices)
                .HasForeignKey(d => d.WarehouseID)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_SalesInvoices_Warehouses");
        });

        modelBuilder.Entity<SalesReceipts>(entity =>
        {
            entity.HasKey(e => e.SalesReceiptID);

            entity.HasIndex(e => e.SalesInvoiceID, "IX_SalesReceipts_Invoice");

            entity.HasIndex(e => e.ReceiptNumber, "UQ_SalesReceipts_Number").IsUnique();

            entity.Property(e => e.Amount).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.Notes).HasMaxLength(300);
            entity.Property(e => e.PaymentMethod)
                .HasMaxLength(20)
                .HasDefaultValue("Cash", "DF_SalesReceipts_Method");
            entity.Property(e => e.ReceiptDate)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysdatetime())", "DF_SalesReceipts_Date");
            entity.Property(e => e.ReceiptNumber).HasMaxLength(30);

            entity.HasOne(d => d.SalesInvoice).WithMany(p => p.SalesReceipts)
                .HasForeignKey(d => d.SalesInvoiceID)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_SalesReceipts_Invoices");
        });

        modelBuilder.Entity<SchemaVersion>(entity =>
        {
            entity.HasKey(e => e.VersionNumber);

            entity.Property(e => e.VersionNumber).ValueGeneratedNever();
            entity.Property(e => e.InstalledAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysdatetime())", "DF_SchemaVersion_InstalledAt");
            entity.Property(e => e.VersionName).HasMaxLength(100);
        });

        modelBuilder.Entity<StockMovements>(entity =>
        {
            entity.HasKey(e => e.StockMovementID);

            entity.HasIndex(e => new { e.ProductID, e.WarehouseID, e.MovementDate }, "IX_StockMovements_ProductWarehouseDate");

            entity.Property(e => e.CreatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysdatetime())", "DF_StockMovements_CreatedAt");
            entity.Property(e => e.MovementDate)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysdatetime())", "DF_StockMovements_Date");
            entity.Property(e => e.MovementType).HasMaxLength(20);
            entity.Property(e => e.Notes).HasMaxLength(300);
            entity.Property(e => e.QuantityIn).HasColumnType("decimal(18, 3)");
            entity.Property(e => e.QuantityOut).HasColumnType("decimal(18, 3)");
            entity.Property(e => e.ReferenceType).HasMaxLength(30);

            entity.HasOne(d => d.Product).WithMany(p => p.StockMovements)
                .HasForeignKey(d => d.ProductID)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_StockMovements_Products");

            entity.HasOne(d => d.Warehouse).WithMany(p => p.StockMovements)
                .HasForeignKey(d => d.WarehouseID)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_StockMovements_Warehouses");
        });

        modelBuilder.Entity<Suppliers>(entity =>
        {
            entity.HasKey(e => e.SupplierID);

            entity.HasIndex(e => e.SupplierName, "IX_Suppliers_Name");

            entity.HasIndex(e => e.SupplierCode, "UQ_Suppliers_Code").IsUnique();

            entity.Property(e => e.Address).HasMaxLength(250);
            entity.Property(e => e.CreatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysdatetime())", "DF_Suppliers_CreatedAt");
            entity.Property(e => e.Email).HasMaxLength(150);
            entity.Property(e => e.IsActive).HasDefaultValue(true, "DF_Suppliers_IsActive");
            entity.Property(e => e.OpeningBalance).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.Phone).HasMaxLength(30);
            entity.Property(e => e.SupplierCode).HasMaxLength(30);
            entity.Property(e => e.SupplierName).HasMaxLength(150);
        });

        modelBuilder.Entity<Units>(entity =>
        {
            entity.HasKey(e => e.UnitID);

            entity.HasIndex(e => e.UnitCode, "UQ_Units_Code").IsUnique();

            entity.HasIndex(e => e.UnitName, "UQ_Units_Name").IsUnique();

            entity.Property(e => e.IsActive).HasDefaultValue(true, "DF_Units_IsActive");
            entity.Property(e => e.UnitCode).HasMaxLength(20);
            entity.Property(e => e.UnitName).HasMaxLength(50);
            entity.Property(e => e.UnitSymbol).HasMaxLength(15);
        });

        modelBuilder.Entity<Warehouses>(entity =>
        {
            entity.HasKey(e => e.WarehouseID);

            entity.HasIndex(e => e.WarehouseCode, "UQ_Warehouses_Code").IsUnique();

            entity.Property(e => e.CreatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysdatetime())", "DF_Warehouses_CreatedAt");
            entity.Property(e => e.IsActive).HasDefaultValue(true, "DF_Warehouses_IsActive");
            entity.Property(e => e.Location).HasMaxLength(200);
            entity.Property(e => e.WarehouseCode).HasMaxLength(20);
            entity.Property(e => e.WarehouseName).HasMaxLength(100);
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
