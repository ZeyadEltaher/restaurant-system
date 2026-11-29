# Restaurant MVP — Progress, Business Rules & Roadmap
Reviewed: 2026-11-29
Repository: ZeyadEltaher/restaurant-system
Branch: `mvp/client-ready-inventory`

> Living documentation for this branch. This branch is an ingredient/inventory MVP, not a complete restaurant POS or end-to-end restaurant management product.

## 1. Status summary

The branch contains a .NET 10/Avalonia desktop app, MVVM, BLL service layer, DAL/EF Core/SQLite, repositories/Unit of Work, DTOs, migrations and automated tests. The central feature is inventory tracked through physical packages with manually selected Current Stock Source (CSS), signed stock deficits and package-level value allocation.

Implemented code does not automatically mean verified: build, tests and end-to-end acceptance must be run on current HEAD before release.

### Modules evidenced
- Ingredients: list, create, edit name, activate/deactivate, details, attach ingredient units, CSS selection.
- Reusable Units: create/list.
- Inventory: opening stock, purchases, consumption, waste, adjustment in/out, purchase return, transaction history, shortage warning/confirmation.
- Orders and Overview ViewModels contained sample/demo data and were not instantiated by MainViewModel nor bound as functional tabs; they were removed.
- Typed custom unit input recently committed, pending build/test verification.

## 2. Architecture

- UI: Avalonia desktop; ViewModels using CommunityToolkit.Mvvm.
- BLL: services/interfaces, DTOs, Result success/failure.
- DAL: EF Core/SQLite, entity configurations, repositories, UnitOfWork, migrations.
- MainViewModel orchestrates Ingredients, Units and Inventory scopes and selection/refresh synchronization.
- Database path is provided by desktop database-path infrastructure.
- Solution: Restaurant.slnx; test project: Restaurant.Tests.

Service responsibilities:
- IngredientService: ingredient lifecycle, attaching units, CSS.
- UnitService: reusable unit validation and creation.
- InventoryService: inventory operations and valuation rules.

## 3. Domain model

**Ingredient:** name, base unit, active status, attached IngredientUnits, aggregate StockBalance, transactions and nullable CSS package.

**Unit:** reusable catalog item with name/symbol, optional dimension and system/custom flag.

**IngredientUnit:** per-ingredient attachment of a reusable unit, conversion factor to base units, packaging flag, per-unit balance and package collection.

**StockPackage:** physical package; original/remaining quantity and value, package status, package unit and creation transaction. Quantity is in the ingredient base unit, not the package unit's conversion factor.

**Balances:**
- StockBalance: ingredient aggregate quantity and value.
- IngredientStockBalance: per-IngredientUnit quantity, explicitly unassigned quantity and value.
- Packages provide physical package-level quantities/values.

**InventoryTransaction:** type, signed base-unit quantity, optional selected-unit delta, conversion-factor snapshot, signed value, timestamp, notes and package links.

**InventoryTransactionPackage:** signed quantity/value movement against a specific package.

## 4. Units, conversion and precision

- Ingredient base unit is canonical.
- Base units must be system units with dimensions.
- System-unit dimension must match ingredient base-unit dimension when attaching units.
- Ingredient-specific conversion factor indicates base units represented by one selected unit.
- Measurement-unit quantities are converted to base units.
- Package contents during opening/purchase are entered in base units; packaging conversion factor is not used to multiply package contents.
- Packaging units identify physical packages.
- Conversion uses scaled integer arithmetic, rounding and overflow checks.
- Quantity precision is generally limited to 6 decimal places; monetary values to 2 decimals.
- Inventory values are stored in piastres; quantity is scaled integer.
- Custom units have no dimension; they are not automatically dimension-validated against system dimensions.
- UnitService requires name and symbol, limits lengths and rejects duplicate name or symbol.

## 5. Ingredient lifecycle

### Create
- Name required, trimmed, up to 150 chars; duplicate names rejected.
- Base unit must exist, be a standard/system unit and have a dimension.
- New ingredient is active.
- Base IngredientUnit is created as a measurement unit with factor representing 1 base unit and zeroed balance.
- Aggregate balance is initialized at zero.

### Update/activation
- Name changes validate duplicates and length.
- Ingredients can be activated/deactivated.
- Inactive ingredients are rejected for inventory mutations, unit addition and CSS selection.
- No deletion workflow is evidenced; deactivation is the lifecycle control.

### Add unit
- Unit must exist; factor must be positive, <=6 decimal places and within supported range.
- System dimension must match base-unit dimension.
- Duplicate unit assignment to same ingredient rejected.
- User designates measurement vs packaging.
- New unit balance initialized to zero.

