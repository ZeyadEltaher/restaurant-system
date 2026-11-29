# Restaurant Management — MVP

A Windows/Linux desktop application for managing ingredient units and inventory operations. The first release focuses on reliable stock recording, package-level traceability, and inventory valuation.

## Requirements

- .NET SDK 10.0
- A desktop environment supported by Avalonia UI

## Run locally

```bash
dotnet restore Restaurant.slnx
dotnet build Restaurant.slnx
dotnet run --project Restaurant.Desktop/Restaurant.Desktop.csproj
```

The application creates its SQLite database under the current user's local application data directory:

- Linux: `~/.local/share/Restaurant/restaurant.db` (location may vary by .NET platform defaults)
- Windows: `%LOCALAPPDATA%\Restaurant\restaurant.db`

Database migrations are applied automatically when the desktop application starts. The initial migration also inserts the built-in units (mass, volume, and count).

## MVP features

### Ingredients and units
- Create and edit ingredients, select their base unit, enable/disable them, and configure ingredient-specific units.
- Define packaging units and conversion factors.
- Create custom units.
- Select the current physical stock package for an ingredient.

### Inventory
- Record opening stock once per ingredient.
- Record purchases as one or more package groups.
- Record consumption and waste.
- Record stock adjustments in and out.
- Return a remaining physical package to the supplier.
- Track package quantities, remaining values, and transaction movements.
- Keep inventory quantities and monetary values in fixed-point storage (six decimal places for quantities; piastres for EGP values).
- Preserve transaction history and package-level valuation.

## Tests and CI

Run the full test suite:

```bash
dotnet test Restaurant.slnx
```

GitHub Actions runs restore, Release build, and tests for pushes and pull requests.

## Current MVP boundaries

This release is an inventory foundation, not a complete restaurant ERP. Sales/orders, recipes and recipe costing, supplier/customer management, user accounts/permissions, multi-branch support, reporting/export, backup/restore UI, and production deployment packaging are outside the current MVP.

Before a customer rollout, validate the app on the target machine, take a database backup, and perform a full acceptance run using representative ingredient and package data.
