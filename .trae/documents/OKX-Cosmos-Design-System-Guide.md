# OKX Cosmos - Design System Guide

## 📋 Document Overview

**Document ID:** OKX-DESIGN-001  
**Version:** 1.0  
**Created:** 2024-12-20  
**Last Updated:** 2024-12-20  
**Status:** Active  

**Dependencies:**
- [OKX-Cosmos-Implementation-Plan.md](./OKX-Cosmos-Implementation-Plan.md)
- [OKX-Cosmos-CoinGecko-Clone-PRD.md](./OKX-Cosmos-CoinGecko-Clone-PRD.md)

---

## 1. DESIGN PRINCIPLES

### 1.1 Core Principles

**Clarity First**
- Information hierarchy should be immediately clear
- Critical data (prices, changes) prominently displayed
- Minimal cognitive load for users

**Data-Driven Design**
- Numbers and charts are the primary content
- Visual design supports data comprehension
- Real-time updates feel natural and smooth

**Trust & Reliability**
- Professional appearance builds confidence
- Consistent behavior across all interactions
- Error states are helpful, not alarming

**Performance-Conscious**
- Fast loading takes priority over visual complexity
- Progressive enhancement for slower connections
- Smooth animations that don't block interactions

### 1.2 Visual Language

**Modern Financial Interface**
- Clean, minimal aesthetic inspired by Bloomberg Terminal
- High contrast for data readability
- Subtle use of color to convey meaning
- Professional typography that scales well

**Color Psychology**
- Green: Positive changes, gains, success
- Red: Negative changes, losses, warnings
- Blue: Neutral information, links, actions
- Gray: Secondary information, disabled states

---

## 2. COLOR SYSTEM

### 2.1 Brand Colors

```css
:root {
  /* Primary Brand */
  --color-primary-50: #E8F5F0;
  --color-primary-100: #C6E7D8;
  --color-primary-200: #9DD6C0;
  --color-primary-300: #74C5A8;
  --color-primary-400: #4BB490;
  --color-primary-500: #1DB584; /* Main brand color */
  --color-primary-600: #17A373;
  --color-primary-700: #129162;
  --color-primary-800: #0D7F51;
  --color-primary-900: #0D5A42;
}
```

### 2.2 Semantic Colors

```css
:root {
  /* Success (Gains) */
  --color-success-50: #E8F5F0;
  --color-success-500: #1DB584;
  --color-success-600: #17A373;
  --color-success-700: #129162;
  
  /* Danger (Losses) */
  --color-danger-50: #FEF2F2;
  --color-danger-500: #EA3943;
  --color-danger-600: #DC2626;
  --color-danger-700: #B91C1C;
  
  /* Warning */
  --color-warning-50: #FFFBEB;
  --color-warning-500: #F59E0B;
  --color-warning-600: #D97706;
  
  /* Info */
  --color-info-50: #EFF6FF;
  --color-info-500: #3B82F6;
  --color-info-600: #2563EB;
}
```

### 2.3 Neutral Colors

```css
:root {
  /* Light Theme */
  --color-gray-50: #F8F9FA;
  --color-gray-100: #E9ECEF;
  --color-gray-200: #DEE2E6;
  --color-gray-300: #CED4DA;
  --color-gray-400: #ADB5BD;
  --color-gray-500: #6C757D;
  --color-gray-600: #495057;
  --color-gray-700: #343A40;
  --color-gray-800: #212529;
  --color-gray-900: #000000;
  
  /* Dark Theme */
  --color-dark-50: #F8F9FA;
  --color-dark-100: #3A3A3A;
  --color-dark-200: #404040;
  --color-dark-300: #4A4A4A;
  --color-dark-400: #5A5A5A;
  --color-dark-500: #6A6A6A;
  --color-dark-600: #8A8A8A;
  --color-dark-700: #AAAAAA;
  --color-dark-800: #CCCCCC;
  --color-dark-900: #FFFFFF;
}
```

