# ExamSphere UI design

| Color | Hex | Use |
| --- | --- | --- |
| Mint green | `#BCEBD9` | Success backgrounds and selection accents with charcoal text |
| Lavender | `#DCD6F7` | Secondary accents and informational surfaces with charcoal text |
| Warm ivory | `#F8F6F2` | Dashboard background |
| Charcoal | `#171717` | Text, strong boundaries, focus indicators on light surfaces, and solid primary buttons |
| White | `#FFFFFF` | Cards, forms, and labels on charcoal buttons |
| Warm grey | `#EBE8E3` | Secondary surfaces and decorative dividers |

Build a premium educational SaaS dashboard with a clean, modern layout. Use rounded cards, a spacing scale of 4, 8, 12, 16, 24, and 32 pixels, and a professional sans-serif such as Inter with system fallbacks. Use a readable 16 px body size and a clear heading hierarchy. Reserve pastel fills for secondary emphasis and status surfaces.

## Layout and components

- On desktop, use persistent role-aware navigation and flexible columns. On tablet, reduce the number of columns and collapse navigation as needed. On mobile, use a single column and a clearly labelled menu.
- Reuse navigation, cards, buttons, fields, tables, dialogs, and feedback components. Keep spacing, labels, focus behavior, and status patterns consistent.
- Use subtle transitions and respect reduced-motion settings. Keep examination timers readable without animation.
- Loading states explain what is being loaded. Empty states explain why records are absent. Errors include recovery steps and preserve valid input. Success messages confirm the completed action.
- Show statistics only when real data is available. Every displayed button must perform its labelled action.

## Accessibility targets

- Target WCAG AA. Use at least 4.5:1 contrast for normal text and 3:1 for large text and meaningful component boundaries or state indicators. Check hover, focus, and error states.
- Give inputs visible labels, connect field errors to their inputs, and announce asynchronous feedback. Combine color with text or icons for status.
- Use semantic navigation, a visible focus indicator, logical tab order, and predictable dialog focus. Support zoom and reflow on narrow screens.

## Phase 4 implementation

The shared theme is in frontend/src/styles/theme.css. Inter is bundled locally. The login page pairs a mint illustration panel and a lavender-accented book and graduation cap with an ivory form area. At mobile widths the illustration gives way to a compact brand header. The signed-in shell has a collapsible navigation menu, profile information and a sign-out button. Administrators have a directory with table rows that reflow into labelled account entries. Forms use native dialogs, validation and keyboard controls. Pending, empty, error and success states are included.

The written design specification guided this implementation. The referenced image was unavailable for a visual comparison. Automated checks cover selected widths and keyboard interactions. Full contrast, screen reader and zoom reviews are still needed.