### Custom-unit text entry (recent commits)
Commits on this branch:
- `5d85eac` — Allow typed custom ingredient units
- `579b328` — Replace custom ingredient unit selector with text input

UI now accepts typed unit name. ViewModel searches reusable units case-insensitively; reuses a match or creates a custom unit then attaches it. Name is trimmed and limited to 100 characters.

**Verification outstanding:** custom symbol is derived from name (truncated to symbol length). This can collide with a different unit's symbol. Define a safe symbol policy and handle symbol collisions; then build/test.

## 6. Inventory business rules

### Opening stock (initial inventory)
- Only once per ingredient, guarded by an opening-stock existence check.
- Requires lines using packaging IngredientUnits.
- Each line specifies original quantity, remaining quantity and total value.
- Original quantity >0; remaining quantity between zero and original.
- Quantity precision <=6 decimals; values nonnegative and <=2 decimals.
- Remaining value is proportional to remaining quantity vs original quantity.
- Fully remaining packages are Unopened; partial packages are Opened.
- Zero-remaining packages are skipped in package/transaction creation.
- Balances include remaining quantities/values.
- Checked arithmetic guards overflow.

**Audit item:** all opening lines with zero remaining quantity cause package/transaction creation to be skipped. Verify opening-stock uniqueness still persists after such a submission; if existence is transaction-based, a second opening may be possible. Add a test.

### Purchase
- Active ingredient; nonempty lines; packaging units only.
- Package count and package quantity positive; quantities <=6 decimals.
- Purchase value nonnegative and <=2 decimals.
- Quantity per package entered in base units.
- Creates one Unopened StockPackage per package.
- Line total value split evenly into piastres across packages; leftover piastres allocated so totals exactly match.
- Purchase transaction creates packages and updates per-unit and aggregate balances.
- Overflow checks before mutation.

### Current Stock Source (CSS)
- One manually chosen physical package per ingredient.
- No automatic package switching, FIFO or redistribution.
- CSS must belong to the ingredient's packaging units.
- Returned package cannot be selected.
- Inactive ingredient cannot change CSS.
- Changing source does not alter quantities or values.
- When other Opened packages exist, UI warns and asks for explicit confirmation.
- CSS is the source package used by stock-removal operations and Adjustment In/Out.

### Consumption
- Input uses a measurement unit; packaging units rejected.
- Quantity converts to base units.
- Removal applies to CSS only.
- CSS must exist and not be Returned.
- UI shortage warning allows operator to cancel or explicitly continue.
- Deficit remains on the same package; no silent switching.
- Transaction captures quantity, value, unit/conversion snapshot, notes and package movement.

### Waste
- Same removal and valuation rules as consumption.
- Distinct Waste transaction type.
- Shortage warning and explicit continuation.
- Can leave negative package balance.

### Adjustment In
- Adds quantity to CSS package, entered via measurement units.
- Operator manually enters value (nonnegative, <=2 decimals).
- Requires active ingredient and valid CSS.
- Can recover a negative balance or exceed original package quantity.
- Adds manual value to package, unit and aggregate values.
- Does not create a new physical package; distinct adjustment transaction.

### Adjustment Out
- Removes from CSS using measurement unit.
- Same removal valuation as consumption/waste.
- UI shortage warning/confirmation.
- Deficit can remain on the package.

### Negative stock and cost rule (deliberate)
- Only positive quantity remaining in package is eligible to carry cost.
- Removal from positive stock carries proportional value.
- Portion of removal beyond positive quantity is zero-valued.
- Package quantity can go negative; excess deficit stays attached to same package.
- When package is already negative, further removals have zero value.
- Remaining package value is not driven negative by removal valuation.
- Negative package remains Opened; source does not automatically switch.
- Adjustment In can recover negative stock and/or add quantity/value.

### Purchase return
- Return only non-current package with positive remaining quantity.
- Eligible statuses: Unopened or Opened.
- Current CSS must be changed first.
- Empty, negative, Returned or current package rejected.
- Return removes exact remaining quantity/value from balances.
- Package remaining qty/value are zeroed and status set Returned; history preserved.
- Returned package is not eligible for CSS or further returns.

### Transactions/history
- Per-ingredient retrieval.
- Includes type, unit, base quantity delta, value delta, time, notes and associated package IDs.
- Package movement ledger records signed movement against physical package.
- Types distinguish OpeningStock, Purchase, Consumption, Waste, AdjustmentIn, AdjustmentOut and PurchaseReturn.

## 7. UI functionality

Ingredients tab: ingredient listing, creation/editing, activation, details, units and CSS selection/confirmation.

Units tab: reusable-unit creation/list refresh.

