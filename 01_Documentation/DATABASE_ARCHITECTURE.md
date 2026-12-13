# Database Architecture

Server `localhost` · database `SalesInventoryDB` · Windows Authentication · Database First.

## Tables (16)
| # | Table | Purpose |
|---|---|---|
| 1 | Categories | Product categories |
| 2 | Units | Units of measure |
| 3 | Products | Items, FK to Category and Unit, prices, minimum stock, barcode |
| 4 | Warehouses | Storage locations |
| 5 | Customers | Customers with opening balance |
| 6 | Suppliers | Suppliers with opening balance |
| 7 | SalesInvoices | Sales header: customer, warehouse, totals, status |
| 8 | SalesInvoiceItems | Sales lines (resolves Sales ↔ Products M:M); computed LineTotal |
| 9 | SalesReceipts | Customer payments per sales invoice |
| 10 | PurchaseInvoices | Purchase header |
| 11 | PurchaseInvoiceItems | Purchase lines (resolves Purchases ↔ Products M:M) |
| 12 | PurchasePayments | Supplier payments per purchase invoice |
| 13 | StockMovements | Every stock in/out, with ReferenceType/ReferenceID |
| 14 | SchemaVersion | Applied schema versions (1, 2) |
| 15 | AppUsers | *(v2)* Users, roles, PBKDF2 password hash |
| 16 | AuditLogs | *(v2)* Who did what, on which entity, when |

## Relationships
14 foreign keys, all 1:M. The two `*InvoiceItems` tables turn the invoice ↔ product M:M relationship into two 1:M relationships. There is no 1:1 relationship. AppUsers, AuditLogs and SchemaVersion are standalone.

## Integrity
- **UNIQUE** on codes, barcode, invoice, receipt and payment numbers, and user name.
- **CHECK** constraints:
  - prices, quantities and amounts ≥ 0;
  - discount ≤ subtotal;
  - Status ∈ {Draft, Posted, Cancelled};
  - PaymentMethod ∈ {Cash, Card, BankTransfer, Other};
  - MovementType ∈ {Opening, Purchase, Sale, SalesReturn, PurchaseReturn, AdjustmentIn, AdjustmentOut}.
- **Filtered unique index** `UX_StockMovements_Reference` on (ReferenceType, ReferenceID, ProductID, MovementType). It stops the same document from creating a duplicate movement (added in v2).

## Schema history
| Version | Script | Change |
|---|---|---|
| 1 | `01_Database/SQL_Scripts/01_CreateSchema.sql` | Original 14 tables |
| 2 | `01_Database/SQL_Scripts/02_SchemaV2_UsersAudit.sql` | Additive only: AppUsers, AuditLogs, filtered unique index. No existing table or row was changed or deleted. |

Backup taken before v2: `E:\سيرفر\MSSQL17.MSSQLSERVER\MSSQL\Backup\SalesInventoryDB_BeforeV2_20261210.bak` (RESTORE VERIFYONLY passed).

## Stock rule
`Balance(product, warehouse) = SUM(QuantityIn) − SUM(QuantityOut)` over `StockMovements`. There is no WarehouseStocks table, by design.