### 2.4 Theme Implementation

```css
/* Light Theme */
[data-theme="light"] {
  --bg-primary: var(--color-gray-50);
  --bg-secondary: #FFFFFF;
  --bg-tertiary: var(--color-gray-100);
  --text-primary: var(--color-gray-900);
  --text-secondary: var(--color-gray-600);
  --text-tertiary: var(--color-gray-500);
  --border-primary: var(--color-gray-200);
  --border-secondary: var(--color-gray-100);
}

/* Dark Theme */
[data-theme="dark"] {
  --bg-primary: #1A1A1A;
  --bg-secondary: #2D2D2D;
  --bg-tertiary: #404040;
  --text-primary: var(--color-dark-900);
  --text-secondary: var(--color-dark-700);
  --text-tertiary: var(--color-dark-600);
  --border-primary: var(--color-dark-300);
  --border-secondary: var(--color-dark-200);
}
```

---

## 3. TYPOGRAPHY SYSTEM

### 3.1 Font Stack

```css
:root {
  /* Primary Font - Inter */
  --font-sans: 'Inter', -apple-system, BlinkMacSystemFont, 'Segoe UI', 
               'Roboto', 'Oxygen', 'Ubuntu', 'Cantarell', sans-serif;
  
  /* Monospace Font - For numbers */
  --font-mono: 'JetBrains Mono', 'SF Mono', 'Monaco', 'Inconsolata', 
               'Roboto Mono', 'Courier New', monospace;
}
```

### 3.2 Type Scale

```css
:root {
  /* Font Sizes */
  --text-xs: 0.75rem;    /* 12px */
  --text-sm: 0.875rem;   /* 14px */
  --text-base: 1rem;     /* 16px */
  --text-lg: 1.125rem;   /* 18px */
  --text-xl: 1.25rem;    /* 20px */
  --text-2xl: 1.5rem;    /* 24px */
  --text-3xl: 1.875rem;  /* 30px */
  --text-4xl: 2.25rem;   /* 36px */
  
  /* Line Heights */
  --leading-tight: 1.25;
  --leading-normal: 1.5;
  --leading-relaxed: 1.75;
  
  /* Font Weights */
  --font-normal: 400;
  --font-medium: 500;
  --font-semibold: 600;
  --font-bold: 700;
}
```

### 3.3 Typography Classes

```css
/* Headings */
.heading-1 {
  font-size: var(--text-4xl);
  font-weight: var(--font-bold);
  line-height: var(--leading-tight);
  letter-spacing: -0.025em;
}

.heading-2 {
  font-size: var(--text-3xl);
  font-weight: var(--font-bold);
  line-height: var(--leading-tight);
}

.heading-3 {
  font-size: var(--text-2xl);
  font-weight: var(--font-semibold);
  line-height: var(--leading-normal);
}

/* Body Text */
.body-large {
  font-size: var(--text-lg);
  font-weight: var(--font-normal);
  line-height: var(--leading-relaxed);
}

.body-base {
  font-size: var(--text-base);
  font-weight: var(--font-normal);
  line-height: var(--leading-normal);
}

.body-small {
  font-size: var(--text-sm);
  font-weight: var(--font-normal);
  line-height: var(--leading-normal);
}

/* Specialized Text */
.price-large {
  font-family: var(--font-mono);
  font-size: var(--text-2xl);
  font-weight: var(--font-bold);
  line-height: var(--leading-tight);
}

.price-medium {
  font-family: var(--font-mono);
  font-size: var(--text-lg);
  font-weight: var(--font-semibold);
  line-height: var(--leading-normal);
}

.percentage-change {
  font-family: var(--font-mono);
  font-size: var(--text-sm);
  font-weight: var(--font-medium);
}
```

---

## 4. SPACING SYSTEM

### 4.1 Spacing Scale

