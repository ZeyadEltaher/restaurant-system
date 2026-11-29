# Restaurant Management — Inventory, Menu & Recipes

A cross-platform restaurant operations desktop application built with .NET 10, Avalonia UI, EF Core and SQLite. The current delivered scope covers ingredient setup, package-based inventory, menu items and recipe authoring/cost estimates.

## Quick start

Requirements: .NET 10 SDK and a desktop environment supported by Avalonia.

```bash
dotnet restore Restaurant.slnx
dotnet build Restaurant.slnx --configuration Release
dotnet run --project Restaurant.Desktop/Restaurant.Desktop.csproj
```

The database is stored in the current user's local application data directory:

- Linux: `~/.local/share/Restaurant/restaurant.db`
- Windows: `%LOCALAPPDATA%\Restaurant\restaurant.db`

EF Core migrations run automatically at startup. Before upgrading an existing installation, retain a database backup.

## Ingredients and units

- Create, edit, activate and deactivate ingredients.
- Select a system measurement unit as the ingredient's canonical base unit.
- Attach ingredient-specific measurement and packaging units with conversion factors.
- Create and reuse custom unit catalog entries.
- Measurement quantities convert to base units using six-decimal scaled integer arithmetic.
- Purchase package contents are derived from the selected packaging unit's conversion factor; the operator enters package count and total purchase value only.
- Opening-stock original and remaining quantities are entered in the selected packaging unit (including partial packages) and converted to base units before storage.
- All stock package and stock-balance quantities remain stored in scaled base units; adjustment quantities continue to use measurement-unit conversions.

## Inventory

- Record opening stock once per ingredient.
- Record purchases as physical package groups with exact value allocation in piastres.
- Choose one Current Stock Source package manually per ingredient.
- Record consumption, waste, Adjustment In and Adjustment Out.
- Return eligible non-current packages.
- Search and inspect inventory transaction history with package movement references.

### Inventory valuation rules

- Stock removal affects the selected Current Stock Source only; the system never silently switches packages.
- Before a removal creates a shortage, the UI asks the operator to cancel or explicitly continue.
- A shortage remains on that same package. Only its positive available quantity carries cost; the excess quantity is zero-cost.
- A negative package remains Opened and its deficit remains attached to that package.
- Adjustment In adds the manually entered value and may recover a negative package balance.
- Purchase Return rejects the current package and packages that are empty, negative or already returned.

## Menu and recipe management

### Menu items

- Create and edit menu items with a name, description, EGP selling price and active/inactive availability.
- Names are checked for duplicates without case sensitivity.
- Prices are stored as integer piastres to avoid floating-point currency drift.

### Recipes

- Maintain one recipe per menu item, with a positive whole-number batch yield in servings.
- Add ingredient lines using the ingredient's configured measurement units; packaging units are not selectable for recipe quantities.
- Store the entered unit, entered quantity, conversion-factor snapshot and converted base quantity.
- Mark ingredient lines optional and attach preparation notes.
- Store preparation instructions and edit an existing recipe by replacing its lines as one database save.
- Preview scaled quantities for a target serving count without changing the saved recipe.
- Display estimated recipe cost and cost per serving.

**Recipe costing boundary:** cost is an estimate based on each ingredient's current positive aggregate stock quantity and inventory value. It is not a locked historical recipe cost, a supplier quote, a stock reservation or a guaranteed selling margin. Ingredients without positive valued stock contribute no estimated cost. The estimate changes as inventory valuation changes.

## Build and test

```bash
dotnet build Restaurant.slnx --configuration Release
dotnet test Restaurant.slnx --configuration Release
```

GitHub Actions CI runs restore, Release build and tests on pushes to `mvp/client-ready-inventory`. The Desktop Packages workflow produces self-contained Windows x64 and Linux x64 artifacts.

## Product boundaries

The implemented scope is ingredients, units, package-based inventory, menu items and recipes with current-stock cost estimates. Sales/orders, POS checkout, tax/service charge, payments, supplier/customer master data, staff accounts/permissions, multi-branch operations, reporting/export and a full backup/restore management screen are not part of this phase.

Before production rollout, complete interactive acceptance on the target operating system and perform a database backup/restore drill.
