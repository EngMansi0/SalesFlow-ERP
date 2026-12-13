# Known Limitations

1. **Excel export is CSV** (UTF-8 with BOM, opens in Excel). No native .xlsx was produced, to avoid adding packages.
2. **PDF export is the browser's "Save as PDF"** from the print views (A4 layouts are provided).
3. **Profitability report is an estimate.** It uses the average purchase cost per product; there are no FIFO/cost layers in the schema.
4. **No warehouse transfers.** The `StockMovements.MovementType` CHECK constraint has no Transfer type, and changing it was out of scope.
5. **No sales or purchase returns screens.** Cancelling a whole invoice is supported; partial returns are not.
6. **Opening stock movements are dated 2026-12-10** (the day they were entered). Stock cards show Opening first regardless of date.
7. **Initial data is a reconstructed year (2026-01-01 → 2026-12-10)** for a computer and accessories company, entered through the app's screens by `seed_computer_store.py`. Customer and supplier names are invented, not real companies, and product prices are approximate Egyptian market prices.
8. **Single company and currency (EGP).** Tax is one rate per invoice.
9. **Port 5264** (the default `http` profile) was held by a previously started instance (PID 12080) during development. Use the `salesflow` profile on port 5280, or stop the old instance.
10. **No email or password reset.** An administrator resets passwords from the Users screen.
