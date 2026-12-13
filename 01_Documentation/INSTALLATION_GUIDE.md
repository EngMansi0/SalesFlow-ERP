# Installation Guide

## Requirements
- Windows 10/11
- .NET SDK 10
- SQL Server 2022/2025 (Express, Developer or LocalDB) with Windows Authentication

## New machine (automatic)
Run `setup.ps1` from the project root (see README.md). It creates `SalesInventoryDB` if missing, runs
`01_CreateSchema.sql`, `02_SchemaV2_UsersAudit.sql` and `03_LoadCompanyData.sql`, writes
`02_Application/SalesInventory.Web/appsettings.Local.json` (connection string + first admin, never committed to Git)
and builds the app. It never drops or deletes anything; the company data is loaded only into a new database.

## New machine (manual)
1. Create the database `SalesInventoryDB`, then run `01_CreateSchema.sql`, `02_SchemaV2_UsersAudit.sql` and `03_LoadCompanyData.sql` in SSMS, in this order.
2. Create `02_Application/SalesInventory.Web/appsettings.Local.json` with `ConnectionStrings:DefaultConnection` (if the server is not `localhost`) and a `SeedAdmin` section (`UserName`, `FullName`, `Password`). When AppUsers is empty, the admin is created with that password on the first start.

## Run
```powershell
cd C:\ERPProjects\SalesInventorySystem
.\run.ps1
```
or
```powershell
cd C:\ERPProjects\SalesInventorySystem\02_Application\SalesInventory.Web
dotnet run --launch-profile salesflow
```
Then open **http://localhost:5280**. The default `http` profile (port 5264) still exists.

## Run the tests
```powershell
cd C:\ERPProjects\SalesInventorySystem\05_Testing
python e2e_test.py http://localhost:5280 admin "<admin password>"
```
The app must be running on port 5280.

> **Warning:** the automated test creates its own records (codes `TST-`, `PRD-T`, `CUS-T`, `SUP-T`, notes containing `TEST`) inside the database it runs against. The database now holds the company's real data, so run the test only on a copy of the database, or restore the backup afterwards. Never pass `--seed`.

## Initial company data
The database was reset on 2026-12-11 (`01_Database/Maintenance/DataReset_20261211_DELETES_ALL_DATA.sql`, after a verified backup) and filled with a year of activity for a computer and accessories trading company by `01_Database/Seed/seed_computer_store.py`. That script enters everything through the application's own screens and refuses to run on a database that is not empty.
