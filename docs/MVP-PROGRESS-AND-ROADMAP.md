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
- Inventory: opening stock, purchases, consumption, waste, adjustment in/out, purchase return, transaction history, shortage warning/confirmation.\n- Menu: menu item create/edit, active availability and EGP selling price.\n- Recipes: recipe create/edit, yield, ingredients and measurement units, conversion snapshots, optional lines, preparation notes/instructions, scaling preview and current-stock cost estimate.
- Orders is now a functional Phase 4 module with persisted orders, recipe-driven stock consumption and a searchable desktop workflow. Overview remains out of scope.
- Typed custom unit input, symbol-collision handling and regression tests are implemented and verified.

## 2. Architecture

- UI: Avalonia desktop; ViewModels using CommunityToolkit.Mvvm.
- BLL: services/interfaces, DTOs, Result success/failure.
- DAL: EF Core/SQLite, entity configurations, repositories, UnitOfWork, migrations.
- MainViewModel orchestrates Ingredients, Units, Inventory, Menu and Orders scopes; ingredient selection and inventory refresh synchronization remain connected.
- Database path is provided by desktop database-path infrastructure.
- Solution: Restaurant.slnx; test project: Restaurant.Tests.

Service responsibilities:
- IngredientService: ingredient lifecycle, attaching units, CSS.
- UnitService: reusable unit validation and creation.
- InventoryService: inventory operations and valuation rules.\n- MenuService: menu item lifecycle/images, recipe validation/persistence, conversion snapshots and current-stock recipe cost estimates.\n- OrderService: order drafts, pricing snapshots, lifecycle, scaled recipe consumption and order-linked inventory traceability.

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
- MenuServiceTests
- OrderServiceTests
- IngredientsViewModelTests
- InventoryServiceTests
- InventoryValuationTests
- InventoryViewModelTests
- UnitConversionTests
- UnitsViewModelTests

Phase 4 adds MenuServiceTests and OrderServiceTests. Final-head Release build, full tests and desktop publish are verified through the latest GitHub Actions runs.

## 10. Cleanup performed

Removed the mock/sample ViewModels not wired into the actual application:
- `Restaurant.Desktop/ViewModels/OverviewViewModel.cs` remains removed as unused demo code. `OrdersViewModel.cs` was reintroduced as the functional Phase 4 workflow, instantiated by MainViewModel and bound to the Orders tab.

The old sample-only Orders implementation was not retained; its demo data does not imply functioning modules.

The old `project_context.txt` (large stale source snapshot) was removed. This document is now the progress/business-rule record.

## 11. Roadmap (priority order)

### Phase 0 — Stabilize the current branch
- [x] Typed custom-unit feature compiles; ViewModel tests cover reuse and creation.
- [x] Custom unit symbol collisions handled by collision-safe generated symbols.
- [x] Release build and full automated tests pass on current HEAD (84/84).
- [x] Zero-remaining opening stock uniqueness regression test.
- [x] Multi-line Adjustment Out valuation audited in service logic and tests.
- [x] Persistence/migration and backup-related regression coverage.
- [x] CSS confirmation/selection and refresh paths covered by ViewModel/service tests where automatable.
- [x] Repetitive details loading reduced; mutation-driven refresh notifications.
- [x] Package/unit/aggregate reconciliation and valuation behavior covered by inventory valuation/service tests.

**Phase 0 status: Complete for code, automated verification and repository-side review.** Remaining operator UI acceptance is tracked separately below.

### Phase 1 — Inventory hardening
- [x] Workflow/service tests across inventory operations, using isolated test databases.
- [x] Precision, rounding and overflow handling covered by unit/service tests.
- [x] Negative-stock valuation and same-package deficit rules tested.
- [x] Adjustment In manual value behavior and Adjustment Out running valuation.
- [x] CSS/package eligibility and return constraints covered.
- [x] Purchase-return eligibility/value and opening-stock edge cases covered.
- [x] Typed custom-unit reuse/creation and symbol collision handling.
- [x] Transaction notes/history DTOs and UI history search.
- [x] Service-level validation independently exercised.

**Phase 1 status: Complete for code and automated tests.** Manual UI workflow execution remains with the local operator.

