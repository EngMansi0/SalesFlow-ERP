# SALESFLOW ERP: Project Overview

**Product:** SALESFLOW ERP, a Sales & Inventory Management System
**Developer:** Eng. Mohamed Ahmed Mansy (م. محمد أحمد منسي)
**Type:** Local web-based ERP running on a Windows machine
**Stack:** ASP.NET Core 10 Razor Pages · EF Core 10 (Database First) · Microsoft SQL Server (`localhost`, `SalesInventoryDB`)
**Languages:** Arabic (RTL, default) and English (LTR), switchable from the top bar

## Purpose
SALESFLOW ERP tracks a trading company's goods and money in one database:
- what was bought and sold
- how much stock is in each warehouse
- what customers owe and what is owed to suppliers

## Modules
| Module | What it does |
|---|---|
| Dashboard | KPIs, sales vs purchases chart, inventory by category, recent activity; all figures come from live queries |
| Products / Categories / Units | Master data with search, filters, activation, barcode, prices, minimum stock |
| Customers / Suppliers | Contact data, opening balance, running account statement |
| Warehouses | Warehouse master data and current stock per warehouse |
| Sales | Multi-line invoices, discount and tax, draft or post, cancel, A4 print |
| Purchases | Same as Sales, but increases stock |
| Receipts / Payments | Customer receipts and supplier payments linked to invoices, with outstanding balance and print |
| Inventory | Balances, movement history, stock card, adjustments (opening / in / out) |
| Reports | 9 reports with date filter, print (PDF via browser) and Excel (CSV) export |
| Users & Audit | 7 roles, hashed passwords, audit log of critical operations |

## Key design rule
Stock is never stored as a number. It is always computed as `SUM(QuantityIn) - SUM(QuantityOut)` from `StockMovements`, so every change in stock has a source document.

## Where things are
| Folder | Content |
|---|---|
| `01_Database/SQL_Scripts` | Schema script v1 and additive v2 script |
| `01_Documentation` | This documentation |
| `02_Application/SalesInventory.Web` | The web application |
| `04_Delivery` | Course delivery PDF and its generator, screenshots |
| `05_Testing` | Audit, end-to-end tests, last test output, local credentials, file backups |
