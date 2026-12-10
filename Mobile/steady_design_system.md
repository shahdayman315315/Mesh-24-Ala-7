---
name: "Steady"
description: "A calm, airy, flat light-mode design system for Steady, a weekly employee wellbeing check-in mobile app."
---

## Overview

Steady is a calm weekly wellbeing check-in app for employees. The interface is airy, unhurried, and reassuring—built on a warm pale butter-yellow canvas with crisp ivory cards, deep navy typography, and warm gold accents. It avoids clinical coldness and visual noise: flat surfaces, generous breathing room, hairline borders, and sentence-case copy create a quiet space for reflection.

- **Brand personality:** Calm, trustworthy, gentle, and grounded.
- **Target audience:** Employees checking in on their weekly workload and wellbeing.
- **Domain guardrails:** English only. Sentence case text only. The app never displays or asks for Gender. Any wellbeing result is always framed as a "model estimate, not a diagnosis".

## Colors

The palette pairs a warm pale butter-yellow ground (`#FBF6E0`) with deep navy (`#1D2B4F`) for primary actions and headings, soft gold (`#F6E6A6`) for button labels, and warm gold (`#E9C25A`) for subtle highlights. Cards and inputs sit on `#FFFDF3` with a 1px `#EBDFA8` border. Semantic indicators use brick red (`#A8452C`) for increases/positive strain and forest green (`#2F7A5C`) for decreases.

```yaml
colors:
  primary: "#1D2B4F"
  on-primary: "#F6E6A6"
  accent: "#E9C25A"
  on-accent: "#1D2B4F"
  accent-soft: "#F3E3A0"
  surface: "#FBF6E0"
  on-surface: "#1D2B4F"
  surface-card: "#FFFDF3"
  on-surface-variant: "#5F6785"
  outline: "#9AA0B8"
  outline-variant: "#EBDFA8"
  increase: "#A8452C"
  on-increase: "#FFFDF3"
  increase-soft: "#F6DDD3"
  decrease: "#2F7A5C"
  on-decrease: "#FFFDF3"
  navy-soft: "#26376A"
  navy-outline: "#3A4B7E"
  navy-muted: "#C9D0E6"
  surface-white: "#FFFFFF"
```

## Typography

**Lora** (serif, weight 500) brings editorial warmth to headings, brand wordmarks, and key numbers, while **DM Sans** handles all body copy, form labels, and button text with clean legibility.

```yaml
typography:
  display-lg:
    fontFamily: "Lora"
    fontSize: 36px
    fontWeight: 500
    lineHeight: 42px
    letterSpacing: -0.4px
  display-lg-mobile:
    fontFamily: "Lora"
    fontSize: 32px
    fontWeight: 500
    lineHeight: 38px
    letterSpacing: -0.3px
  headline-lg:
    fontFamily: "Lora"
    fontSize: 28px
    fontWeight: 500
    lineHeight: 34px
    letterSpacing: -0.2px
  headline-md:
    fontFamily: "Lora"
    fontSize: 22px
    fontWeight: 500
    lineHeight: 28px
    letterSpacing: 0px
  title-md:
    fontFamily: "Lora"
    fontSize: 20px
    fontWeight: 500
    lineHeight: 26px
    letterSpacing: 0px
  body-lg:
    fontFamily: "DM Sans"
    fontSize: 16px
    fontWeight: 400
    lineHeight: 24px
    letterSpacing: 0px
  body-md:
    fontFamily: "DM Sans"
    fontSize: 15px
    fontWeight: 400
    lineHeight: 22px
    letterSpacing: 0px
  label-lg:
    fontFamily: "DM Sans"
    fontSize: 16px
    fontWeight: 600
    lineHeight: 22px
    letterSpacing: 0px
  label-md:
    fontFamily: "DM Sans"
    fontSize: 14px
    fontWeight: 500
    lineHeight: 20px
    letterSpacing: 0px
  label-sm:
    fontFamily: "DM Sans"
    fontSize: 12px
    fontWeight: 500
    lineHeight: 16px
    letterSpacing: 0px
```

## Layout & Spacing

Designed mobile-first for iOS (`390x844`) with generous horizontal page margins (`24px`), airy vertical rhythm, and a single-column flow. Main app destinations share a bottom tab bar (`Home`, `Check-in`, `History`, `Profile`) with thin line icons—active tab in deep navy (`#1D2B4F`), inactive in muted slate (`#9AA0B8`). Auth and onboarding screens omit the tab bar.

```yaml
spacing:
  gutter-xs: 4px
  gutter-sm: 8px
  gutter-md: 16px
  gutter-lg: 24px
  gutter-xl: 32px
  section: 40px
  page-margin: 24px
```

## Elevation & Depth

Strictly **flat** with **low-contrast outlines**. No heavy drop shadows, no gradients, and no neon glows. Visual separation relies on generous whitespace and a crisp 1px `#EBDFA8` border around `#FFFDF3` cards and inputs.

## Shapes

Soft, approachable geometry: cards use `20px` corners, form inputs use `16px` corners, primary buttons are fully rounded pills (`54px` tall), and chips are pill-shaped.

```yaml
rounded:
  sm: 8px
  DEFAULT: 12px
  md: 12px
  lg: 16px
  xl: 20px
  2xl: 30px
  full: 9999px
```

## Motion & Micro-interaction

Motion is gentle and unhurried, matching the calm tone of a weekly reflection. Interactive states transition smoothly without bounce or layout shift.

```yaml
motion:
  state-change:
    duration: 150ms
    delay: 0ms
    timingFunction: ease-out
  surface-enter:
    duration: 240ms
    delay: 0ms
    timingFunction: cubic-bezier(0.2, 0, 0, 1)
  surface-exit:
    duration: 160ms
    delay: 0ms
    timingFunction: cubic-bezier(0.3, 0, 1, 1)
```

## Voice & Content Strategy

- **Tone of voice:** Warm, calm, concise, and non-judgmental. Speaks plainly to employees about workload and energy without clinical jargon.
- **Capitalisation:** Sentence case text only across all headings, labels, buttons, chips, and navigation items.
- **Terminology:** Always frame any wellbeing score or insight as a "model estimate, not a diagnosis". Never display or collect Gender.
- **Button and action labels:** Clear, calm action phrases in sentence case (e.g., "Sign in", "Create an account", "Forgot password?").

## Components

Component implementations live as individual HTML sticker sheet files in
`components/`. Each file contains the canonical, styled HTML components with
`<!-- COMPONENT: name -->` comment markers. Read each file before use.

- **Button** → `@components/button.html` — `button-primary`, `button-icon`, `button-with-icon`
- **Card** → `@components/card.html` — `card-elevated`, `card-action`, `card-interactive`, `card-interactive-2`
- **Input Field** → `@components/input-field.html` — `input-field-text`, `input-field-icon`
- **Typography** → `@components/typography.html` — `typography-display`, `typography-body`, `typography-label`