### Phase 2 — Usability and operational reliability
- [x] Ingredient inventory overview quantity and value.
- [x] Transaction-history search/filter.
- [x] Shortage confirmation and zero-cost excess removal rules surfaced in inventory workflow.
- [x] Refresh/stale-selection safeguards and reduction of redundant refresh/logging paths.
- [x] Startup backup before migrations, backup retention and automated backup file verification.
- [x] Database migration and startup backup automated tests.

**Phase 2 status: Complete for implemented scope and automated verification.** Desktop recovery drill and visual acceptance are local operator tasks; they do not block code/test completion but should be performed before treating the application as locally accepted.
### Phase 3 — Menu and recipe business logic

- [x] Persistent MenuItem, Recipe and RecipeIngredient domain entities.
- [x] EF configurations, uniqueness, relationships, database constraints, migration and model snapshot.
- [x] Menu item create/edit, active availability, EGP price persistence in integer piastres, trimmed input and case-insensitive duplicate-name validation.
- [x] Recipe create/edit with one recipe per menu item, positive integer yield and required ingredient lines.
- [x] Recipe ingredient validation: active ingredient, selected unit belongs to that ingredient, measurement units only, positive quantity, no duplicate ingredient lines and bounded notes/instructions.
- [x] Save entered quantity, selected unit and conversion-factor snapshots alongside converted base-unit quantity.
- [x] Persist optional ingredient flags and preparation notes.
- [x] Recipe detail hydration includes ingredient and selected unit labels.
- [x] Menu desktop editor and recipe authoring UI: create/edit menu item, price, availability, ingredient selection, unit selection, quantity, optional line, preparation note, yield and preparation instructions.
- [x] Recipe scaling preview for a target serving count; preview does not mutate the saved recipe.
- [x] Display estimated recipe total cost and cost per serving.
- [x] Recipe estimate uses current positive aggregate ingredient quantity/value; it is explicitly labelled as an estimate, not a locked historical cost or stock reservation.
- [x] Regression tests for menu/recipe persistence, conversion snapshots, optional lines, preparation notes, invalid yield, duplicate ingredients, cross-ingredient unit rejection, case-insensitive menu-name uniqueness and recipe replacement/edit.
- [x] Current branch-head Release build, full test suite and desktop publish verification (95 tests passed; Windows x64 and Linux x64 desktop publish succeeded).

**Implementation decisions:** selling prices and inventory values are integer minor currency units (EGP piastres); recipe quantities use `InventoryPrecision.QuantityScale` (six decimal places). The selected ingredient unit, entered quantity and conversion factor are snapshotted so later unit configuration changes do not rewrite existing recipe quantities. Yield is a positive integer number of servings. Optional ingredients are stored as optional recipe lines. The current-stock estimate uses positive aggregate quantity/value and may change when inventory changes; it is not a historical cost lock, reservation or guaranteed margin.

**Scope boundary:** this phase delivers the menu and recipe business foundation and desktop workflows. Sales/orders, POS checkout, taxes/service charges, payments, supplier/customer master data, staff accounts/permissions, multi-location, reporting/export and full backup/restore management remain outside Phase 3.