Inventory tab: opening-stock lines, purchases, adjustments, consumption, waste, returns, transaction history, shortage confirmation.

MainViewModel synchronizes selected ingredient between Ingredients and Inventory and refreshes after module events. Details requests use selection-version guards to avoid stale asynchronous results.

Repeated loading/details log messages have been observed. They are not yet proven data/service defects. Investigate event chains, selection synchronization, repeated refresh triggers and UI lifecycle; reduce redundant fetches while preserving post-mutation refreshes.

## 8. Database audit notes

A prior read-only SQLite review reported integrity_check OK and zero foreign-key violations. Examined rice/wheat package, unassigned and aggregate balances reconciled. Negative package/unassigned stock was consistent with established rules; no data correction was warranted. This was a point-in-time sample audit, not a full automated integrity guarantee.

### Invariants that should be automated
- Aggregate and ingredient-unit balances reconcile with packages and explicitly unassigned stock.
- Aggregate/unit/package values reconcile.
- Every stock mutation has transaction/package movement traceability (document exceptions).
- Returned package is zero remaining and never CSS.
- Empty is zero quantity; negative package remains Opened and valued nonnegative under removal rules.
- Conversion snapshots preserved.
- Opening-stock uniqueness holds for all edge cases.
- Inactive ingredients cannot be mutated.

## 9. Test files present

- DatabaseMigrationTests
- IngredientsViewModelTests
- InventoryServiceTests
- InventoryValuationTests
- InventoryViewModelTests
- UnitConversionTests
- UnitsViewModelTests

Test coverage exists, but pass/fail status for current HEAD is not confirmed. Build/test must be run.

## 10. Cleanup performed

Removed the mock/sample ViewModels not wired into the actual application:
- `Restaurant.Desktop/ViewModels/OrdersViewModel.cs`
- `Restaurant.Desktop/ViewModels/OverviewViewModel.cs`

They were not instantiated by MainViewModel nor referenced by MainWindow.axaml tabs in the reviewed code; their demo data should not imply functioning Orders or dashboard modules.

The old `project_context.txt` (large stale source snapshot) was removed. This document is now the progress/business-rule record.

## 11. Roadmap (priority order)

### Phase 0 — Stabilize the current branch
- [ ] Verify typed custom unit feature compiles and works.
- [ ] Handle custom symbol collisions; decide symbol generation vs editable symbol.
- [ ] Release build and full tests.
- [ ] Add zero-remaining-opening-stock uniqueness regression test.
- [ ] Audit multi-line Adjustment Out valuation (running package quantity/value).
- [ ] Verify transaction atomicity and rollback on persistence failure.
- [ ] Test CSS confirmation/cancellation and refresh behavior.
- [ ] Investigate repetitive detail loading and consolidate redundant calls.
- [ ] Automated reconciliation tests for package/unit/aggregate quantity and value.

### Phase 1 — Inventory hardening
- [ ] End-to-end scenarios against disposable DB for all workflows.
- [ ] Precision boundaries, rounding and overflow tests.
- [ ] Negative-stock continue/cancel scenarios for Consumption, Waste, Adjustment Out.
- [ ] Adjustment In manual value recovery scenarios.
- [ ] CSS changes with opened, negative, empty and returned packages.
- [ ] Purchase return eligibility/value tests.
- [ ] Opening stock zero-line/partial/full edge cases.
- [ ] Duplicate/reused custom-unit name and symbol collisions.
- [ ] Confirm notes and transaction detail UX.
- [ ] Verify service-level validation independently of UI.

### Phase 2 — Usability and operational reliability
- [ ] Stock overview across ingredients and packages.
- [ ] Search/filter transaction history.
- [ ] Clear explanations of zero-cost deficit portions and negative balances.
- [ ] Better loading, cancellation and stale-request handling.
- [ ] Recoverable handling for DB locked, disk full, migration and unexpected errors.
- [ ] Backup/restore workflow and restore test.
- [ ] First-run setup and upgrade instructions.

### Phase 3 — Decide/implement restaurant business modules
Not evidenced as operational modules in this branch:
- [ ] Menu items and recipe/BOM management.
- [ ] Recipe yields, portions, modifiers/optional ingredients and unit conversions.
- [ ] Menu pricing, taxes and service charge requirements.
- [ ] Order creation, statuses, line items, void/cancel/refund and payment.
- [ ] Define when orders consume ingredients (confirmation/preparation/completion) and reversal on cancellation.
- [ ] Supplier management and purchasing workflow (purchase order vs receipt vs invoice).
- [ ] Cash/POS and payment methods.
- [ ] Roles, permissions and operator audit trail.
- [ ] Reporting: stock movements, COGS, waste, sales and profitability.
- [ ] Multi-location support if required.
- [ ] Reservations/table management/delivery integrations only if product scope calls for them.

