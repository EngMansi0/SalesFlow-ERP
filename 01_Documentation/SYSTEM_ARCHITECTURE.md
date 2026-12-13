# System Architecture

```
Browser ──HTTP──> ASP.NET Core 10 (Kestrel, localhost:5280)
                    ├─ Middleware: exception handler, status pages, static files, auth, antiforgery
                    ├─ Razor Pages (Pages/*)  ── thin PageModels, inherit AppPageModel
                    ├─ Filters: BusinessExceptionFilter (business/SQL errors → friendly message)
                    ├─ Services (Services/*)  ── business rules, transactions
                    └─ SalesInventoryDbContext (EF Core 10, Database First)
                                   │
                                   ▼
                       SQL Server · SalesInventoryDB
```

## Layers
| Layer | Location | Responsibility |
|---|---|---|
| Presentation | `Pages/**`, `Pages/Shared/*`, `wwwroot/css`, `wwwroot/js` | Layout, forms, tables, print views, client-side preview of totals (never trusted) |
| Page models | `Pages/**/*.cs`, `Pages/AppPageModel.cs` | Binding, validation, calling services, notifications |
| Business services | `Services/CoreServices.cs`, `Services/InvoiceServices.cs`, `Services/DashboardReportServices.cs` | Stock calculation, invoice posting and cancelling, receipts and payments, numbering, dashboard and reports |
| Infrastructure | `Infrastructure/Core.cs`, `Infrastructure/BusinessExceptionFilter.cs` | Localization (`Lang`), permissions (`Perms`), audit, invoice calculator, error mapping |
| Data | `Models/Database/*` | Scaffolded entities and DbContext, plus a partial for AppUsers and AuditLogs |

## Main services
- **StockService**: balance per product and warehouse from `StockMovements`.
- **SalesService / PurchaseService**:
  - create a draft, or create and post;
  - post inside a SERIALIZABLE transaction (writes the stock movements and re-checks stock);
  - cancel (writes reverse movements; blocked when payments exist).
- **ReceiptService / PaymentService**: amount must be between 0 and the outstanding balance; runs in a transaction.
- **DocumentNumberService**: `SI-YYYY-00001`, `PI-…`, `RC-…`, `PP-…`.
- **InvoiceCalculator**: decimal arithmetic, rounding AwayFromZero to 2 decimals.
- **DashboardService / ReportService**: projections with GroupBy on the server, no N+1 queries.
- **AuditService**: writes to `AuditLogs`.

## Cross-cutting
- **Localization:** `Lang` service, `L.T("عربي","English")`, cookie `SalesFlow.Lang`, endpoint `/lang/{code}`.
- **Authorization:** cookie auth, a fallback policy that requires login, role arrays in `Perms`, an admin-only `/Users` folder.
- **Errors:** `/Error` page for 404, 403 and 500; no stack traces outside Development.
- **Charts:** pure SVG rendered on the server, no external CDN, so it works fully offline.
