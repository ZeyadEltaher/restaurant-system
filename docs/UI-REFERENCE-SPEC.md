# UI Reference Specification — Glass Dashboard

Source file: `MainWindow.axaml` (user-uploaded, 52,313 bytes, 820 lines)\nSource SHA-256: `d9269ffff3e73c7ec3f02e5773440bf176de879d1a202091d4f5fb10e2c646e4`
Repository: `ZeyadEltaher/restaurant-system`
Target branch: `mvp/client-ready-inventory`
Reference role: visual and interaction specification only. The sample's product copy, identities, customer/order records, prices, dates and invented modules are not Restaurant requirements.

## 1. Design language

The reference is a light, airy glass dashboard: pale cool backdrop, softly blurred color fields, translucent white surfaces, fine bright edges, restrained shadows, deep blue-grey typography and one saturated blue action color. It is not dark glass or a neon/gradient-heavy template.

Visual hierarchy comes from spacing, typography, surface elevation and contrast—not excessive borders, badges, icons or decorative gradients.

## 2. Exact design tokens

### Backdrop
- Linear gradient top-left to bottom-right.
- Stops: `#E3ECF8` at 0; `#ECE8F8` at 0.55; `#E2F1F2` at 1.
- Three non-interactive ambient fields:
  - Blue `#472D5BE3`, 620×620, blur 120, upper-right, offset beyond top/right.
  - Violet `#40885CF0`, 560×560, blur 120, lower-left, offset beyond left/bottom.
  - Teal `#3328B4B0`, 460×460, blur 120, lower-right.
- Ambient shapes never intercept input.

### Glass surfaces
- Main surface `#B8FFFFFF`; bright edge `#E6FFFFFF`.
- Control surface `#99FFFFFF`; control hover `#D9FFFFFF`.
- Near-solid selected surface `#F2FFFFFF`.
- Main panel: 1px light edge, 16px radius, shadow `0 8 32 0 #190F1F3D`.
- Glass comes from translucency, edge and shadow over the colored backdrop. The source does **not** apply true backdrop blur to every card.

### Color
- Primary text `#172033`; secondary text `#4B576A`.
- Tint `#14172033`; rule `#2E172033`; soft rule `#14172033`.
- Row hover `#1A2D5BE3`.
- Accent `#2D5BE3`; hover `#2449C2`; pressed `#1D3BA0`; on-accent `#FFFFFF`.
- Positive `#17704A`; chart bar `#7A94E8`.

### Typography
- Inter (the desktop project already references `Avalonia.Fonts.Inter`).
- Window/body 14px.
- Title 24px SemiBold, line-height 32px.
- Section 16px SemiBold, line-height 24px.
- Figure 26px SemiBold, line-height 32px.
- Secondary 13px regular, line-height 20px.
- Delta 13px SemiBold, positive green.

### Spacing and geometry
- Spacing scale: 4 / 8 / 12 / 16 / 20 / 24px.
- Panels 16px radius; controls 10px; badges/table headers 8px.
- Top bar 64px; search 44px; buttons 40px; filter chips 36px.
- Typical panel padding 16–20px.

## 3. Component behavior

### Buttons
- Inter 14px Medium, 40px minimum height, 16px horizontal padding, 10px radius.
- Translucent base; no heavy outlines.
- Hover lifts 1px; surface/foreground/border transition 140–160ms.
- Press scales to 0.97 and uses pressed/tint state.
- Primary uses accent blue, white foreground, SemiBold, 20px horizontal padding; hover/pressed use darker accent tokens.
- Secondary uses translucent glass with bright edge.
- Focus-visible uses a clear 2px accent edge.
- Disabled opacity 0.45 and remains legible.

### Navigation tabs
- Horizontal navigation inside 64px glass bar.
- 14px horizontal padding; 10px radius.
- Inactive text secondary; hover brightens; selected tab uses near-solid glass, ink text and SemiBold.
- Icon strokes transition from secondary to ink/accent.
- Reference's six navigation labels are sample content, not Restaurant modules.

### Search and filters
- Search inset: 44px, 14px horizontal padding, 20px icon and bare TextBox.
- Border brightens on hover; focus-within uses accent edge and icon.
- Filter chips: 36px min-height, 10px radius, 14px type; 140–180ms state transitions.
- Selected chip is accent-filled with white text; hover lifts 1px.

### Lists and tables
- Table header: lightly tinted background, 8px radius, compact 13px SemiBold secondary labels.
- Rows have subtle separators and comfortable height.
- Row hover uses blue tint, 140ms background transition.
- Reference row entrance: opacity 0→1 over 280ms ease-out.
- Top-item rows use transparent base and restrained hover tint.
- Do not animate row layout/height in a way that shifts pointer targets.

### Charts
- Bars `#7A94E8`, 4px top corner radius.
- Height transition 360ms CubicEaseOut; initial fade 360ms.
- Hover changes bar to accent over 140ms.
- Gridlines use soft rule; labels are small secondary text.
- Only real Restaurant data and truthful units/periods may be shown. Never copy sample dollar labels, values or series.

