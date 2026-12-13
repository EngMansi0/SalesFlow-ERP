-- REQUIRED SQL SESSION OPTIONS FOR COMPUTED COLUMNS AND FILTERED INDEXES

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

-- ----------------------------------------------------------
-- SAFE RE-EXECUTION
-- ----------------------------------------------------------

IF OBJECT_ID(N'dbo.SchemaVersion', N'U') IS NOT NULL
BEGIN

    IF EXISTS (
        SELECT 1
        FROM dbo.SchemaVersion
        WHERE VersionNumber = 1
    )
    BEGIN
        PRINT 'SCHEMA_ALREADY_INSTALLED';
        RETURN;
    END;

    THROW 51001, 'Existing schema version is not recognized.', 1;

END;

-- Never modify an unknown or partially prepared database.

IF EXISTS (
    SELECT 1
    FROM sys.tables
    WHERE is_ms_shipped = 0
)
BEGIN
    THROW 51002, 'Unexpected existing tables detected. Manual review required.', 1;
END;

BEGIN TRY

BEGIN TRANSACTION;

-- ==========================================================
-- TABLE 1: SCHEMAVERSION
-- ==========================================================

CREATE TABLE dbo.SchemaVersion
(
    VersionNumber INT NOT NULL,

    VersionName NVARCHAR(100) NOT NULL,

    InstalledAt DATETIME2(0) NOT NULL
        CONSTRAINT DF_SchemaVersion_InstalledAt
        DEFAULT SYSDATETIME(),

    CONSTRAINT PK_SchemaVersion
        PRIMARY KEY (VersionNumber)
);

-- ==========================================================
-- TABLE 2: CATEGORIES
-- ==========================================================

CREATE TABLE dbo.Categories
(
    CategoryID INT IDENTITY(1,1) NOT NULL,

    CategoryCode NVARCHAR(20) NOT NULL,

    CategoryName NVARCHAR(100) NOT NULL,

    Description NVARCHAR(250) NULL,

    IsActive BIT NOT NULL
        CONSTRAINT DF_Categories_IsActive DEFAULT 1,

    CreatedAt DATETIME2(0) NOT NULL
        CONSTRAINT DF_Categories_CreatedAt DEFAULT SYSDATETIME(),

    CONSTRAINT PK_Categories PRIMARY KEY (CategoryID),

    CONSTRAINT UQ_Categories_Code UNIQUE (CategoryCode),

    CONSTRAINT UQ_Categories_Name UNIQUE (CategoryName)
);

-- ==========================================================
-- TABLE 3: UNITS
-- ==========================================================

CREATE TABLE dbo.Units
(
    UnitID INT IDENTITY(1,1) NOT NULL,

    UnitCode NVARCHAR(20) NOT NULL,

    UnitName NVARCHAR(50) NOT NULL,

    UnitSymbol NVARCHAR(15) NULL,

    IsActive BIT NOT NULL
        CONSTRAINT DF_Units_IsActive DEFAULT 1,

    CONSTRAINT PK_Units PRIMARY KEY (UnitID),

    CONSTRAINT UQ_Units_Code UNIQUE (UnitCode),

    CONSTRAINT UQ_Units_Name UNIQUE (UnitName)
);

-- ==========================================================
-- TABLE 4: PRODUCTS
-- ==========================================================

