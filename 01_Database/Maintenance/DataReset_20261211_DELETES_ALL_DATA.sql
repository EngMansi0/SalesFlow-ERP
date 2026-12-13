/* =====================================================================
   SALESFLOW ERP - business data reset (requested by the owner, 2026-12-11)
   - Backup taken first: SalesInventoryDB_BeforeDataReset_20261211.bak (VERIFYONLY passed)
   - Empties all business tables and the audit log; schema, constraints and
     SchemaVersion are untouched.
   - Keeps the admin and the role users; removes the automated-test users.
   - All-or-nothing: any error rolls everything back.
   ===================================================================== */
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET XACT_ABORT ON;
SET NOCOUNT ON;
BEGIN TRY
    BEGIN TRANSACTION;

    DELETE FROM dbo.SalesReceipts;
    DELETE FROM dbo.PurchasePayments;
    DELETE FROM dbo.SalesInvoiceItems;
    DELETE FROM dbo.PurchaseInvoiceItems;
    DELETE FROM dbo.StockMovements;
    DELETE FROM dbo.SalesInvoices;
    DELETE FROM dbo.PurchaseInvoices;
    DELETE FROM dbo.Products;
    DELETE FROM dbo.Customers;
    DELETE FROM dbo.Suppliers;
    DELETE FROM dbo.Categories;
    DELETE FROM dbo.Units;
    DELETE FROM dbo.Warehouses;
    DELETE FROM dbo.AuditLogs;
    DELETE FROM dbo.AppUsers WHERE FullName = N'Test Sales Employee';

    -- restart numbering so the new data starts at ID 1
    DBCC CHECKIDENT ('dbo.SalesReceipts', RESEED, 0) WITH NO_INFOMSGS;
    DBCC CHECKIDENT ('dbo.PurchasePayments', RESEED, 0) WITH NO_INFOMSGS;
    DBCC CHECKIDENT ('dbo.SalesInvoiceItems', RESEED, 0) WITH NO_INFOMSGS;
    DBCC CHECKIDENT ('dbo.PurchaseInvoiceItems', RESEED, 0) WITH NO_INFOMSGS;
    DBCC CHECKIDENT ('dbo.StockMovements', RESEED, 0) WITH NO_INFOMSGS;
    DBCC CHECKIDENT ('dbo.SalesInvoices', RESEED, 0) WITH NO_INFOMSGS;
    DBCC CHECKIDENT ('dbo.PurchaseInvoices', RESEED, 0) WITH NO_INFOMSGS;
    DBCC CHECKIDENT ('dbo.Products', RESEED, 0) WITH NO_INFOMSGS;
    DBCC CHECKIDENT ('dbo.Customers', RESEED, 0) WITH NO_INFOMSGS;
    DBCC CHECKIDENT ('dbo.Suppliers', RESEED, 0) WITH NO_INFOMSGS;
    DBCC CHECKIDENT ('dbo.Categories', RESEED, 0) WITH NO_INFOMSGS;
    DBCC CHECKIDENT ('dbo.Units', RESEED, 0) WITH NO_INFOMSGS;
    DBCC CHECKIDENT ('dbo.Warehouses', RESEED, 0) WITH NO_INFOMSGS;
    DBCC CHECKIDENT ('dbo.AuditLogs', RESEED, 0) WITH NO_INFOMSGS;

    COMMIT TRANSACTION;
    PRINT 'Data reset committed.';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    PRINT 'Data reset FAILED and was rolled back: ' + ERROR_MESSAGE();
    THROW;
END CATCH;