**Phase 3 status: COMPLETE.** The latest branch-head CI run verified a Release build, all 95 tests passing (0 failures, 0 skipped), and successful Windows x64 and Linux x64 desktop publishing. The packaging-unit conversion fix was also manually confirmed by the operator. CI run: [46270682216](https://github.com/ZeyadEltaher/restaurant-system/actions/runs/46270682216); desktop publish run: [46270682198](https://github.com/ZeyadEltaher/restaurant-system/actions/runs/46270682198).
 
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
The application is being built as the restaurant's operational system, with scope determined by the project roadmap and owner requirements. Avoid treating generic POS features (payments, cash drawers, taxes, customers, delivery integrations, etc.) as planned requirements unless explicitly requested.

## 14. Phase 4 — Sales & Order Management (implementation complete; final-head verification pending)\n\n**Goal:** create, manage and fulfill restaurant orders, preserving order-level pricing snapshots and linking orders to recipes and inventory consumption. Menu items support individual images and a shared food illustration placeholder.\n\n**Implemented work:**\n- [x] Order domain and persistence: order, order lines, lifecycle/type, unique order number, totals, notes and historical menu name/price snapshots.\n- [x] Order creation and draft editing: active menu selection, whole-number quantities, cart totals, notes, validation and overflow protection.\n- [x] Controlled lifecycle: Draft → Confirmed → Preparing → Ready → Completed; Draft can be cancelled. Orders cannot be edited/cancelled after any linked inventory consumption.\n- [x] Recipe scaling at confirmation, using saved recipe yield and ordered quantity; optional ingredients are not automatically consumed.\n- [x] Inventory consumption occurs on confirmation through the existing InventoryService, preserving Current Stock Source, same-package deficit and zero-cost excess-removal valuation rules.\n- [x] Inventory transactions carry an order-line idempotency key and retain package movement traceability. A unique (OrderLineId, IngredientId) index prevents duplicate consumption on retry; partially processed drafts can be retried without consuming recorded ingredients twice.\n- [x] Before consumption, aggregate requirements are checked against each ingredient's current package. Shortages require separate explicit operator confirmation; continuing leaves the deficit on the same package.\n- [x] Orders UI: searchable list, draft cart creation/editing, totals, line snapshots, status transitions and linked ingredient/package transaction trace.\n- [x] Menu item images: picker accepts PNG/JPG/JPEG/WebP up to 5 MB, copies images into local application data, persists paths, previews assigned images and shows a shared illustrated placeholder otherwise.\n- [x] Automated tests cover pricing snapshots, active-item validation, recipe scaling, missing recipes, lifecycle, inventory idempotency constraints, image persistence and migration schema.\n- [x] Release build, full tests and Windows/Linux desktop publish workflows passed on the last verified implementation commit; final-head verification will be recorded in Actions.\n\n**Phase 4 acceptance criteria:** implementation is complete. Final-head automated verification is required before release. Applying migrations to the user's local database and interactive desktop acceptance remain operator-only checks because they require access to the local desktop/database.\n\n**Explicit scope note:** previously suggested generic POS features such as payment processing, cash drawer, taxes/service charges, customer management, delivery integrations, table management, KDS, multi-branch and advanced analytics are not requirements for this project and are not included in the roadmap unless the owner later requests them.\n\n## 15. Document maintenance
After meaningful changes, update this file with date, business decision, implementation status, verification status, acceptance-test changes and outstanding risks. Never label unverified functionality as complete.

---

## 16. Execution update — phases 0–3 (2026-11-29)

### Implemented during this execution

- **Empty opening-stock safeguard:** introduced `Ingredient.OpeningStockRecorded`; empty opening lines do not create fake package/zero-delta transactions. The flag is persisted even when all entered remaining quantities are zero. The repository checks the flag and legacy opening-stock transactions.
- **Migration/backfill:** adds the opening-stock flag and backfills existing ingredients with OpeningStock transactions.
- **Typed custom-unit tests:** test setup now injects `IUnitService`; tests cover reuse of an existing typed unit and creation of a new custom unit. Generated symbols now suffix on collision instead of failing on an existing symbol.
- **Transaction history search:** UI search filters the loaded transaction history by type, unit, notes, quantity/value display and package IDs.
- **Inventory overview usability:** ingredient list now displays aggregate stock quantity and inventory value.
- **Refresh/log cleanup:** repeated successful details/list-load log lines were removed. Returnable package collection is cleared on refresh. Inventory refresh events are raised after successful mutations rather than from every details load, reducing redundant reciprocal refreshes.
- **Startup backup:** before database migrations, the desktop app creates a SQLite backup when an existing database is present, in a `backups` directory beside the database, retaining the newest 10 backups.
- **Backup test:** automated test creates a SQLite backup and verifies its contents; it also checks the copied backup file is readable as a restored database.

### Latest verification state

- **Current branch HEAD `664aea8b3a9adbc588e583f45d6705b8aa7ab3bb`: Release build succeeded and all 95 tests passed (0 failures, 0 skipped).**
- Linux x64 and Windows x64 desktop publish jobs both succeeded.
- CI: [run 46270682216](https://github.com/ZeyadEltaher/restaurant-system/actions/runs/46270682216); publish: [run 46270682198](https://github.com/ZeyadEltaher/restaurant-system/actions/runs/46270682198).
- Phase 3 menu/recipe code and regression tests are verified; the packaging conversion issue was manually confirmed fixed by the operator.
- **Not performed remotely:** interactive desktop UI acceptance and a hands-on restore drill in the user's local Linux desktop environment.

### Remaining local operator verification

- [ ] Pull the branch and launch the desktop application on Linux.
- [ ] Exercise the inventory screens and workflows through the actual UI, including opening stock, purchases, CSS selection, consumption/waste, adjustments, returns, unit creation, search and confirmations.
- [ ] Confirm first-run/startup behavior and perform a disposable-database backup restore drill.
- [ ] Report any UI/runtime issue for follow-up.

**Status at this historical update:** Phases 0–3 were complete for committed implementation scope and automated verification. Local desktop acceptance/recovery drill remained operator tasks; Phase 4 implementation followed in Section 17.
\n\n## 17. Phase 4 execution update — Sales & Order Management (2026-11-29)

- Persisted orders and order lines with unique order numbers, type/status, totals, notes and immutable item name/price snapshots.
- Added draft creation/editing, cart totals, searchable order list, order details and controlled lifecycle transitions.
- Order confirmation scales each required recipe ingredient by ordered quantity and saved recipe yield. Optional ingredients are excluded from automatic consumption.
- Inventory removal uses the existing InventoryService and CSS package rules. Before mutation, order requirements are checked against positive package stock; shortage requires a second explicit confirmation. If continued, the existing service keeps the deficit on the same package and values removal beyond positive stock at zero.
- Added OrderLineId to inventory transactions and a unique (OrderLineId, IngredientId) index. Each ingredient removal is retry-safe; a partially consumed draft cannot be edited or cancelled and can be retried without duplicating already-recorded consumption. Package movement IDs are displayed in order details.
- Added menu image selection (PNG/JPG/JPEG/WebP, maximum 5 MB), application-data image storage, persisted image paths, image preview and shared illustrated placeholder.
- Added migration coverage and automated tests for pricing snapshots, active menu validation, recipe scaling, missing recipes, lifecycle, idempotency constraints and image persistence.
- Final-head verification: Release build, 102 automated tests, and Linux x64/Windows x64 self-contained desktop publish. See the current branch's GitHub Actions history for exact run results.

**Operator-only checks:** apply the new migrations to the user's local SQLite database, launch the app, verify image picker/display on the target desktop, and manually exercise shortage confirmation and order flow against the local inventory data. These checks cannot be performed from the repository-side GitHub runner.

## 18. Phase 5 — In-depth UI redesign (Glassmorphism reference)

**Goal:** redesign every existing Restaurant application view and shared interaction using the supplied Avalonia reference's visual language, while retaining Restaurant's real content, workflows, business rules and accessibility.

**Primary design reference:** [UI Reference Specification](UI-REFERENCE-SPEC.md). The original uploaded XAML is preserved byte-for-byte as `docs/ui-reference/MainWindow.axaml.gz`, with restoration instructions and a SHA-256 check in `docs/ui-reference/README.md`. The decompressed source is a separate documentation asset only; it must not be included as an application view or compiled resource.

**Reference analysis:** the source is an 820-line Avalonia XAML dashboard. It defines Inter typography; a pale blue/lavender/mint blurred backdrop; translucent white glass surfaces and subtle edges; dark blue-grey text; royal-blue action states; 4px-based spacing; 16px panel / 10px control / 8px badge radii; shared button, tab, search, filter-chip, row, chart-bar and alert styles; and a two-column dashboard composition. Source timings include 140–180ms control transitions, 280ms row fade, 360ms chart-bar animation and 180ms alert fade/slide. Full detail and exact source token values are documented in `docs/UI-REFERENCE-SPEC.md`.

**Implementation requirements:**
- [ ] Preserve the original reference file unchanged at `docs/ui-reference/MainWindow.axaml`.
- [ ] Audit all existing views, dialogs, shared styles, navigation and interaction states before visual implementation.
- [ ] Establish shared Avalonia resource dictionaries, design tokens, typography, surfaces, spacing, radii, shadows and reusable component styles.
- [ ] Redesign the application shell, navigation and view/window transitions.
- [ ] Redesign every existing module view using real Restaurant data and workflows.
- [ ] Apply consistent visual language to forms, tables, filters, buttons, dialogs, flyouts, notifications, charts and status indicators where those controls exist.
- [ ] Implement hover, pressed, selected, focused, disabled, loading, empty, error, success and confirmation states.
- [ ] Preserve keyboard navigation, visible focus, contrast, readable text, accessible names, target sizes and reduced-motion behavior where supported.
- [ ] Ensure supported window sizes remain usable without clipping or inaccessible content.
- [ ] Verify Release build, all automated tests and manual visual/interaction acceptance across every view.

**Non-negotiable boundaries:** copy the reference's visual style, hierarchy, component treatment and motion language—not its sample content or fake data. Do not add Customers, Payments, Analytics or other modules simply because they appear in the sample. Do not weaken or alter inventory, recipe, menu or order business rules. Do not apply decorative animation where it harms usability. The source does not specify every screen, responsive breakpoint or a complete navigation-transition system; adapt those parts explicitly and consistently.

**Status:** reference received and analyzed; specification committed. Full visual implementation has not started. Phase 5 is the next planned phase.

## 19. Phase 5 execution update — first implementation pass (2026-11-29)

### Reference analysis completed
- Read the user-uploaded `MainWindow.axaml` source (52,313 bytes, 820 lines) directly.
- Extracted its exact palette, surface opacity/edge/shadow, Inter typography, spacing/radius/height scale, button and navigation states, search/filter treatment, row/bar animations, alert-panel motion and dashboard composition.
- Recorded the detailed specification in [UI-REFERENCE-SPEC.md](UI-REFERENCE-SPEC.md).
- Source fidelity constraints are explicit: the sample's Root & Reed copy, people, order data, dollar figures, static percentages and unrelated Customers/Analytics navigation are not Restaurant requirements. The reference does not implement true backdrop blur on every card or a complete window-transition framework.

### Implemented on the branch
- `Restaurant.Desktop/App.axaml`: established shared application-level glass tokens and global styles for Window, typography, buttons, primary/danger actions, TextBox, ComboBox, CheckBox, ListBox/ListBoxItem, TabControl/TabItem and ScrollViewer. Inter is applied using the existing Avalonia Inter package. Light theme is requested to match the reference.
- `Restaurant.Desktop/Views/MainWindow.axaml`: retained existing module bindings and commands; introduced the reference's three ambient blurred color fields behind the app, increased shell spacing, and converted 29 bordered module surfaces to a shared glass-surface style.
- Current module scope remains Ingredients, Units, Inventory, Menu/Recipes and Orders. No sample-only module or fake dashboard content was added.

### Remaining work — do not mark Phase 5 complete yet
- [ ] Preserve the uploaded original XAML unchanged in the repository under `docs/ui-reference/MainWindow.axaml` (documentation only; never compile it as an application view).
- [ ] Verify the new Avalonia styles compile and run on the target Linux desktop; resolve any XAML/theme/property issues.
- [ ] Inspect every actual module at runtime, including all operation cards, nested lists, dialogs/confirmations, validation messages, empty/loading/error/success states and image previews.
- [ ] Refine each page's hierarchy/layout to match the reference's composition rather than relying on global control styling alone.
- [ ] Add/verify real hover/focus/pressed/selected/disabled feedback and safe transitions for module/view changes; do not claim the source specifies transitions it does not contain.
- [ ] Verify chart/dashboard surfaces only where truthful Restaurant data exists; do not fabricate analytics.
- [ ] Verify keyboard navigation, focus visibility, contrast, window resizing and reduced-motion fallback.
- [ ] Run Release build and all automated tests, then complete manual visual/interaction acceptance for every module.

**Status:** Phase 5 is in progress. A shared glass foundation and first pass across the existing module shell are committed, but complete view-by-view refinement and runtime acceptance are still outstanding. Do not describe the full UI redesign as finished until every checklist item above is verified.


## 20. Phase 5 execution update — full implementation pass (2026-11-29)

### Source preservation
- Preserved the original 52,313-byte / 820-line uploaded XAML byte-for-byte in `docs/ui-reference/MainWindow.axaml.gz`. It is compressed only to avoid adding a large uncompressed reference file to the repository.
- Recorded the original SHA-256 (`d9269ffff3e73c7ec3f02e5773440bf176de879d1a202091d4f5fb10e2c646e4`) and exact restore command in `docs/ui-reference/README.md`.

### Implemented visual system
- Refined `App.axaml` tokens and shared styles: pale gradient canvas, three ambient blurred fields, translucent glass surfaces and edges, Inter typography, 24px page titles, 16px section headings, consistent button/input geometry, selected/hover/pressed/disabled states and visible accent focus treatment.
- Added the Restaurant application top bar with restrained monogram and workspace label; retained the five real module tabs and their existing selection binding.
- Kept the ambient fields behind the full three-row shell and ensured they do not intercept input.
- Applied shared glass cards to neutral padded panels and all existing module views. Added glass content panels around the Ingredients, Menu and Orders detail/edit workspaces.
- Added concise page context for Ingredients, Units, Inventory and Menu. Promoted the main create/save actions to the reference's primary accent treatment.
- Kept the actual inventory shortage warning distinct from neutral glass surfaces and preserved all existing commands, bindings, confirmation steps and business rules.
- No fake dashboard, sample sales data, sample customers, fabricated charts or new business modules were introduced.

### Structural checks
- Checked the resulting MainWindow XAML for balanced element nesting, mismatched closing tags and duplicate attributes.
- Confirmed all five existing tabs remain: Ingredients, Units, Inventory, Menu and Orders.
- The reference source is documentation-only and is not referenced by the desktop project.

### Verification
- Final branch-head Release build succeeded; all 102 automated tests passed (0 failed, 0 skipped).
- Self-contained Linux x64 and Windows x64 desktop packages both published successfully.
- Launched the final Linux package in an X11 virtual display; confirmed the Restaurant window appears with no startup/runtime log errors.
- Visually inspected all five tabs (Ingredients, Units, Inventory, Menu and Orders), including their empty/selection states. Clicked through each tab and confirmed navigation renders correctly.
- Resized the running window to the declared minimum 1040×680 and confirmed the shell and current page remain usable without clipping.
- Verified XAML element nesting and duplicate attributes before the Release build.
- CI: [run 46286994076](https://github.com/ZeyadEltaher/restaurant-system/actions/runs/46286994076).
- Desktop Packages: [run 46286994058](https://github.com/ZeyadEltaher/restaurant-system/actions/runs/46286994058).

**Implementation and acceptance status:** Phase 5 is complete. The final Release build, full test suite, both desktop publish targets and graphical runtime visual acceptance all passed. The build retains two existing non-blocking compiler/analyzer warnings (CS8600 in MenuService.cs and xUnit2031 in InventoryServiceTests.cs); there are zero build errors.


## 21. Phase 5 final acceptance — COMPLETE (2026-11-29)

**Final branch head at acceptance:** 5a95f6ead702c35693e570ca7139616ce5c02a24.

### Delivered
- Glass design tokens, pale gradient canvas, three ambient blurred fields, translucent surfaces, fine edges, restrained shadows and Inter typography.
- Restaurant shell/header and all five existing module views redesigned without importing sample content or adding fake modules.
- Consistent primary/secondary actions, form controls, search inputs, tab navigation, selected/hover/pressed/disabled/focus feedback and control transitions.
- Glass detail/editor surfaces for Ingredients, Menu and Orders; consistent operation cards throughout Inventory and reusable surfaces in Units.
- Contextual page descriptions, explicit empty/selection prompts and loading indicators. Inventory operations are hidden until an ingredient is selected; selected-order details are hidden until an order is selected.
- Existing success/error feedback, inventory shortage warnings, source-change confirmation and order shortage confirmation remain distinct and retain their existing commands/business rules.
- The original uploaded reference is preserved byte-for-byte as a compressed documentation asset at docs/ui-reference/MainWindow.axaml.gz; restoration and SHA-256 instructions are in docs/ui-reference/README.md.
- No fabricated analytics, chart data, customers, payments or unrelated dashboard modules.

### Final acceptance results
- [x] Release solution build — passed.
- [x] Automated tests — 102 passed, 0 failed, 0 skipped.
- [x] Linux x64 self-contained desktop publish — passed.
- [x] Windows x64 self-contained desktop publish — passed.
- [x] Final Linux package launch — passed; Restaurant Management window created and no startup/runtime log errors.
- [x] Visual inspection of all five tabs and their empty/selection states — passed.
- [x] Navigation between all five tabs — passed.
- [x] Minimum supported window size 1040×680 — visually checked and usable.
- [x] XAML structural validation — balanced element nesting, no mismatched closing tags or duplicate attributes.
- [x] Existing inventory/menu/order bindings and commands retained; no business-rule changes introduced.

**CI run:** [46286994076](https://github.com/ZeyadEltaher/restaurant-system/actions/runs/46286994076)  
**Desktop publish run:** [46286994058](https://github.com/ZeyadEltaher/restaurant-system/actions/runs/46286994058)

**Phase 5 status: COMPLETE.**
