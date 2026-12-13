# Security Guide

| Control | Implementation |
|---|---|
| Authentication | Cookie auth (`SalesFlow.Auth`), HttpOnly, SameSite=Strict, 8 h sliding expiration; failed logins show one generic message and are audited (there is no account lockout) |
| Password storage | ASP.NET Core `PasswordHasher` (PBKDF2, salted); never plain text |
| Authorization | Fallback policy requires login. Roles: Administrator, SalesManager, SalesEmployee, InventoryManager, PurchasingManager, Accountant, Viewer. Every POST handler re-checks permissions on the server (not only hidden buttons) |
| CSRF | Antiforgery token on all forms (cookie `SalesFlow.Csrf`); verified: a POST without a token returns 400 |
| SQL injection | EF Core LINQ only (parameterized); no string-built SQL |
| Input validation | Data annotations + service-level rules + DB CHECK/UNIQUE constraints |
| Double submit | Submit buttons disabled after the first click; the unique movement index blocks duplicate stock movements |
| Errors | Friendly `/Error` page; detailed errors only in Development; business and SQL errors become user messages |
| Audit | `AuditLogs`: login, failed login, create/edit, post, cancel, receipt, payment, adjustment, user changes |
| Secrets | Connection string uses Windows Authentication (no password). The first-admin password lives only in `appsettings.Local.json`, which `setup.ps1` writes on each computer and `.gitignore` keeps out of Git |

## Before real use
- Change the admin password, and deactivate or change any demo role users created by `e2e_test.py --seed`.
- Remove the `SeedAdmin` section from `appsettings.Local.json` after the first sign-in.
- Run in the Production environment, with HTTPS (profile `https`).
