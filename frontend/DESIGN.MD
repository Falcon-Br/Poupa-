---
name: Fiscal Integrity
colors:
  surface: '#f8f9ff'
  surface-dim: '#cbdbf5'
  surface-bright: '#f8f9ff'
  surface-container-lowest: '#ffffff'
  surface-container-low: '#eff4ff'
  surface-container: '#e5eeff'
  surface-container-high: '#dce9ff'
  surface-container-highest: '#d3e4fe'
  on-surface: '#0b1c30'
  on-surface-variant: '#3f4946'
  inverse-surface: '#213145'
  inverse-on-surface: '#eaf1ff'
  outline: '#6f7976'
  outline-variant: '#bec9c5'
  surface-tint: '#1e695c'
  primary: '#004a3f'
  on-primary: '#ffffff'
  primary-container: '#146356'
  on-primary-container: '#95dccc'
  inverse-primary: '#8dd4c3'
  secondary: '#006d37'
  on-secondary: '#ffffff'
  secondary-container: '#6bfe9c'
  on-secondary-container: '#00743a'
  tertiary: '#880002'
  on-tertiary: '#ffffff'
  tertiary-container: '#ab2017'
  on-tertiary-container: '#ffc0b6'
  error: '#ba1a1a'
  on-error: '#ffffff'
  error-container: '#ffdad6'
  on-error-container: '#93000a'
  primary-fixed: '#a9f0df'
  primary-fixed-dim: '#8dd4c3'
  on-primary-fixed: '#00201b'
  on-primary-fixed-variant: '#005045'
  secondary-fixed: '#6bfe9c'
  secondary-fixed-dim: '#4ae183'
  on-secondary-fixed: '#00210c'
  on-secondary-fixed-variant: '#005228'
  tertiary-fixed: '#ffdad5'
  tertiary-fixed-dim: '#ffb4a9'
  on-tertiary-fixed: '#410000'
  on-tertiary-fixed-variant: '#910807'
  background: '#f8f9ff'
  on-background: '#0b1c30'
  surface-variant: '#d3e4fe'
typography:
  headline-lg:
    fontFamily: Manrope
    fontSize: 32px
    fontWeight: '700'
    lineHeight: 40px
    letterSpacing: -0.02em
  headline-lg-mobile:
    fontFamily: Manrope
    fontSize: 24px
    fontWeight: '700'
    lineHeight: 32px
    letterSpacing: -0.02em
  headline-md:
    fontFamily: Manrope
    fontSize: 20px
    fontWeight: '600'
    lineHeight: 28px
  body-lg:
    fontFamily: Inter
    fontSize: 16px
    fontWeight: '400'
    lineHeight: 24px
  body-sm:
    fontFamily: Inter
    fontSize: 14px
    fontWeight: '400'
    lineHeight: 20px
  label-caps:
    fontFamily: Inter
    fontSize: 12px
    fontWeight: '600'
    lineHeight: 16px
    letterSpacing: 0.05em
  data-mono:
    fontFamily: JetBrains Mono
    fontSize: 14px
    fontWeight: '500'
    lineHeight: 20px
rounded:
  sm: 0.25rem
  DEFAULT: 0.5rem
  md: 0.75rem
  lg: 1rem
  xl: 1.5rem
  full: 9999px
spacing:
  base: 4px
  xs: 4px
  sm: 8px
  md: 16px
  lg: 24px
  xl: 40px
  gutter: 16px
  margin-mobile: 16px
  margin-desktop: 32px
---

## Brand & Style

This design system centers on a narrative of **Established Trust** and **Operational Clarity**. It is designed for high-stakes financial environments where information density must coexist with visual calm. The brand personality is professional, reliable, and discreet—acting as a silent partner in the user's wealth management.

The aesthetic follows a **Corporate / Modern** style with a focus on precision. It utilizes generous whitespace to reduce cognitive load and a structured grid to convey stability. While the system is fundamentally flat and functional, it incorporates subtle depth through tonal layering and micro-interactions to provide the user with tactile feedback, ensuring the interface feels responsive and alive.

## Colors

The palette is anchored by a deep professional green, symbolizing growth and stability.

