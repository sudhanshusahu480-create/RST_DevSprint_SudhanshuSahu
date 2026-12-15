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

This specification guides a later frontend phase.
