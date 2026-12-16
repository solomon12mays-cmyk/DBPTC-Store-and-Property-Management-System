export function MenuHamburgerIcon({ size = 18 }) {
  return (
    <svg
      width={size}
      height={size}
      viewBox="0 0 24 24"
      fill="none"
      stroke="currentColor"
      strokeWidth="2.1"
      strokeLinecap="round"
      strokeLinejoin="round"
      aria-hidden="true"
    >
      <line x1="3" y1="6" x2="21" y2="6" />
      <line x1="3" y1="12" x2="21" y2="12" />
      <line x1="3" y1="18" x2="21" y2="18" />
    </svg>
  )
}

export function SidebarCloseIcon({ size = 17 }) {
  return (
    <svg
      width={size}
      height={size}
      viewBox="0 0 24 24"
      fill="none"
      stroke="currentColor"
      strokeWidth="2.1"
      strokeLinecap="round"
      strokeLinejoin="round"
      aria-hidden="true"
    >
      <path d="M18 6L6 18" />
      <path d="M6 6l12 12" />
    </svg>
  )
}

export function RefreshIcon({ size = 16, spinning = false }) {
  return (
    <svg
      width={size}
      height={size}
      viewBox="0 0 24 24"
      fill="none"
      stroke="currentColor"
      strokeWidth="2"
      strokeLinecap="round"
      strokeLinejoin="round"
      aria-hidden="true"
      className={spinning ? 'spin-icon' : ''}
    >
      <path d="M21 12a9 9 0 1 1-2.64-6.36" />
      <path d="M21 3v6h-6" />
    </svg>
  )
}

export function BrandLogoIcon({ size = 24 }) {
  return (
    <svg
      width={size}
      height={size}
      viewBox="0 0 24 24"
      fill="none"
      stroke="currentColor"
      strokeWidth="1.9"
      strokeLinecap="round"
      strokeLinejoin="round"
      aria-hidden="true"
    >
      <path d="M3 9.5L12 4l9 5.5" />
      <path d="M5 10.5V20h14v-9.5" />
      <path d="M9 14h6" />
      <path d="M9 17.5h6" />
      <path d="M12 10.5V20" />
    </svg>
  )
}

export function NavIcon({ id, size = 18 }) {
  const props = {
    width: size,
    height: size,
    viewBox: '0 0 24 24',
    fill: 'none',
    stroke: 'currentColor',
    strokeWidth: '1.85',
    strokeLinecap: 'round',
    strokeLinejoin: 'round',
    'aria-hidden': true,
    className: 'nav-icon-svg',
  }

  switch (id) {
    case 'dashboard':
      return (
        <svg {...props}>
          <rect x="3" y="3" width="7.5" height="7.5" rx="1.5" />
          <rect x="13.5" y="3" width="7.5" height="7.5" rx="1.5" />
          <rect x="3" y="13.5" width="7.5" height="7.5" rx="1.5" />
          <rect x="13.5" y="13.5" width="7.5" height="7.5" rx="1.5" />
        </svg>
      )

    case 'organization':
      return (
        <svg {...props}>
          <rect x="9" y="3" width="6" height="4.5" rx="1" />
          <rect x="2.5" y="16" width="6" height="4.5" rx="1" />
          <rect x="15.5" y="16" width="6" height="4.5" rx="1" />
          <path d="M12 7.5V12" />
          <path d="M5.5 16v-2.2A1.8 1.8 0 0 1 7.3 12h9.4a1.8 1.8 0 0 1 1.8 1.8V16" />
        </svg>
      )

    case 'store':
      return (
        <svg {...props}>
          <path d="M3 8.5L12 4l9 4.5" />
          <path d="M4.5 9.5V20h15V9.5" />
          <path d="M8.5 13.5h7" />
          <path d="M8.5 17h7" />
          <path d="M8.5 13.5V20" />
          <path d="M15.5 13.5V20" />
        </svg>
      )

    case 'model19':
      return (
        <svg {...props}>
          <path d="M12 3v9.5" />
          <path d="M8.5 9l3.5 3.5L15.5 9" />
          <path d="M4 15v3.5A1.5 1.5 0 0 0 5.5 20h13a1.5 1.5 0 0 0 1.5-1.5V15" />
        </svg>
      )

    case 'model22':
      return (
        <svg {...props}>
          <path d="M12 13V3.5" />
          <path d="M8.5 7L12 3.5 15.5 7" />
          <path d="M4 15v3.5A1.5 1.5 0 0 0 5.5 20h13a1.5 1.5 0 0 0 1.5-1.5V15" />
        </svg>
      )

    case 'requisitions':
      return (
        <svg {...props}>
          <rect x="8.5" y="2.5" width="7" height="3.5" rx="1" />
          <path d="M8.5 4.5H6a2 2 0 0 0-2 2v13a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2v-13a2 2 0 0 0-2-2h-2.5" />
          <path d="M8 11.5h8" />
          <path d="M8 15.5h5.5" />
        </svg>
      )

    case 'assets':
      return (
        <svg {...props}>
          <path d="M14.7 6.3a4.2 4.2 0 0 0-5.5 5.4l-5.4 5.4a1.6 1.6 0 1 0 2.3 2.3l5.4-5.4a4.2 4.2 0 0 0 5.4-5.5l-2.3 2.3-2.2-.5-.5-2.2 2.8-1.8z" />
        </svg>
      )

    case 'planning':
      return (
        <svg {...props}>
          <path d="M14 3H6a2 2 0 0 0-2 2v14a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V9l-6-6z" />
          <path d="M14 3v6h6" />
          <path d="M8.5 17v-3" />
          <path d="M12 17v-5.5" />
          <path d="M15.5 17v-4" />
        </svg>
      )

    case 'admin':
      return (
        <svg {...props}>
          <path d="M12 3l7 3v5c0 4.5-3 8.2-7 9.5-4-1.3-7-5-7-9.5V6l7-3z" />
          <path d="M9.5 12l1.8 1.8L15 10" />
        </svg>
      )

    case 'settings':
      return (
        <svg {...props}>
          <circle cx="12" cy="12" r="3" />
          <path d="M19.4 15a1.65 1.65 0 0 0 .33 1.82l.06.06a2 2 0 1 1-2.83 2.83l-.06-.06a1.65 1.65 0 0 0-1.82-.33 1.65 1.65 0 0 0-1 1.51V21a2 2 0 1 1-4 0v-.09a1.65 1.65 0 0 0-1-1.51 1.65 1.65 0 0 0-1.82.33l-.06.06a2 2 0 1 1-2.83-2.83l.06-.06a1.65 1.65 0 0 0 .33-1.82 1.65 1.65 0 0 0-1.51-1H3a2 2 0 1 1 0-4h.09a1.65 1.65 0 0 0 1.51-1 1.65 1.65 0 0 0-.33-1.82l-.06-.06a2 2 0 1 1 2.83-2.83l.06.06a1.65 1.65 0 0 0 1.82.33H9a1.65 1.65 0 0 0 1-1.51V3a2 2 0 1 1 4 0v.09a1.65 1.65 0 0 0 1 1.51 1.65 1.65 0 0 0 1.82-.33l.06-.06a2 2 0 1 1 2.83 2.83l-.06.06a1.65 1.65 0 0 0-.33 1.82V9c.26.6.79 1 1.51 1H21a2 2 0 1 1 0 4h-.09c-.72 0-1.25.4-1.51 1z" />
        </svg>
      )

    default:
      return (
        <svg {...props}>
          <circle cx="12" cy="12" r="4" />
        </svg>
      )
  }
}
