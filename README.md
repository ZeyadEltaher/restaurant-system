# Restaurant Management — MVP

A cross-platform desktop application for ingredient setup and package-based inventory management, built with .NET 10, EF Core, SQLite, and Avalonia UI.

## Quick start

Requirements: .NET 10 SDK and a desktop environment supported by Avalonia.

```bash
dotnet restore Restaurant.slnx
dotnet build Restaurant.slnx --configuration Release
dotnet run --project Restaurant.Desktop/Restaurant.Desktop.csproj
```

The app creates its SQLite database in the current user's local application data directory:

- Linux: `~/.local/share/Restaurant/restaurant.db`
- Windows: `%LOCALAPPDATA%\Restaurant\restaurant.db`

EF Core migrations run automatically on startup. Built-in units are inserted by the initial migration. Keep a copy of the database file before upgrading or moving a customer installation.

## Included MVP workflows

### Ingredients and units
- Create, edit, activate, and deactivate ingredients.
- Select a base measurement unit.
- Configure ingredient-specific measurement and packaging units.
- Measurement-unit conversion factors convert quantities to the base unit. Package contents are entered separately in base units; a packaging-unit factor is not multiplied into package contents.
- Create reusable units and define conversion factors.
- Choose the Current Stock Source manually for each ingredient.

### Inventory
- Record opening stock once per ingredient.
- Record purchases in package groups, with package count, quantity per package, and total purchase value.
- Record consumption and waste using measurement units.
- Record Adjustment In with a manually entered inventory value.
- Record Adjustment Out using the same stock source and valuation rules as consumption.
- Return eligible supplier packages.
- Review the latest inventory transaction history, including package movements.

## Current Stock Source and valuation rules

- Each ingredient has one manually selected physical package as its Current Stock Source.
- Changing the source does not change any package quantity or value. The application warns when other opened packages exist, including packages under other packaging units.
- The application never silently switches to another package.
- Consumption, Waste, and Adjustment Out show a shortage warning before saving. The operator can change the source or continue anyway.
- If an operation exceeds the positive quantity in the selected package, the deficit stays on that same package. Repeated operations continue its negative balance (for example, `5 - 7 = -2`, then `-2 - 3 = -5`).
- Only the positive quantity available in the package carries its remaining cost. The excess quantity is valued at zero, and package remaining value never becomes negative.
- A newly created package with its full original quantity is Unopened. Once changed by a stock operation, a positive package is Opened; a zero balance is Empty; a negative balance remains Opened. Returned packages cannot be selected as a source. Existing legacy negative quantities in unassigned stock are not silently reassigned to a package; they require an explicit stock reconciliation.
- Adjustment In adds quantity and the operator-entered value to the Current Stock Source. It can recover a negative balance and can make the remaining quantity exceed the original package quantity.
- Purchase Return is allowed only for a non-current package with positive remaining quantity. Current, empty, negative, and already-returned packages are rejected.

## Build and test

```bash
dotnet build Restaurant.slnx --configuration Release
dotnet test Restaurant.slnx --configuration Release
```

GitHub Actions runs restore, Release build, and the test suite on pushes and pull requests. The separate packaging workflow creates self-contained Windows x64 and Linux x64 desktop artifacts. Download them from the successful **Desktop Packages** run under GitHub Actions → Artifacts. On Linux, run the `Restaurant.Desktop` executable from the extracted folder; on Windows, run `Restaurant.Desktop.exe`.

## Customer acceptance checklist

- [ ] Launch on a clean machine and verify the SQLite database and migrations initialize automatically.
- [ ] Create an ingredient, configure its base measurement unit, and add measurement and packaging units.
- [ ] Record opening stock, then manually choose a Current Stock Source.
- [ ] Record a purchase with multiple packages and verify the package values add up to the purchase value.
- [ ] Consume and waste part of a package; verify the same package and its remaining value update.
- [ ] Attempt consumption, waste, and Adjustment Out beyond the positive package balance; verify the warning offers Change source and Continue anyway.
- [ ] Continue despite a shortage and verify the same package becomes negative and the excess quantity receives zero cost.
- [ ] Apply Adjustment In with a manual value to recover a negative package balance.
- [ ] Change the Current Stock Source while other packages are opened and verify the warning lists them without changing stock.
- [ ] Return a non-current package with positive remaining stock; verify current, empty, negative, and returned packages are rejected.
- [ ] Review transaction history and verify package movement IDs and signed quantities/values.
- [ ] Close the application, back up the SQLite database file, and verify the backup can be restored.

## Current implementation boundaries

Ingredient and package-based inventory operations are implemented. Menu item and recipe foundations are being added in Phase 3: menu-item persistence/editor, recipe persistence and validation, unit-conversion snapshots, optional ingredient lines, preparation notes, and an initial current-stock-based recipe-cost estimate. Full recipe authoring UI and acceptance verification are still in progress. Sales/orders, POS, tax/service charge, payments, supplier purchasing, user accounts/permissions, multi-branch support, reporting/export, and a backup/restore management screen are not included yet.

Before a customer rollout, run the full acceptance checklist with representative data on the target operating system and verify the customer's backup procedure.
