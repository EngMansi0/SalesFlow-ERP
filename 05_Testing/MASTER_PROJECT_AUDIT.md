# SALESFLOW ERP — Master Project Audit (Phase 1)

Date: 2026-12-10
Scope: read-only audit. No code, files, or database objects were changed.

---

## 1. Source requirements

The project has two requirement sources:

### 1.1 Course delivery format (PDF: "طريقة تسليم مشروع مادة قواعد بيانات 1")

| # | Required deliverable | Current status |
|---|----------------------|----------------|
| 1 | Cover page (registration form) | **Missing** |
| 2 | Introduction (½–1 page) | **Missing** (only short README/PROJECT_INFO) |
| 3 | Table of entities + attributes | **Missing** as a document (data exists in schema) |
| 4 | Sample data for each table | **Partially available** in the DB (see §3.2); not documented |
| 5 | ERD (entities, attributes, 1-1 / 1-M / M-M) | **Missing** — `03_Design/ERD` is empty |
| 6 | ERS (relational schema with PK/FK) | **Missing** — `03_Design/ERS` is empty |
| 7 | SQL script (CREATE TABLE + constraints + indexes) | **Done** — `01_Database/SQL_Scripts/01_CreateSchema.sql` (852 lines) |
| 8 | Practical part (working application) | **Partial** — see §4 |

The course grades the database design first. Items 1–6 are document work that can be generated from the verified schema below.

### 1.2 Master execution prompt (SALESFLOW ERP)
A full ERP specification (auth, roles, 11 modules, reports, printing, AR/EN, tests, docs). Gap analysis in §5.

---

## 2. Environment (verified)

| Item | Value | Verified |
|------|-------|----------|
| .NET SDK | 10.0.405 | yes |
| Project | `02_Application/SalesInventory.Web` (net10.0, Razor Pages) | yes |
| Packages | EF Core SqlServer 10.0.16, EF Core Design 10.0.16 | yes |
| Build | Succeeded, 0 warnings, 0 errors | yes |
| SQL Server | localhost, Windows auth | yes (sqlcmd) |
| Database | SalesInventoryDB, ONLINE | yes |
| Connection string | `appsettings.json`, Integrated Security, no password | yes — no secret in source |
| Launch URL | http://localhost:5264 (https 7247) | config only, not run in this audit |
| Git | not a git repository | — |

---

## 3. Database audit

### 3.1 Tables (14) and row counts

| Table | Rows | Table | Rows |
|-------|-----:|-------|-----:|
| Categories | 4 | SalesInvoices | 0 |
| Units | 3 | SalesInvoiceItems | 0 |
| Products | 8 | SalesReceipts | 0 |
| Warehouses | 1 | PurchaseInvoices | 0 |
| Customers | 3 | PurchaseInvoiceItems | 0 |
| Suppliers | 3 | PurchasePayments | 0 |
| StockMovements | 8 (all `Opening`, total in = 103) | SchemaVersion | 1 (v1 "Initial Schema") |

Not present (as the master prompt states): **Users, WarehouseStocks, SalesPayments**.
No stored procedures, views, triggers, or functions.

### 3.2 Relationships (14 FKs) — all 1-to-many

```
Categories 1─M Products M─1 Units
Customers  1─M SalesInvoices    M─1 Warehouses
Suppliers  1─M PurchaseInvoices M─1 Warehouses
SalesInvoices    1─M SalesInvoiceItems    M─1 Products
SalesInvoices    1─M SalesReceipts
PurchaseInvoices 1─M PurchaseInvoiceItems M─1 Products
PurchaseInvoices 1─M PurchasePayments
Products 1─M StockMovements M─1 Warehouses
```

For the PDF's ERD section: **SalesInvoiceItems** and **PurchaseInvoiceItems** are the associative tables that resolve the M-M relationships Invoice ↔ Product (same pattern as the PDF's "تسجيل المواد" between Student and Course). StockMovements resolves Product ↔ Warehouse M-M. There is no 1-1 relationship in the schema.

### 3.3 Constraints (strong — good for grading)
- Unique: all `*Code` columns, invoice/receipt/payment numbers, category/unit names, filtered unique Barcode.
- CHECK: non-negative prices, balances; quantity > 0; line discount ≤ qty × price; invoice amounts consistent; status ∈ {Draft, Posted, Cancelled}; payment method ∈ {Cash, Card, BankTransfer, Other}; movement type list; QuantityIn/QuantityOut direction tied to movement type.
- Computed `LineTotal` on both item tables.
- Indexes on FK and date columns, composite `(ProductID, WarehouseID, MovementDate)` on StockMovements.