CREATE TABLE dbo.Products
(
    ProductID INT IDENTITY(1,1) NOT NULL,

    ProductCode NVARCHAR(30) NOT NULL,

    ProductName NVARCHAR(150) NOT NULL,

    Barcode NVARCHAR(50) NULL,

    CategoryID INT NOT NULL,

    UnitID INT NOT NULL,

    PurchasePrice DECIMAL(18,2) NOT NULL
        CONSTRAINT DF_Products_PurchasePrice DEFAULT 0,

    SalePrice DECIMAL(18,2) NOT NULL
        CONSTRAINT DF_Products_SalePrice DEFAULT 0,

    MinimumStock DECIMAL(18,3) NOT NULL
        CONSTRAINT DF_Products_MinimumStock DEFAULT 0,

    IsActive BIT NOT NULL
        CONSTRAINT DF_Products_IsActive DEFAULT 1,

    CreatedAt DATETIME2(0) NOT NULL
        CONSTRAINT DF_Products_CreatedAt DEFAULT SYSDATETIME(),

    CONSTRAINT PK_Products PRIMARY KEY (ProductID),

    CONSTRAINT UQ_Products_Code UNIQUE (ProductCode),

    CONSTRAINT FK_Products_Categories
        FOREIGN KEY (CategoryID) REFERENCES dbo.Categories(CategoryID),

    CONSTRAINT FK_Products_Units
        FOREIGN KEY (UnitID) REFERENCES dbo.Units(UnitID),

    CONSTRAINT CK_Products_PurchasePrice CHECK (PurchasePrice >= 0),

    CONSTRAINT CK_Products_SalePrice CHECK (SalePrice >= 0),

    CONSTRAINT CK_Products_MinimumStock CHECK (MinimumStock >= 0)
);

-- ==========================================================
-- TABLE 5: CUSTOMERS
-- ==========================================================

CREATE TABLE dbo.Customers
(
    CustomerID INT IDENTITY(1,1) NOT NULL,

    CustomerCode NVARCHAR(30) NOT NULL,

    CustomerName NVARCHAR(150) NOT NULL,

    Phone NVARCHAR(30) NULL,

    Email NVARCHAR(150) NULL,

    Address NVARCHAR(250) NULL,

    OpeningBalance DECIMAL(18,2) NOT NULL
        CONSTRAINT DF_Customers_OpeningBalance DEFAULT 0,

    IsActive BIT NOT NULL
        CONSTRAINT DF_Customers_IsActive DEFAULT 1,

    CreatedAt DATETIME2(0) NOT NULL
        CONSTRAINT DF_Customers_CreatedAt DEFAULT SYSDATETIME(),

    CONSTRAINT PK_Customers PRIMARY KEY (CustomerID),

    CONSTRAINT UQ_Customers_Code UNIQUE (CustomerCode),

    CONSTRAINT CK_Customers_OpeningBalance CHECK (OpeningBalance >= 0)
);

-- ==========================================================
-- TABLE 6: SUPPLIERS
-- ==========================================================

CREATE TABLE dbo.Suppliers
(
    SupplierID INT IDENTITY(1,1) NOT NULL,

    SupplierCode NVARCHAR(30) NOT NULL,

    SupplierName NVARCHAR(150) NOT NULL,

    Phone NVARCHAR(30) NULL,

    Email NVARCHAR(150) NULL,

    Address NVARCHAR(250) NULL,

    OpeningBalance DECIMAL(18,2) NOT NULL
        CONSTRAINT DF_Suppliers_OpeningBalance DEFAULT 0,

    IsActive BIT NOT NULL
        CONSTRAINT DF_Suppliers_IsActive DEFAULT 1,

    CreatedAt DATETIME2(0) NOT NULL
        CONSTRAINT DF_Suppliers_CreatedAt DEFAULT SYSDATETIME(),

    CONSTRAINT PK_Suppliers PRIMARY KEY (SupplierID),

    CONSTRAINT UQ_Suppliers_Code UNIQUE (SupplierCode),

    CONSTRAINT CK_Suppliers_OpeningBalance CHECK (OpeningBalance >= 0)
);

-- ==========================================================
-- TABLE 7: WAREHOUSES
-- ==========================================================

CREATE TABLE dbo.Warehouses
(
    WarehouseID INT IDENTITY(1,1) NOT NULL,

    WarehouseCode NVARCHAR(20) NOT NULL,

    WarehouseName NVARCHAR(100) NOT NULL,

    Location NVARCHAR(200) NULL,

    IsActive BIT NOT NULL
        CONSTRAINT DF_Warehouses_IsActive DEFAULT 1,

    CreatedAt DATETIME2(0) NOT NULL
        CONSTRAINT DF_Warehouses_CreatedAt DEFAULT SYSDATETIME(),

    CONSTRAINT PK_Warehouses PRIMARY KEY (WarehouseID),

    CONSTRAINT UQ_Warehouses_Code UNIQUE (WarehouseCode)
);

-- ==========================================================
-- TABLE 8: SALES INVOICES
-- ==========================================================