```css
:root {
  /* Base unit: 4px */
  --space-0: 0;
  --space-1: 0.25rem;  /* 4px */
  --space-2: 0.5rem;   /* 8px */
  --space-3: 0.75rem;  /* 12px */
  --space-4: 1rem;     /* 16px */
  --space-5: 1.25rem;  /* 20px */
  --space-6: 1.5rem;   /* 24px */
  --space-8: 2rem;     /* 32px */
  --space-10: 2.5rem;  /* 40px */
  --space-12: 3rem;    /* 48px */
  --space-16: 4rem;    /* 64px */
  --space-20: 5rem;    /* 80px */
  --space-24: 6rem;    /* 96px */
}
```

### 4.2 Component Spacing

```css
/* Card Padding */
.card-padding-sm { padding: var(--space-4); }
.card-padding-md { padding: var(--space-6); }
.card-padding-lg { padding: var(--space-8); }

/* Section Spacing */
.section-spacing-sm { margin-bottom: var(--space-8); }
.section-spacing-md { margin-bottom: var(--space-12); }
.section-spacing-lg { margin-bottom: var(--space-16); }

/* Element Spacing */
.element-spacing-xs { gap: var(--space-1); }
.element-spacing-sm { gap: var(--space-2); }
.element-spacing-md { gap: var(--space-4); }
.element-spacing-lg { gap: var(--space-6); }
```

---

## 5. COMPONENT LIBRARY

### 5.1 Button Components

```typescript
// Button Variants
interface ButtonProps {
  variant: 'primary' | 'secondary' | 'ghost' | 'danger'
  size: 'sm' | 'md' | 'lg'
  disabled?: boolean
  loading?: boolean
  icon?: React.ReactNode
  children: React.ReactNode
}

// Button Styles
const buttonVariants = {
  primary: 'bg-primary-500 text-white hover:bg-primary-600',
  secondary: 'bg-gray-100 text-gray-900 hover:bg-gray-200',
  ghost: 'bg-transparent text-gray-700 hover:bg-gray-100',
  danger: 'bg-danger-500 text-white hover:bg-danger-600'
}

const buttonSizes = {
  sm: 'px-3 py-1.5 text-sm',
  md: 'px-4 py-2 text-base',
  lg: 'px-6 py-3 text-lg'
}
```

### 5.2 Card Components

```typescript
interface CardProps {
  variant?: 'default' | 'elevated' | 'outlined'
  padding?: 'sm' | 'md' | 'lg'
  children: React.ReactNode
  className?: string
}

// Card Styles
const cardVariants = {
  default: 'bg-bg-secondary border border-border-primary',
  elevated: 'bg-bg-secondary shadow-lg border border-border-secondary',
  outlined: 'bg-transparent border-2 border-border-primary'
}
```

### 5.3 Table Components

```typescript
interface TableProps {
  data: any[]
  columns: TableColumn[]
  sortable?: boolean
  loading?: boolean
  onSort?: (field: string, direction: 'asc' | 'desc') => void
  onRowClick?: (row: any) => void
}

interface TableColumn {
  key: string
  label: string
  sortable?: boolean
  width?: string
  align?: 'left' | 'center' | 'right'
  render?: (value: any, row: any) => React.ReactNode
}
```

### 5.4 Chart Components

```typescript
interface PriceChartProps {
  data: ChartDataPoint[]
  timeframe: '1D' | '7D' | '1M' | '3M' | '1Y' | 'ALL'
  height?: number
  showVolume?: boolean
  showGrid?: boolean
  interactive?: boolean
  onTimeframeChange?: (timeframe: string) => void
}

interface SparklineProps {
  data: number[]
  width?: number
  height?: number
  color?: 'success' | 'danger' | 'neutral'
  strokeWidth?: number
}
```

---

## 6. LAYOUT SYSTEM

### 6.1 Grid System

