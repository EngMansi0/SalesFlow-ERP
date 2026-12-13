# Modules Documentation

| Module | URL | Roles that can change data | Notes |
|---|---|---|---|
| Dashboard | `/` | (read: all) | Range month/quarter/year/custom; 8 KPIs; charts; recent sales, purchases, movements, receipts |
| Products | `/Products` | Admin, Inventory Mgr, Purchasing Mgr | Search, category and status filters (incl. *low stock*), sort, pagination; details page = stock card |
| Categories | `/Categories` | same | Inline create/edit, activate/deactivate |
| Units | `/Units` | same | Code, name, symbol, status |
| Warehouses | `/Warehouses` | Admin, Inventory Mgr | Details show stock per product |
| Customers | `/Customers` | Admin, Sales Mgr, Sales Emp, Accountant | Running statement: opening + invoices − receipts |
| Suppliers | `/Suppliers` | Admin, Purchasing Mgr, Accountant | Running statement with purchases and payments |
| Sales | `/Sales` | create: Admin, Sales Mgr, Sales Emp · post/cancel: Admin, Sales Mgr | Draft or post; stock checked on post; cancel adds reverse movements; A4 print AR/EN |
| Purchases | `/Purchases` | Admin, Purchasing Mgr | Post increases stock |
| Receipts | `/Receipts` | Admin, Sales Mgr, Accountant | Linked to a posted sales invoice; cannot exceed the outstanding balance; print |
| Payments | `/Payments` | Admin, Purchasing Mgr, Accountant | Linked to a posted purchase invoice |
| Inventory | `/Inventory`, `/Inventory/Movements`, `/Inventory/Adjust` | adjust: Admin, Inventory Mgr | Adjustment types: Opening, AdjustmentIn, AdjustmentOut, with a reason |
| Reports | `/Reports` | (read: all roles) | Sales, Purchases, Inventory, Stock Movements, Customer Balances, Supplier Balances, Product Performance, Low Stock, Profitability (estimate); print and CSV |
| Search | `/Search?q=` | all | Products, customers, suppliers, invoices, receipts, payments |
| Users | `/Users`, `/Users/Audit` | Admin only | Create/edit users and roles; permission matrix; audit log viewer |
| Account | `/Account/Login`, `/Account/ChangePassword` | all | Logout is POST + CSRF |

## Invoice life cycle
`Draft` → (post) → `Posted` → (cancel, only if no receipts or payments) → `Cancelled`
- Post: writes one movement per line in a SERIALIZABLE transaction. A sale is refused if the quantity is more than the balance.
- Cancel: writes reverse movements (SalesReturn / PurchaseReturn). Nothing is deleted.

## Totals (server side)
`Line = Qty × Price − LineDiscount` · `Sub = Σ Lines` · `Tax = (Sub − InvoiceDiscount) × Rate` · `Total = Sub − Discount + Tax`
All values are decimal, rounded AwayFromZero to 2 places. Whatever totals the browser shows are a preview only.