### 3.4 Database findings
1. No CHECK that `TotalAmount = SubTotal - DiscountAmount + TaxAmount` — must be enforced by the application.
2. No guard against receipts/payments exceeding the invoice balance — application rule needed.
3. `StockMovements.ReferenceType/ReferenceID` has no FK (by design, polymorphic); duplicate-movement prevention must be done in code or by a future unique index on `(ReferenceType, ReferenceID, ProductID)`.
4. No `CreatedBy` / audit columns — needed later for audit logging (schema change requires approval).
5. Transaction tables are empty: sales/purchase flows have never been exercised.

---

## 4. Application audit

| Area | Finding | Severity |
|------|---------|----------|
| DbContext / entities | Scaffolded correctly (Database First), all 14 tables, matches schema | OK |
| `Program.cs` | DbContext registered; no authentication; `UseAuthorization` with nothing configured; HTTPS redirect only outside Development; dev-only `/diagnostics/database` endpoint | Medium |
| `Pages/Products` | **Real** CRUD against SQL (raw ADO.NET, parameterized, soft-deactivate, stock from StockMovements) | OK — works, but bypasses EF entities; reads all rows (no paging) |
| `Pages/Index` (dashboard) | **Hardcoded numbers** (12,850 / 8,450 / "↑ 12%") | High — violates "no hardcoded statistics" |
| `Pages/Module` (`/{module}`) | Serves Customers, Sales, Receipts, Suppliers, Purchases, Payments, Inventory, OpeningStock, Movements, Reports from an **in-memory static dictionary of fake rows**. Nothing is saved to the database; data is lost on restart and shared across all users | **Critical** — 10 of 11 nav items look functional but are not |
| Layout | Arabic RTL only (`bootstrap.rtl`), Bootstrap, sidebar + topbar; no EN/LTR switch | Medium |
| Security | No login, no roles, no password hashing, no Users table | Critical vs. spec |
| Services / layers | No Services, Repositories, ViewModels folders; logic in PageModels | Medium |
| Tests | No test project | High vs. spec |
| Missing modules | Categories, Units, Warehouses pages; sales/purchase invoice entry; receipts; payments; reports; printing; exports | High |
| Documentation | `01_Documentation` does not exist; `04_Project_Documentation` has one technical txt; `03_Design/*` empty | High for course |
| Backups | Previous phases left backups in `05_Testing/*_Backup_*` and `01_Database/Backup` | OK |

---

## 5. Gap summary vs. master prompt

| Spec item | Status |
|-----------|--------|
| SQL Server + EF Core DB-first | Done |
| Products CRUD | Done (needs paging/search polish) |
| Categories / Units / Warehouses / Customers / Suppliers CRUD | Not implemented (fake page for Customers/Suppliers) |
| Sales & purchase invoices with stock posting in a transaction | Not implemented |
| Receipts / supplier payments | Not implemented (fake page) |
| Stock overview / movements | Stock calc exists in Products only; Inventory/Movements pages are fake |
| Dashboard with real KPIs + charts | Not implemented (hardcoded) |
| Reports, PDF/Excel export, printing | Not implemented |
| Auth + 7 roles + audit log | Not implemented; needs new tables (approval required) |
| Arabic + English | Arabic only |
| Automated tests | None |
| Documentation set | None |

---

## 6. Proposed database additions (NOT applied — need your approval)

Backward-compatible, additive only, no change to existing tables/rows:

- `Users` (UserID, UserName unique, PasswordHash, FullName, IsActive, CreatedAt) — or ASP.NET Core Identity tables (`AspNetUsers`, `AspNetRoles`, …) in the same DB.
- `AuditLog` (AuditLogID, UserName, Action, EntityName, EntityID, Details, CreatedAt).
- Optional: unique filtered index on `StockMovements(ReferenceType, ReferenceID, ProductID) WHERE ReferenceType IS NOT NULL` to block duplicate stock posting.
- `SchemaVersion` row v2.

Procedure: full `BACKUP DATABASE` to `01_Database/Backup` → run reviewed script → verify row counts unchanged.

---

## 7. Recommended order of work

1. **Course deliverables (PDF items 1–7):** generate intro, entity/attribute table, sample-data tables, ERD, ERS, and the SQL script into one Word/PDF document — fastest path to a gradable submission.
2. Replace the fake `Module` page with real modules: Categories, Units, Warehouses, Customers, Suppliers.
3. Purchases → stock in; Sales → stock out (transaction, no negative stock).
4. Receipts / payments with balance checks.
5. Real dashboard + reports + printing.
6. Auth/roles (after DB change approval), EN/LTR, tests, docs.