CREATE TABLE dbo.SalesInvoices
(
    SalesInvoiceID INT IDENTITY(1,1) NOT NULL,

    InvoiceNumber NVARCHAR(30) NOT NULL,

    CustomerID INT NOT NULL,

    WarehouseID INT NOT NULL,

    InvoiceDate DATETIME2(0) NOT NULL
        CONSTRAINT DF_SalesInvoices_InvoiceDate DEFAULT SYSDATETIME(),

    SubTotal DECIMAL(18,2) NOT NULL DEFAULT 0,

    DiscountAmount DECIMAL(18,2) NOT NULL DEFAULT 0,

    TaxAmount DECIMAL(18,2) NOT NULL DEFAULT 0,

    TotalAmount DECIMAL(18,2) NOT NULL DEFAULT 0,

    Status NVARCHAR(20) NOT NULL
        CONSTRAINT DF_SalesInvoices_Status DEFAULT N'Draft',

    Notes NVARCHAR(500) NULL,

    CreatedAt DATETIME2(0) NOT NULL
        CONSTRAINT DF_SalesInvoices_CreatedAt DEFAULT SYSDATETIME(),

    CONSTRAINT PK_SalesInvoices PRIMARY KEY (SalesInvoiceID),

    CONSTRAINT UQ_SalesInvoices_Number UNIQUE (InvoiceNumber),

    CONSTRAINT FK_SalesInvoices_Customers
        FOREIGN KEY (CustomerID) REFERENCES dbo.Customers(CustomerID),

    CONSTRAINT FK_SalesInvoices_Warehouses
        FOREIGN KEY (WarehouseID) REFERENCES dbo.Warehouses(WarehouseID),

    CONSTRAINT CK_SalesInvoices_Amounts CHECK
    (
        SubTotal >= 0
        AND DiscountAmount >= 0
        AND DiscountAmount <= SubTotal
        AND TaxAmount >= 0
        AND TotalAmount >= 0
    ),

    CONSTRAINT CK_SalesInvoices_Status CHECK
    (
        Status IN (N'Draft', N'Posted', N'Cancelled')
    )
);

-- ==========================================================
-- TABLE 9: SALES INVOICE ITEMS
-- ==========================================================

CREATE TABLE dbo.SalesInvoiceItems
(
    SalesInvoiceItemID INT IDENTITY(1,1) NOT NULL,

    SalesInvoiceID INT NOT NULL,

    ProductID INT NOT NULL,

    Quantity DECIMAL(18,3) NOT NULL,

    UnitPrice DECIMAL(18,2) NOT NULL,

    DiscountAmount DECIMAL(18,2) NOT NULL DEFAULT 0,

    LineTotal AS
        CONVERT(DECIMAL(18,2),
            (Quantity * UnitPrice) - DiscountAmount
        ) PERSISTED,

    CONSTRAINT PK_SalesInvoiceItems PRIMARY KEY (SalesInvoiceItemID),

    CONSTRAINT FK_SalesInvoiceItems_Invoices
        FOREIGN KEY (SalesInvoiceID) REFERENCES dbo.SalesInvoices(SalesInvoiceID),

    CONSTRAINT FK_SalesInvoiceItems_Products
        FOREIGN KEY (ProductID) REFERENCES dbo.Products(ProductID),

    CONSTRAINT CK_SalesInvoiceItems_Quantity CHECK (Quantity > 0),

    CONSTRAINT CK_SalesInvoiceItems_UnitPrice CHECK (UnitPrice >= 0),

    CONSTRAINT CK_SalesInvoiceItems_Discount CHECK
    (
        DiscountAmount >= 0
        AND DiscountAmount <= Quantity * UnitPrice
    )
);

-- ==========================================================
-- TABLE 10: SALES RECEIPTS
-- ==========================================================

