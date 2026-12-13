# Testing Report

**Date:** 2026-12-10 · **Build:** succeeded, 0 errors · **Automated E2E:** `05_Testing/e2e_test.py` → **43/43 passed** (output in `05_Testing/e2e_last_run.txt`)

The tests run over real HTTP against the running app (cookies, CSRF tokens) and check results directly in SQL Server.

| Area | Verified |
|---|---|
| Startup & DB | App starts; login works; wrong password rejected; anonymous user redirected to login |
| Master data | Category create + duplicate rejected; customer create + invalid rejected; supplier create; product create + negative price rejected |
| Stock | Opening adjustment; adjustment-out beyond stock rejected; balance = in − out; no negative stock anywhere |
| Purchases | Posted invoice: 500 / 14% → 70 / 570 stored; stock +5 |
| Sales | 3 × 150 − 10 = 440, −20 discount, +58.80 tax = 478.80; stock −3 |
| Rollback | Oversell refused, and invoice and movement counts unchanged (transaction rolled back) |
| Validation | Invalid discount, negative quantity refused |
| Drafts & posting | Draft has no stock effect; posting reduces stock; posting twice creates no duplicate movement |
| Receipts / payments | Partial receipt, over-payment refused, full settlement, supplier payment |
| Cancel | Blocked when receipts exist; cancelling posted sale returns stock |
| Authorization | Sales employee: blocked from /Users and /Purchases/Create, cannot post, can save a draft; password stored hashed |
| Security | POST without antiforgery token → 400 |
| Audit & integrity | Audit rows written; stored invoice totals equal sum of items |

## Manual browser checks
- Every page returns 200 for the admin (crawl), and an unknown URL returns the 404 page.
- All 9 reports return 200, both on screen and as CSV.
- Dashboard figures were compared against SQL queries.
- Checked by eye: Arabic RTL and English LTR; invoice A4 print; stock card; mobile layout at 375 px, including the menu toggle.

## Current data (after the 2026-12-11 reset)
The old test and demo data was removed after a verified backup (`SalesInventoryDB_BeforeDataReset_20261211.bak`). The database was then filled through the app's own screens with a year of a computer and accessories company's activity:
- 9 categories, 4 units, 2 warehouses (Cairo and Alexandria), 31 products, 10 customers, 5 suppliers;
- 103 purchase invoices, 182 sales invoices, 199 receipts, 129 supplier payments, 694 stock movements.

Checks run on the new data, all with zero problems: negative stock, totals vs. lines, overpaid invoices, receipts dated before their invoice, posted invoices without stock movements, any remaining test/demo text. A crawl of 44 pages returned 200 for every one.

## Not covered by automation
- Visual rendering is checked manually only.
- Concurrency stress was not tested. SERIALIZABLE transactions are used, but load was not measured.
- Print-to-PDF depends on the browser.
