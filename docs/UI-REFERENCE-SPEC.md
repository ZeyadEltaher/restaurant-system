# UI Reference Specification — Glassmorphism

Status: **Reference analyzed; implementation not started**  
Primary source: `docs/ui-reference/MainWindow.axaml` (the original uploaded reference is currently supplied separately as `MainWindow.axaml`; copy it to the path above without editing it).  
Reference type: Avalonia XAML window with concrete resource tokens, selectors, transitions, templates and a complete dashboard composition.

## 1. Visual direction

Reproduce the reference's restrained, light glassmorphism rather than a generic neon/futuristic dashboard:
- Pale blue/lavender/mint atmospheric backdrop with large, soft blurred elliptical colour fields.
- Translucent white surfaces over the backdrop; subtle near-white 1px edges and soft diffuse shadows.
- Dark blue-grey primary ink, muted secondary ink, fine low-contrast dividers.
- One saturated royal-blue action accent, with darker hover/pressed states; green reserved for positive deltas.
- Rounded but controlled geometry: 16px panels, 10px controls, 8px badges/table headers.
- Glass should remain a surface treatment, not reduce contrast or readability. Use opaque/near-opaque fallback surfaces where blur/transparency is unsupported.

## 2. Source design tokens

The uploaded reference declares these concrete values:
- Backdrop gradient: `#E3ECF8` → `#ECE8F8` → `#E2F1F2`.
- Glass: `#B8FFFFFF`; edge: `#E6FFFFFF`; control: `#99FFFFFF`; control hover: `#D9FFFFFF`; solid glass: `#F2FFFFFF`.
- Primary ink: `#172033`; secondary ink: `#4B576A`.
- Accent: `#2D5BE3`; hover: `#2449C2`; pressed: `#1D3BA0`; on-accent: white.
- Positive: `#17704A`; chart bar: `#7A94E8`.
- Spacing rhythm: 4 / 8 / 12 / 16 / 20 / 24.
- Typography: Inter; page title 24px, section title 16px, body 14px, secondary 13px, figures 26px.
- Main top bar 64px; search 44px; buttons 40px; filter chips 36px.

These are source values, not permission to replace business meaning or invent sample data. Apply semantic tokens consistently across every view.

## 3. Component language

- **Glass panel:** translucent white fill, near-white 1px border, 16px radius, soft shadow `0 8 32 0 #190F1F3D`.
- **Primary button:** solid accent, white semibold label, 40px minimum height, 10px radius.
- **Secondary button/control:** translucent glass fill, subtle bright edge; stronger white fill on hover.
- **Navigation tab:** quiet text/icon by default; active tab becomes a near-solid glass pill.
- **Search:** 44px glass inset, icon and border respond to hover/focus; focus uses accent edge/icon.
- **Filter chips:** 36px controls; selected chip is accent-filled; hover lifts by 1px.
- **Tables/lists:** clean header tint, thin row separators, restrained row hover tint; status shown with compact semantic badge.
- **Metrics:** large 26px figures with muted labels and restrained positive/negative deltas.
- **Charts:** minimal gridlines, compact labels, rounded blue bars; bars animate height and brighten on hover.
- **Notifications/popovers:** glass panel that fades and slides into place instead of abruptly appearing.

## 4. Motion and interaction contract

Source timings:
- Button transform: 140ms CubicEaseOut; hover translateY(-1px); press scale(0.97).
- Button background/border/foreground colour transitions: 160ms.
- Filter chip transform: 140ms; colour transitions: 180ms; hover lift 1px.
- Table row hover tint: 140ms; row entrance opacity: 280ms.
- Chart bar height and entrance: 360ms CubicEaseOut; hover colour: 140ms.
- Alert panel opacity + vertical translation: 180ms CubicEaseOut, from translateY(-8px).

Use these as the motion baseline for equivalent interactions across the app. Respect reduced-motion/accessibility settings where available. Avoid animating layout dimensions or every element gratuitously. Window/view navigation should feel continuous and calm; use a short fade/slide transition only where the Avalonia navigation architecture supports it without breaking focus, state, or performance. The source demonstrates an alerts-panel transition, not a complete window-navigation animation system; do not claim exact navigation timing is source-defined.

## 5. Layout and information hierarchy

The reference dashboard composition:
1. Floating glass top navigation bar with brand, icon+label tabs, alert action and account identity.
2. Page heading/date and one dominant primary action.
3. Two-column dashboard: broad operational/search/table column and narrower insight column.
4. Search and wrapping status filters precede the main data table.
5. Table uses a tinted header strip, compact rows, a narrow status-colour rail, clear numeric alignment and concise status pills.
6. Insight column stacks a 2×2 metric panel, sales chart with period selectors, then ranked/popular items.
7. Alerts panel is a right-aligned overlay, visually separate from the scrolling page.

This is a composition reference, not a mandate to copy irrelevant sample modules. Map actual Restaurant features and data into equivalent hierarchy. Do not introduce Customers, Payments or Analytics modules merely because the sample has them.

## 6. Typography, spacing and geometry

Use Inter consistently if licensing/runtime packaging permits; otherwise select a metrically close installed fallback and document it. Maintain the source's hierarchy and rhythm. Align figures, labels and controls carefully; prefer compact secondary labels, clear line heights and consistent 4px-based spacing. Preserve usable density in inventory tables and order workflows.

## 7. Product adaptation rules

- Keep Restaurant's actual modules, terminology, commands, validation, stock warnings, recipe/order flows and business rules intact.
- No fake KPIs, hard-coded sample orders, placeholder chart values or decorative data.
- Every interactive state must be real: hover, pressed, selected, focused, disabled, loading, empty, error, confirmation and success.
- Apply one shared design system to all application views, dialogs, flyouts and reusable controls.
- Preserve keyboard navigation, visible focus, accessible names, readable contrast, sensible hit targets, and clear destructive-action distinction.
- Test at supported window sizes; prevent clipping, horizontal overflow and inaccessible dialogs.
- Do not force a two-column dashboard layout onto narrow screens or dense transactional forms.

## 8. Implementation sequence

1. Preserve the original reference file in-repository unchanged at `docs/ui-reference/MainWindow.axaml`.
2. Audit all existing views, dialogs, shared styles, view models and navigation before changing visuals.
3. Establish shared resource dictionaries/design tokens and reusable Avalonia control styles.
4. Implement the application shell and navigation transitions.
5. Redesign each existing view using its real content and workflows.
6. Add consistent empty/loading/error/confirmation states and accessibility behavior.
7. Verify Release build, automated tests, and manual visual/interaction acceptance for every view.

## 9. Source limitations

The source is a single desktop dashboard window. It provides detailed styling and one example composition, but it does not define every Restaurant module, every responsive breakpoint, a complete dark theme, or a complete cross-view/window transition system. Those details must be adapted consistently and explicitly rather than invented and attributed to the source.