CREATE TABLE dbo.SalesReceipts
(
    SalesReceiptID INT IDENTITY(1,1) NOT NULL,

    ReceiptNumber NVARCHAR(30) NOT NULL,

    SalesInvoiceID INT NOT NULL,

    ReceiptDate DATETIME2(0) NOT NULL
        CONSTRAINT DF_SalesReceipts_Date DEFAULT SYSDATETIME(),

    Amount DECIMAL(18,2) NOT NULL,

    PaymentMethod NVARCHAR(20) NOT NULL
        CONSTRAINT DF_SalesReceipts_Method DEFAULT N'Cash',

    Notes NVARCHAR(300) NULL,

    CONSTRAINT PK_SalesReceipts PRIMARY KEY (SalesReceiptID),

    CONSTRAINT UQ_SalesReceipts_Number UNIQUE (ReceiptNumber),

    CONSTRAINT FK_SalesReceipts_Invoices
        FOREIGN KEY (SalesInvoiceID) REFERENCES dbo.SalesInvoices(SalesInvoiceID),

    CONSTRAINT CK_SalesReceipts_Amount CHECK (Amount > 0),

    CONSTRAINT CK_SalesReceipts_Method CHECK
    (
        PaymentMethod IN (N'Cash', N'Card', N'BankTransfer', N'Other')
    )
);

-- ==========================================================
-- TABLE 11: PURCHASE INVOICES
-- ==========================================================

CREATE TABLE dbo.PurchaseInvoices
(
    PurchaseInvoiceID INT IDENTITY(1,1) NOT NULL,

    InvoiceNumber NVARCHAR(30) NOT NULL,

    SupplierID INT NOT NULL,

    WarehouseID INT NOT NULL,

    InvoiceDate DATETIME2(0) NOT NULL
        CONSTRAINT DF_PurchaseInvoices_Date DEFAULT SYSDATETIME(),

    SubTotal DECIMAL(18,2) NOT NULL DEFAULT 0,

    DiscountAmount DECIMAL(18,2) NOT NULL DEFAULT 0,

    TaxAmount DECIMAL(18,2) NOT NULL DEFAULT 0,

    TotalAmount DECIMAL(18,2) NOT NULL DEFAULT 0,

    Status NVARCHAR(20) NOT NULL
        CONSTRAINT DF_PurchaseInvoices_Status DEFAULT N'Draft',

    Notes NVARCHAR(500) NULL,

    CreatedAt DATETIME2(0) NOT NULL
        CONSTRAINT DF_PurchaseInvoices_CreatedAt DEFAULT SYSDATETIME(),

    CONSTRAINT PK_PurchaseInvoices PRIMARY KEY (PurchaseInvoiceID),

    CONSTRAINT UQ_PurchaseInvoices_Number UNIQUE (InvoiceNumber),

    CONSTRAINT FK_PurchaseInvoices_Suppliers
        FOREIGN KEY (SupplierID) REFERENCES dbo.Suppliers(SupplierID),

    CONSTRAINT FK_PurchaseInvoices_Warehouses
        FOREIGN KEY (WarehouseID) REFERENCES dbo.Warehouses(WarehouseID),

    CONSTRAINT CK_PurchaseInvoices_Amounts CHECK
    (
        SubTotal >= 0
        AND DiscountAmount >= 0
        AND DiscountAmount <= SubTotal
        AND TaxAmount >= 0
        AND TotalAmount >= 0
    ),

    CONSTRAINT CK_PurchaseInvoices_Status CHECK
    (
        Status IN (N'Draft', N'Posted', N'Cancelled')
    )
);

-- ==========================================================
-- TABLE 12: PURCHASE INVOICE ITEMS
-- ==========================================================

CREATE TABLE dbo.PurchaseInvoiceItems
(
    PurchaseInvoiceItemID INT IDENTITY(1,1) NOT NULL,

    PurchaseInvoiceID INT NOT NULL,

    ProductID INT NOT NULL,

    Quantity DECIMAL(18,3) NOT NULL,

    UnitPrice DECIMAL(18,2) NOT NULL,

    DiscountAmount DECIMAL(18,2) NOT NULL DEFAULT 0,

    LineTotal AS
        CONVERT(DECIMAL(18,2),
            (Quantity * UnitPrice) - DiscountAmount
        ) PERSISTED,

    CONSTRAINT PK_PurchaseInvoiceItems PRIMARY KEY (PurchaseInvoiceItemID),

    CONSTRAINT FK_PurchaseInvoiceItems_Invoices
        FOREIGN KEY (PurchaseInvoiceID) REFERENCES dbo.PurchaseInvoices(PurchaseInvoiceID),

    CONSTRAINT FK_PurchaseInvoiceItems_Products
        FOREIGN KEY (ProductID) REFERENCES dbo.Products(ProductID),

    CONSTRAINT CK_PurchaseInvoiceItems_Quantity CHECK (Quantity > 0),

    CONSTRAINT CK_PurchaseInvoiceItems_UnitPrice CHECK (UnitPrice >= 0),

    CONSTRAINT CK_PurchaseInvoiceItems_Discount CHECK
    (
        DiscountAmount >= 0
        AND DiscountAmount <= Quantity * UnitPrice
    )
);