```css
/* Container */
.container {
  width: 100%;
  max-width: 1280px;
  margin: 0 auto;
  padding: 0 var(--space-4);
}

@media (min-width: 640px) {
  .container { padding: 0 var(--space-6); }
}

@media (min-width: 1024px) {
  .container { padding: 0 var(--space-8); }
}

/* Grid */
.grid {
  display: grid;
  gap: var(--space-6);
}

.grid-cols-1 { grid-template-columns: repeat(1, 1fr); }
.grid-cols-2 { grid-template-columns: repeat(2, 1fr); }
.grid-cols-3 { grid-template-columns: repeat(3, 1fr); }
.grid-cols-4 { grid-template-columns: repeat(4, 1fr); }

/* Responsive Grid */
@media (min-width: 640px) {
  .sm\\:grid-cols-2 { grid-template-columns: repeat(2, 1fr); }
  .sm\\:grid-cols-3 { grid-template-columns: repeat(3, 1fr); }
}

@media (min-width: 768px) {
  .md\\:grid-cols-3 { grid-template-columns: repeat(3, 1fr); }
  .md\\:grid-cols-4 { grid-template-columns: repeat(4, 1fr); }
}

@media (min-width: 1024px) {
  .lg\\:grid-cols-4 { grid-template-columns: repeat(4, 1fr); }
  .lg\\:grid-cols-6 { grid-template-columns: repeat(6, 1fr); }
}
```

### 6.2 Layout Templates

```typescript
// Dashboard Layout
interface DashboardLayoutProps {
  sidebar?: React.ReactNode
  header?: React.ReactNode
  children: React.ReactNode
}

// Page Layout
interface PageLayoutProps {
  title: string
  subtitle?: string
  actions?: React.ReactNode
  children: React.ReactNode
  breadcrumbs?: BreadcrumbItem[]
}

// Modal Layout
interface ModalLayoutProps {
  isOpen: boolean
  onClose: () => void
  title: string
  size?: 'sm' | 'md' | 'lg' | 'xl'
  children: React.ReactNode
}
```

---

## 7. RESPONSIVE DESIGN

### 7.1 Breakpoints

```css
:root {
  --breakpoint-sm: 640px;   /* Mobile landscape */
  --breakpoint-md: 768px;   /* Tablet */
  --breakpoint-lg: 1024px;  /* Desktop */
  --breakpoint-xl: 1280px;  /* Large desktop */
  --breakpoint-2xl: 1536px; /* Extra large */
}
```

### 7.2 Mobile-First Approach

```css
/* Base styles (mobile) */
.coin-table {
  display: block;
  overflow-x: auto;
}

.coin-row {
  display: flex;
  flex-direction: column;
  padding: var(--space-4);
  border-bottom: 1px solid var(--border-primary);
}

/* Tablet and up */
@media (min-width: 768px) {
  .coin-table {
    display: table;
    width: 100%;
  }
  
  .coin-row {
    display: table-row;
    padding: 0;
  }
}

/* Desktop and up */
@media (min-width: 1024px) {
  .coin-table {
    font-size: var(--text-sm);
  }
}
```

### 7.3 Touch-Friendly Design

```css
/* Minimum touch target size */
.touch-target {
  min-height: 44px;
  min-width: 44px;
  display: flex;
  align-items: center;
  justify-content: center;
}

/* Touch-friendly spacing */
.mobile-spacing {
  padding: var(--space-4);
  margin: var(--space-2) 0;
}

@media (min-width: 768px) {
  .mobile-spacing {
    padding: var(--space-2);
    margin: var(--space-1) 0;
  }
}
```

---

## 8. ANIMATION SYSTEM

### 8.1 Animation Tokens

