-- ==========================================================
-- SalesInventoryDB - SCHEMA VERSION 2 (ADDITIVE ONLY)
-- Adds: AppUsers, AuditLogs, unique stock-posting index.
-- Does NOT alter or delete any existing table or row.
-- Backup taken before running:
--   <SQL default backup path>\SalesInventoryDB_BeforeV2_20261210.bak
-- ==========================================================

SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET QUOTED_IDENTIFIER ON;
SET NUMERIC_ROUNDABORT OFF;
GO

SET NOCOUNT ON;
SET XACT_ABORT ON;

IF DB_NAME() <> N'SalesInventoryDB'
    THROW 51000, 'Incorrect target database.', 1;

IF EXISTS (SELECT 1 FROM dbo.SchemaVersion WHERE VersionNumber = 2)
BEGIN
    PRINT 'SCHEMA_V2_ALREADY_INSTALLED';
    RETURN;
END;

IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersion WHERE VersionNumber = 1)
    THROW 51002, 'Schema version 1 is required first.', 1;

BEGIN TRY
BEGIN TRANSACTION;

CREATE TABLE dbo.AppUsers
(
    UserID INT IDENTITY(1,1) NOT NULL,
    UserName NVARCHAR(50) NOT NULL,
    FullName NVARCHAR(150) NOT NULL,
    PasswordHash NVARCHAR(500) NOT NULL,
    Role NVARCHAR(30) NOT NULL,
    IsActive BIT NOT NULL CONSTRAINT DF_AppUsers_IsActive DEFAULT 1,
    LastLoginAt DATETIME2(0) NULL,
    CreatedAt DATETIME2(0) NOT NULL CONSTRAINT DF_AppUsers_CreatedAt DEFAULT SYSDATETIME(),
    CONSTRAINT PK_AppUsers PRIMARY KEY (UserID),
    CONSTRAINT UQ_AppUsers_UserName UNIQUE (UserName),
    CONSTRAINT CK_AppUsers_Role CHECK (Role IN
        (N'Administrator', N'SalesManager', N'SalesEmployee', N'InventoryManager',
         N'PurchasingManager', N'Accountant', N'Viewer'))
);

CREATE TABLE dbo.AuditLogs
(
    AuditLogID BIGINT IDENTITY(1,1) NOT NULL,
    UserName NVARCHAR(50) NOT NULL,
    Action NVARCHAR(50) NOT NULL,
    EntityName NVARCHAR(50) NOT NULL,
    EntityID NVARCHAR(50) NULL,
    Details NVARCHAR(1000) NULL,
    CreatedAt DATETIME2(0) NOT NULL CONSTRAINT DF_AuditLogs_CreatedAt DEFAULT SYSDATETIME(),
    CONSTRAINT PK_AuditLogs PRIMARY KEY (AuditLogID)
);

CREATE INDEX IX_AuditLogs_CreatedAt ON dbo.AuditLogs(CreatedAt DESC);

-- One stock movement per product per source document and movement type.
-- Existing rows have NULL ReferenceType, so they are not affected.
CREATE UNIQUE INDEX UX_StockMovements_Reference
ON dbo.StockMovements(ReferenceType, ReferenceID, ProductID, MovementType)
WHERE ReferenceType IS NOT NULL AND ReferenceID IS NOT NULL;

INSERT INTO dbo.SchemaVersion (VersionNumber, VersionName)
VALUES (2, N'Users, audit log and stock posting guard');

COMMIT TRANSACTION;
PRINT 'SCHEMA_V2_CREATED_SUCCESSFULLY';
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