### Phase 4 — Release readiness
- [ ] Backup retention and successful restore drill.
- [ ] Migration/upgrade tests.
- [ ] Publish/installer packaging for target OS.
- [ ] Versioning and release notes.
- [ ] CI build/test pipeline.
- [ ] Structured logging and removal of noisy repetitive console logs.
- [ ] Startup diagnostics and recoverable failure UX.
- [ ] Release acceptance checklist and clean sample DB.
- [ ] Document support and recovery procedures.

## 12. Inventory MVP release acceptance
- [ ] Create/reject ingredients and base units correctly.
- [ ] Create/reuse custom unit and attach; conversions behave correctly.
- [ ] Opening stock exactly once; values reconcile.
- [ ] Purchase creates package records and allocation reconciles.
- [ ] CSS selection/confirmation works.
- [ ] Consumption and waste remove from CSS only.
- [ ] Shortage warning and continue path create same-package negative stock.
- [ ] Excess removal is zero-cost; values do not go negative.
- [ ] Adjustment In manual quantity/value behavior verified.
- [ ] Adjustment Out uses CSS and valuation rules.
- [ ] Return rejects CSS/empty/negative/returned and correctly returns eligible packages.
- [ ] Transaction history/package movements reconcile.
- [ ] Full build and test suite pass.
- [ ] Backup and restore procedure succeeds.

## 13. Product boundary
This branch should be described as an ingredient/inventory MVP with package-based valuation and source rules. It is not yet a complete POS or restaurant-management system until the additional operational modules and release requirements above are implemented and validated.

## 14. Document maintenance
After meaningful changes, update this file with date, business decision, implementation status, verification status, acceptance-test changes and outstanding risks. Never label unverified functionality as complete.

---

## 15. Execution update — Phase 0/1/2 work (2026-11-29)

### Implemented during this execution

- **Empty opening-stock safeguard:** introduced `Ingredient.OpeningStockRecorded`; empty opening lines do not create fake package/zero-delta transactions. The flag is persisted even when all entered remaining quantities are zero. The repository checks the flag and legacy opening-stock transactions.
- **Migration/backfill:** adds the opening-stock flag and backfills existing ingredients with OpeningStock transactions.
- **Typed custom-unit tests:** test setup now injects `IUnitService`; tests cover reuse of an existing typed unit and creation of a new custom unit. Generated symbols now suffix on collision instead of failing on an existing symbol.
- **Transaction history search:** UI search filters the loaded transaction history by type, unit, notes, quantity/value display and package IDs.
- **Inventory overview usability:** ingredient list now displays aggregate stock quantity and inventory value.
- **Refresh/log cleanup:** repeated successful details/list-load log lines were removed. Returnable package collection is cleared on refresh. Inventory refresh events are raised after successful mutations rather than from every details load, reducing redundant reciprocal refreshes.
- **Startup backup:** before database migrations, the desktop app creates a SQLite backup when an existing database is present, in a `backups` directory beside the database, retaining the newest 10 backups.
- **Backup test:** automated test creates a SQLite backup and verifies its contents; it also checks the copied backup file is readable as a restored database.

### Verification state

- A previous CI run reported **Release Build succeeded, 81 tests passed, 1 failed**. The failure exposed that SQLite does not support dropping a check constraint in the attempted migration. That migration was abandoned and replaced with the `OpeningStockRecorded` column migration.
- A later CI run verified that the code compiles after the database backup namespace/import fix, but the migration test failed on the unsupported check-constraint migration. That migration has since been replaced.
- **The latest Release build/test run for the replacement migration, backup test and history-search changes is pending on GitHub Actions.** Do not mark Phases 0/1/2 verified until that run completes and is green.
- Manual desktop acceptance scenarios and a restore drill against a disposable desktop database have not been performed from this remote repository-only environment.

### Remaining Phase 0/1/2 items

- [ ] Latest CI build and full test suite pass.
- [ ] Migration is verified by `DatabaseMigrationTests` against SQLite.
- [ ] Manual desktop acceptance scenarios (all inventory operations, confirmation paths, source changes and return workflow).
- [ ] Restore drill on a disposable desktop database and documented recovery procedure.
- [ ] Audit/handling for SQLite busy/locked, disk-full and unexpected startup errors.
- [ ] Validate repeated refresh behavior in a running desktop app (not just the refactored event paths).
- [ ] Review and close any remaining test warnings and test gaps.

**Status:** work is in progress. This execution report records implemented code and pending verification; it does not declare these phases complete.