- **Primary (#146356):** Used for navigation headers, primary action buttons, and active states. It provides the "institutional" weight of the interface.
- **Success Green (#2ECC71):** Reserved for positive financial indicators, upward trends, and completed transactions.
- **Expense Red (#E74C3C):** Utilized for outflows, negative balances, and critical alerts.
- **Neutral Grays:** A range of Slate-inspired neutrals (from `#F8FAFC` to `#0F172A`) handles text hierarchy, borders, and background layering.

The default mode is **Light**, utilizing a paper-white background (`#FFFFFF`) to ensure maximum legibility and a clean, ledger-like feel.

## Typography

The typography strategy prioritizes readability and data clarity.

- **Manrope** is used for headings to provide a modern, slightly geometric character that feels approachable yet sophisticated.
- **Inter** serves as the workhorse for all body copy and UI elements, chosen for its exceptional legibility at small sizes.
- **JetBrains Mono** is introduced specifically for numerical data, account numbers, and transaction lists. The monospaced nature ensures that columns of numbers align perfectly, aiding in quick scanning of financial statements.

Maintain a strict hierarchy: use `label-caps` for section headers and `data-mono` for any currency or percentage values.

## Layout & Spacing

This design system utilizes a **8px soft grid** system. All margins and paddings must be multiples of 4px or 8px to ensure visual rhythm.

- **Desktop:** A 12-column fixed grid with a max-width of 1200px. Gutters are set to 24px.
- **Tablet:** A 6-column fluid grid with 16px gutters and 24px side margins.
- **Mobile:** A 2-column fluid grid with 16px gutters and 16px side margins.

Content should be grouped in logical "modules" using the `lg` (24px) spacing unit between distinct sections, while internal card padding should default to `md` (16px).

## Elevation & Depth

Hierarchy is achieved through **Tonal Layers** and **Ambient Shadows**. This design system avoids heavy drop shadows in favor of subtle, blurred elevations that mimic natural lighting.

- **Level 0 (Background):** `#F8FAFC` - The base canvas.
- **Level 1 (Cards/Surface):** `#FFFFFF` - Used for the primary content containers. These feature a very soft shadow: `0px 2px 4px rgba(20, 99, 86, 0.04), 0px 4px 12px rgba(0, 0, 0, 0.03)`.
- **Level 2 (Modals/Popovers):** Higher elevation with a more pronounced shadow to indicate focus and separation from the base grid.

Outlines are used sparingly, primarily in a light gray (`#E2E8F0`) to define boundaries on white surfaces without adding visual weight.

## Shapes

The shape language is defined by **Rounded** corners, striking a balance between the rigidity of traditional banking and the friendliness of modern fintech.

- **Standard Elements:** 0.5rem (8px) for buttons, input fields, and small widgets.
- **Containers:** `rounded-lg` (16px) for main content cards and dashboard modules.
- **Interactive Prompts:** `rounded-xl` (24px) for modals and bottom sheets.

Consistent corner radii across all components ensure the interface feels cohesive and intentionally designed.

## Components

### Buttons
Primary buttons use the Primary Green (`#146356`) with white text. Secondary buttons use a ghost style (Primary Green border and text) to indicate secondary actions like "Export" or "View Details."

### Cards
Cards are the primary organizational unit. They must have a white background, an 8px corner radius, and the subtle ambient shadow defined in the Elevation section. No heavy borders.

### Input Fields
Fields utilize a light gray border (`#CBD5E1`) that transitions to Primary Green on focus. Labels sit above the field in `body-sm` weight. Validation errors must use Expense Red.

### Status Indicators
Status chips use a "Tinted" approach: a low-opacity background of the status color with high-contrast text.
- *Success:* 10% opacity Success Green background / 100% opacity text.
- *Pending:* 10% opacity Neutral background / 100% opacity text.

### Notifications
In-app notifications appear as "Toasts" at the top-right (desktop) or top-center (mobile). They should be slim, monochromatic (using Neutral Grays for the base), with a small icon indicating the category (Success, Error, Info). They do not interrupt the user's flow; they slide in and persist for 4 seconds.