```css
:root {
  /* Duration */
  --duration-fast: 150ms;
  --duration-normal: 250ms;
  --duration-slow: 350ms;
  
  /* Easing */
  --ease-in: cubic-bezier(0.4, 0, 1, 1);
  --ease-out: cubic-bezier(0, 0, 0.2, 1);
  --ease-in-out: cubic-bezier(0.4, 0, 0.2, 1);
  
  /* Spring */
  --ease-spring: cubic-bezier(0.175, 0.885, 0.32, 1.275);
}
```

### 8.2 Common Animations

```css
/* Fade In */
@keyframes fadeIn {
  from { opacity: 0; }
  to { opacity: 1; }
}

/* Slide Up */
@keyframes slideUp {
  from {
    opacity: 0;
    transform: translateY(10px);
  }
  to {
    opacity: 1;
    transform: translateY(0);
  }
}

/* Scale In */
@keyframes scaleIn {
  from {
    opacity: 0;
    transform: scale(0.95);
  }
  to {
    opacity: 1;
    transform: scale(1);
  }
}

/* Pulse (for loading states) */
@keyframes pulse {
  0%, 100% { opacity: 1; }
  50% { opacity: 0.5; }
}
```

### 8.3 Animation Classes

```css
.animate-fade-in {
  animation: fadeIn var(--duration-normal) var(--ease-out);
}

.animate-slide-up {
  animation: slideUp var(--duration-normal) var(--ease-out);
}

.animate-scale-in {
  animation: scaleIn var(--duration-fast) var(--ease-spring);
}

.animate-pulse {
  animation: pulse 2s var(--ease-in-out) infinite;
}

/* Hover animations */
.hover-lift {
  transition: transform var(--duration-fast) var(--ease-out);
}

.hover-lift:hover {
  transform: translateY(-2px);
}

.hover-scale {
  transition: transform var(--duration-fast) var(--ease-out);
}

.hover-scale:hover {
  transform: scale(1.05);
}
```

---

## 9. ICON SYSTEM

### 9.1 Icon Guidelines

**Icon Library:** Lucide React
- Consistent stroke width (2px)
- 24px default size
- Scalable for different contexts
- Semantic naming

**Usage Principles:**
- Icons should enhance, not replace text
- Use consistent sizing within components
- Maintain proper contrast ratios
- Consider touch targets on mobile

### 9.2 Icon Components

```typescript
interface IconProps {
  name: string
  size?: number | 'sm' | 'md' | 'lg'
  color?: string
  className?: string
}

// Icon sizes
const iconSizes = {
  sm: 16,
  md: 20,
  lg: 24
}

// Common icons
export const Icons = {
  // Navigation
  menu: Menu,
  close: X,
  chevronDown: ChevronDown,
  chevronUp: ChevronUp,
  
  // Actions
  plus: Plus,
  minus: Minus,
  edit: Edit,
  delete: Trash2,
  search: Search,
  
  // Status
  check: Check,
  alert: AlertTriangle,
  info: Info,
  
  // Finance
  trendingUp: TrendingUp,
  trendingDown: TrendingDown,
  dollarSign: DollarSign,
  
  // Social
  twitter: Twitter,
  github: Github,
  discord: MessageCircle
}
```

---

## 10. ACCESSIBILITY GUIDELINES

### 10.1 Color Accessibility

```css
/* Ensure sufficient contrast ratios */
.text-primary { color: var(--text-primary); } /* 4.5:1 minimum */
.text-secondary { color: var(--text-secondary); } /* 3:1 minimum */

/* Don't rely on color alone */
.price-positive {
  color: var(--color-success-600);
}

.price-positive::before {
  content: "↗";
  margin-right: var(--space-1);
}

.price-negative {
  color: var(--color-danger-600);
}

.price-negative::before {
  content: "↘";
  margin-right: var(--space-1);
}
```

### 10.2 Focus Management