-- ==========================================================
-- TABLE 13: PURCHASE PAYMENTS
-- ==========================================================

CREATE TABLE dbo.PurchasePayments
(
    PurchasePaymentID INT IDENTITY(1,1) NOT NULL,

    PaymentNumber NVARCHAR(30) NOT NULL,

    PurchaseInvoiceID INT NOT NULL,

    PaymentDate DATETIME2(0) NOT NULL
        CONSTRAINT DF_PurchasePayments_Date DEFAULT SYSDATETIME(),

    Amount DECIMAL(18,2) NOT NULL,

    PaymentMethod NVARCHAR(20) NOT NULL
        CONSTRAINT DF_PurchasePayments_Method DEFAULT N'Cash',

    Notes NVARCHAR(300) NULL,

    CONSTRAINT PK_PurchasePayments PRIMARY KEY (PurchasePaymentID),

    CONSTRAINT UQ_PurchasePayments_Number UNIQUE (PaymentNumber),

    CONSTRAINT FK_PurchasePayments_Invoices
        FOREIGN KEY (PurchaseInvoiceID) REFERENCES dbo.PurchaseInvoices(PurchaseInvoiceID),

    CONSTRAINT CK_PurchasePayments_Amount CHECK (Amount > 0),

    CONSTRAINT CK_PurchasePayments_Method CHECK
    (
        PaymentMethod IN (N'Cash', N'Card', N'BankTransfer', N'Other')
    )
);

-- ==========================================================
-- TABLE 14: STOCK MOVEMENTS
-- ==========================================================

CREATE TABLE dbo.StockMovements
(
    StockMovementID INT IDENTITY(1,1) NOT NULL,

    ProductID INT NOT NULL,

    WarehouseID INT NOT NULL,

    MovementDate DATETIME2(0) NOT NULL
        CONSTRAINT DF_StockMovements_Date DEFAULT SYSDATETIME(),

    MovementType NVARCHAR(20) NOT NULL,

    QuantityIn DECIMAL(18,3) NOT NULL DEFAULT 0,

    QuantityOut DECIMAL(18,3) NOT NULL DEFAULT 0,

    ReferenceType NVARCHAR(30) NULL,

    ReferenceID INT NULL,

    Notes NVARCHAR(300) NULL,

    CreatedAt DATETIME2(0) NOT NULL
        CONSTRAINT DF_StockMovements_CreatedAt DEFAULT SYSDATETIME(),

    CONSTRAINT PK_StockMovements PRIMARY KEY (StockMovementID),

    CONSTRAINT FK_StockMovements_Products
        FOREIGN KEY (ProductID) REFERENCES dbo.Products(ProductID),

    CONSTRAINT FK_StockMovements_Warehouses
        FOREIGN KEY (WarehouseID) REFERENCES dbo.Warehouses(WarehouseID),

    CONSTRAINT CK_StockMovements_Type CHECK
    (
        MovementType IN
        (
            N'Opening',
            N'Purchase',
            N'Sale',
            N'AdjustmentIn',
            N'AdjustmentOut',
            N'SalesReturn',
            N'PurchaseReturn'
        )
    ),

    CONSTRAINT CK_StockMovements_Quantities CHECK
    (
        (
            MovementType IN
            (
                N'Opening',
                N'Purchase',
                N'AdjustmentIn',
                N'SalesReturn'
            )
            AND QuantityIn > 0
            AND QuantityOut = 0
        )
        OR
        (
            MovementType IN
            (
                N'Sale',
                N'AdjustmentOut',
                N'PurchaseReturn'
            )
            AND QuantityOut > 0
            AND QuantityIn = 0
        )
    )
);