### Alerts / flyouts
- Reference alert panel: right-aligned 340px glass panel.
- Closed: opacity 0, disabled, translated up 8px.
- Open: opacity 1, enabled, neutral transform.
- Opacity/transform transition 180ms CubicEaseOut.
- Sample alert copy is not Restaurant content; real notifications must be bound to real events/state.

## 4. Dashboard composition

1. Glass top bar with brand, horizontal pill navigation, alerts and profile.
2. Page heading and concise supporting context, with one primary action aligned right.
3. Two-column region: wide operational column and narrower insight column.
4. Main column: search/filter surface then glass data table.
5. Insight column: compact KPI grid, sales chart with period chips, ranked/popular list.
6. Floating alert panel anchored top-right.

This is a composition pattern, not a requirement to fabricate a dashboard. If a KPI/chart cannot be calculated from persisted Restaurant data, omit it or label it honestly as unavailable. Do not add Customers, Payments, Analytics or other sample modules merely because they appear in the reference.

## 5. Mapping to Restaurant

Repository modules verified:
- Ingredients: create/list/select/edit, active state, configured units, Current Stock Source selection and confirmation.
- Units: reusable unit creation/listing.
- Inventory: opening stock, purchases, purchase returns, adjustments in/out, consumption, waste and transaction history.
- Menu: menu item editing, image selection, recipe authoring, recipe cost estimate and scaling preview.
- Orders: draft cart, saved order list/details, lifecycle and linked inventory-consumption trace.

Apply the reference to those real workflows:
- Application shell and navigation use glass/pill treatment while retaining real module names and selected-tab behavior.
- Every module gets consistent page heading, editor/form, list and details hierarchy.
- Inventory operations are grouped by operation; shortage/destructive confirmations stay explicit and visually distinct.
- Ingredient/package selectors and transaction history remain dense but readable.
- Menu image preview and recipe line editor use consistent cards, field spacing and clear action hierarchy.
- Order cart, lifecycle controls, shortage confirmation and inventory trace preserve all existing commands and business constraints.
- Design loading, empty, error, success and confirmation states—not only the normal state.

## 6. Motion and accessibility

- Default motion vocabulary: 140–160ms controls; 140–180ms filter/list hover; 280ms row fade; 360ms chart bars; 180ms alert entrance.
- CubicEaseOut where specified by the source.
- Source defines alert-panel transition, not a complete page/window transition system. Any view transition added to Restaurant is an adaptation: subtle, interruptible and must not delay tasks.
- Preserve keyboard navigation and visible focus.
- Maintain contrast across all backgrounds; re-check contrast when surface/backdrop changes.
- Never communicate status through opacity alone.
- Respect reduced-motion preferences where supported by Avalonia/runtime; otherwise provide a simple fallback.
- No hover-only affordances; touch/keyboard users need equivalent feedback.
- Do not move controls while users type/select.

## 7. Implementation and verification

- Shared resources/global styles: `Restaurant.Desktop/App.axaml`.
- Actual application shell and all five module views: `Restaurant.Desktop/Views/MainWindow.axaml`.
- The shell uses a compact glass brand bar, existing horizontal module navigation, three ambient background fields and a full-height content region.
- Ingredients, Units, Inventory, Menu and Orders retain their existing bindings, commands, persisted data and business rules. Detail/edit workspaces use glass content panels; neutral padded operation cards share the same surface system.
- Focus, hover, pressed, selected and disabled feedback are defined centrally. Main action buttons use the accent treatment; warnings remain visually distinct.
- The unchanged uploaded source is preserved as `docs/ui-reference/MainWindow.axaml.gz`; restore instructions and its SHA-256 are in `docs/ui-reference/README.md`.
- Explicit empty/selection prompts and loading feedback are bound to view-model state for Ingredients, Units, Inventory, Menu and Orders.
- No sample dashboard data, unrelated sample modules or fabricated charts are included.
- Final runtime acceptance was performed against the self-contained Linux package: all five tabs were opened, empty states were inspected, and the app was resized to 1040×680. No startup/runtime log errors were observed.
- Final Release build, 102 tests and Linux/Windows self-contained publishing passed. See the final acceptance record in docs/MVP-PROGRESS-AND-ROADMAP.md.

## 8. Source fidelity

- Tokens, selectors, values and timings are transcribed from the uploaded 820-line XAML.
- The reference contains a mock Root & Reed overview with sample names, orders, dollar values, static percentages and sample notifications. None are valid Restaurant data.
- It uses blur on ambient background ellipses; it does not apply true backdrop blur to every card.
- It does not contain a complete cross-window transition framework.


## 9. Final acceptance
Phase 5 was completed on 2026-11-29. The final branch-head Release build and all 102 tests passed; Linux x64 and Windows x64 self-contained packages published successfully. The Linux package was launched in an X11 virtual display, all five module tabs and empty/selection states were visually inspected, tab navigation was exercised, and the minimum supported 1040×680 window size was checked. The original uploaded XAML remains preserved byte-for-byte in the compressed documentation archive described in docs/ui-reference/README.md.