```css
/* Custom focus styles */
.focus-ring {
  outline: 2px solid var(--color-primary-500);
  outline-offset: 2px;
}

/* Skip to content link */
.skip-link {
  position: absolute;
  top: -40px;
  left: 6px;
  background: var(--bg-secondary);
  color: var(--text-primary);
  padding: 8px;
  text-decoration: none;
  border-radius: 4px;
  z-index: 1000;
}

.skip-link:focus {
  top: 6px;
}
```

### 10.3 Screen Reader Support

```typescript
// ARIA labels for complex components
interface TableProps {
  'aria-label'?: string
  'aria-describedby'?: string
}

// Screen reader only text
const ScreenReaderOnly = ({ children }: { children: React.ReactNode }) => (
  <span className="sr-only">{children}</span>
)

// Usage example
<button aria-label="Add Bitcoin to watchlist">
  <PlusIcon />
  <ScreenReaderOnly>Add to watchlist</ScreenReaderOnly>
</button>
```

---

## 11. PERFORMANCE GUIDELINES

### 11.1 CSS Performance

```css
/* Use CSS custom properties for theming */
.card {
  background-color: var(--bg-secondary);
  border-color: var(--border-primary);
  transition: background-color var(--duration-fast) var(--ease-out);
}

/* Avoid expensive properties in animations */
.smooth-animation {
  /* Good: transform and opacity */
  transition: transform var(--duration-normal) var(--ease-out),
              opacity var(--duration-normal) var(--ease-out);
}

.avoid-animation {
  /* Avoid: width, height, top, left */
  transition: width var(--duration-normal) var(--ease-out);
}
```

### 11.2 Component Performance

```typescript
// Memoize expensive components
const CoinChart = React.memo(({ data, timeframe }: CoinChartProps) => {
  // Chart implementation
})

// Use callback memoization
const CoinTable = ({ coins, onSort }: CoinTableProps) => {
  const handleSort = useCallback((field: string) => {
    onSort?.(field)
  }, [onSort])
  
  return (
    // Table implementation
  )
}
```

---

## 12. IMPLEMENTATION CHECKLIST

### 12.1 Setup Checklist

- [ ] Install and configure Tailwind CSS
- [ ] Setup CSS custom properties
- [ ] Configure theme switching
- [ ] Install Radix UI primitives
- [ ] Setup Lucide React icons
- [ ] Configure font loading (Inter)
- [ ] Setup responsive breakpoints
- [ ] Implement dark mode toggle

### 12.2 Component Checklist

For each component:
- [ ] Follows design tokens
- [ ] Responsive design implemented
- [ ] Accessibility features included
- [ ] TypeScript interfaces defined
- [ ] Loading states handled
- [ ] Error states handled
- [ ] Animation/transitions added
- [ ] Documentation written
- [ ] Tests written

### 12.3 Quality Checklist

- [ ] Color contrast ratios verified
- [ ] Keyboard navigation tested
- [ ] Screen reader compatibility checked
- [ ] Mobile touch targets verified
- [ ] Performance benchmarks met
- [ ] Cross-browser compatibility tested
- [ ] Design system consistency maintained

---

## 13. MAINTENANCE & EVOLUTION

### 13.1 Design Token Updates

When updating design tokens:
1. Update CSS custom properties
2. Test across all components
3. Verify accessibility compliance
4. Update documentation
5. Communicate changes to team

### 13.2 Component Library Growth

Adding new components:
1. Follow established patterns
2. Use existing design tokens
3. Implement accessibility features
4. Write comprehensive documentation
5. Add to Storybook (if applicable)
6. Write tests

### 13.3 Version Control

- Design system changes are versioned
- Breaking changes are clearly documented
- Migration guides provided for major updates
- Backward compatibility maintained when possible

---

**Document Maintainer:** Design Team  
**Review Schedule:** Monthly design reviews, quarterly major updates  
**Feedback:** Design system feedback collected via team surveys

---

*This design system guide ensures consistency, accessibility, and maintainability across the entire OKX Cosmos application. All developers should reference this guide when implementing UI components.*