-- ==========================================================
-- INDEXES
-- ==========================================================

CREATE INDEX IX_Products_Name
ON dbo.Products(ProductName);

CREATE INDEX IX_Products_Category
ON dbo.Products(CategoryID);

CREATE UNIQUE INDEX UX_Products_Barcode
ON dbo.Products(Barcode)
WHERE Barcode IS NOT NULL;

CREATE INDEX IX_Customers_Name
ON dbo.Customers(CustomerName);

CREATE INDEX IX_Suppliers_Name
ON dbo.Suppliers(SupplierName);

CREATE INDEX IX_SalesInvoices_Date
ON dbo.SalesInvoices(InvoiceDate);

CREATE INDEX IX_SalesInvoices_Customer
ON dbo.SalesInvoices(CustomerID);

CREATE INDEX IX_SalesInvoiceItems_Invoice
ON dbo.SalesInvoiceItems(SalesInvoiceID);

CREATE INDEX IX_PurchaseInvoices_Date
ON dbo.PurchaseInvoices(InvoiceDate);

CREATE INDEX IX_PurchaseInvoices_Supplier
ON dbo.PurchaseInvoices(SupplierID);

CREATE INDEX IX_PurchaseInvoiceItems_Invoice
ON dbo.PurchaseInvoiceItems(PurchaseInvoiceID);

CREATE INDEX IX_SalesReceipts_Invoice
ON dbo.SalesReceipts(SalesInvoiceID);

CREATE INDEX IX_PurchasePayments_Invoice
ON dbo.PurchasePayments(PurchaseInvoiceID);

CREATE INDEX IX_StockMovements_ProductWarehouseDate
ON dbo.StockMovements(ProductID, WarehouseID, MovementDate);

-- ==========================================================
-- DEMONSTRATION MASTER DATA
-- ==========================================================

INSERT INTO dbo.Categories
(
    CategoryCode,
    CategoryName,
    Description
)
VALUES
(N'ELEC', N'Electronics', N'Electronic products'),
(N'ACC', N'Computer Accessories', N'Computer accessories'),
(N'OFFICE', N'Office Equipment', N'Office products'),
(N'NETWORK', N'Networking', N'Network devices');

INSERT INTO dbo.Units
(
    UnitCode,
    UnitName,
    UnitSymbol
)
VALUES
(N'PCS', N'Piece', N'PCS'),
(N'BOX', N'Box', N'BOX'),
(N'CTN', N'Carton', N'CTN');

INSERT INTO dbo.Warehouses
(
    WarehouseCode,
    WarehouseName,
    Location
)
VALUES
(N'WH-001', N'Main Warehouse', N'Main Location');

-- ==========================================================
-- DEMONSTRATION PRODUCTS
-- ==========================================================

INSERT INTO dbo.Products
(
    ProductCode,
    ProductName,
    CategoryID,
    UnitID,
    PurchasePrice,
    SalePrice,
    MinimumStock
)
SELECT
    V.ProductCode,
    V.ProductName,
    C.CategoryID,
    U.UnitID,
    V.PurchasePrice,
    V.SalePrice,
    V.MinimumStock
FROM
(
    VALUES
    (N'PRD-001', N'Laptop 15.6 Inch', N'ELEC', N'PCS', CAST(15000 AS DECIMAL(18,2)), CAST(17500 AS DECIMAL(18,2)), CAST(2 AS DECIMAL(18,3))),
    (N'PRD-002', N'Wireless Mouse', N'ACC', N'PCS', CAST(180 AS DECIMAL(18,2)), CAST(250 AS DECIMAL(18,2)), CAST(5 AS DECIMAL(18,3))),
    (N'PRD-003', N'Keyboard', N'ACC', N'PCS', CAST(300 AS DECIMAL(18,2)), CAST(420 AS DECIMAL(18,2)), CAST(5 AS DECIMAL(18,3))),
    (N'PRD-004', N'Monitor 24 Inch', N'ELEC', N'PCS', CAST(3600 AS DECIMAL(18,2)), CAST(4200 AS DECIMAL(18,2)), CAST(2 AS DECIMAL(18,3))),
    (N'PRD-005', N'Laser Printer', N'OFFICE', N'PCS', CAST(5200 AS DECIMAL(18,2)), CAST(6100 AS DECIMAL(18,2)), CAST(1 AS DECIMAL(18,3))),
    (N'PRD-006', N'Wi-Fi Router', N'NETWORK', N'PCS', CAST(850 AS DECIMAL(18,2)), CAST(1100 AS DECIMAL(18,2)), CAST(3 AS DECIMAL(18,3))),
    (N'PRD-007', N'USB Flash 64GB', N'ACC', N'PCS', CAST(220 AS DECIMAL(18,2)), CAST(320 AS DECIMAL(18,2)), CAST(5 AS DECIMAL(18,3))),
    (N'PRD-008', N'Headset', N'ACC', N'PCS', CAST(450 AS DECIMAL(18,2)), CAST(650 AS DECIMAL(18,2)), CAST(3 AS DECIMAL(18,3)))
) AS V
(
    ProductCode,
    ProductName,
    CategoryCode,
    UnitCode,
    PurchasePrice,
    SalePrice,
    MinimumStock
)
INNER JOIN dbo.Categories C
    ON C.CategoryCode = V.CategoryCode
INNER JOIN dbo.Units U
    ON U.UnitCode = V.UnitCode;

-- ==========================================================
-- DEMONSTRATION CUSTOMERS
-- ==========================================================

INSERT INTO dbo.Customers
(
    CustomerCode,
    CustomerName
)
VALUES
(N'CUS-001', N'Walk-in Customer'),
(N'CUS-002', N'Ahmed Demo Customer'),
(N'CUS-003', N'Noor Trading Demo');

-- ==========================================================
-- DEMONSTRATION SUPPLIERS
-- ==========================================================

INSERT INTO dbo.Suppliers
(
    SupplierCode,
    SupplierName
)
VALUES
(N'SUP-001', N'Technology Supply Demo'),
(N'SUP-002', N'Office Supply Demo'),
(N'SUP-003', N'Network Supply Demo');

-- ==========================================================
-- OPENING STOCK
-- ==========================================================

INSERT INTO dbo.StockMovements
(
    ProductID,
    WarehouseID,
    MovementDate,
    MovementType,
    QuantityIn,
    QuantityOut,
    ReferenceType,
    ReferenceID,
    Notes
)
SELECT
    P.ProductID,
    W.WarehouseID,
    SYSDATETIME(),
    N'Opening',
    V.OpeningQuantity,
    0,
    N'INITIAL_SEED',
    P.ProductID,
    N'Demonstration opening stock'
FROM
(
    VALUES
    (N'PRD-001', CAST(5 AS DECIMAL(18,3))),
    (N'PRD-002', CAST(20 AS DECIMAL(18,3))),
    (N'PRD-003', CAST(15 AS DECIMAL(18,3))),
    (N'PRD-004', CAST(8 AS DECIMAL(18,3))),
    (N'PRD-005', CAST(3 AS DECIMAL(18,3))),
    (N'PRD-006', CAST(10 AS DECIMAL(18,3))),
    (N'PRD-007', CAST(30 AS DECIMAL(18,3))),
    (N'PRD-008', CAST(12 AS DECIMAL(18,3)))
) AS V(ProductCode, OpeningQuantity)
INNER JOIN dbo.Products P
    ON P.ProductCode = V.ProductCode
CROSS JOIN dbo.Warehouses W
WHERE W.WarehouseCode = N'WH-001';

-- ==========================================================
-- REGISTER SCHEMA VERSION
-- ==========================================================

INSERT INTO dbo.SchemaVersion
(
    VersionNumber,
    VersionName
)
VALUES
(
    1,
    N'Sales Inventory ERP Database Initial Schema'
);

COMMIT TRANSACTION;

PRINT 'SCHEMA_CREATED_SUCCESSFULLY';

END TRY

BEGIN CATCH

    IF XACT_STATE() <> 0
        ROLLBACK TRANSACTION;

    THROW;

END CATCH;


