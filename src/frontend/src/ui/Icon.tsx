const paths = {
  // A flanged electric motor with its shaft and feet.
  equipment: 'M3.500 6h9v8h-9ZM12.500 7.500H15v5h-2.500M15 10h2.500M5.750 8.500v3M8 8.500v3M10.250 8.500v3M4.500 14v2.500M11.500 14v2.500M3 16.500h3M10 16.500h3M6.500 6V3.500h3V6',
  dashboard: 'M3.500 3.500h5.500v6H3.500ZM11 3.500h5.500v3.500H11ZM11 9h5.500v7.500H11ZM3.500 11.500h5.500v5H3.500Z',
  report: 'M4 3.500v13h13M7.500 13.500v-3M11 13.500V6.500M14.500 13.500V9',
  requests: 'M7 3.5H5.5A1.5 1.5 0 0 0 4 5v11a1.5 1.5 0 0 0 1.5 1.5h9A1.5 1.5 0 0 0 16 16V5a1.5 1.5 0 0 0-1.5-1.5H13M7.8 2.5h4.4v2.6H7.8zM7.3 11.3l1.9 1.9 3.6-4',
  users: 'M7.5 9.5a3 3 0 1 0 0-6 3 3 0 0 0 0 6ZM2 16.5c.3-2.8 2.5-4.5 5.5-4.5s5.2 1.7 5.5 4.5M13 3.8a2.9 2.9 0 0 1 0 5.4M14.8 12.4c1.9.6 3 2.1 3.2 4.1',
  user: 'M10 9.8a3.4 3.4 0 1 0 0-6.8 3.4 3.4 0 0 0 0 6.8ZM3.5 17c.4-3 3-4.8 6.5-4.8s6.100 1.800 6.500 4.800',
  activity: 'M2.500 10.500h3l2.300-6 4 11 2.300-5h3.400',
  facility: 'M3 17V8.500l4.700 3V8.500l4.700 3V3.500H17V17ZM6.500 14h1M10 14h1M13.500 14h1',
  signOut: 'M8 3.500H5A1.500 1.500 0 0 0 3.500 5v10A1.500 1.500 0 0 0 5 16.500h3M12.500 13.500 16 10l-3.500-3.500M16 10H8',
  menu: 'M3 6h14M3 10h14M3 14h14',
  panel: 'M4.500 3.500h11A1.500 1.500 0 0 1 17 5v10a1.500 1.500 0 0 1-1.500 1.500h-11A1.500 1.500 0 0 1 3 15V5a1.500 1.500 0 0 1 1.500-1.500ZM8 3.500v13',
  search: 'M9 14.500a5.500 5.500 0 1 0 0-11 5.500 5.500 0 0 0 0 11ZM13 13l4 4',
  plus: 'M10 4v12M4 10h12',
  edit: 'm12.800 4.200 3 3L7 16l-3.700.7L4 13ZM11 6l3 3',
  check: 'm4.500 10.500 3.700 3.700 7.300-8',
  close: 'm5 5 10 10M15 5 5 15',
  minus: 'M5 10h10',
  calendar: 'M5 4.5h10A1.500 1.500 0 0 1 16.500 6v9a1.500 1.500 0 0 1-1.500 1.500H5A1.500 1.500 0 0 1 3.500 15V6A1.500 1.500 0 0 1 5 4.500ZM3.500 8.500h13M7 3v3M13 3v3',
  clock: 'M10 17a7 7 0 1 0 0-14 7 7 0 0 0 0 14ZM10 6v4.300l2.700 1.700',
  wrench: 'M16.700 6.300a4.200 4.200 0 0 1-5.700 4.900L6 16.200A1.550 1.550 0 0 1 3.800 14l5-5a4.200 4.200 0 0 1 4.900-5.700L11.300 5.700l.4 2.600 2.600.4Z',
  // A hexagon nut, and a dial with its needle.
  part: 'M6.500 3.900h7L17 10l-3.500 6.100h-7L3 10ZM10 12.700a2.700 2.700 0 1 0 0-5.400 2.700 2.700 0 0 0 0 5.400Z',
  gauge: 'M4.700 15.800a7.500 7.500 0 1 1 10.600 0M10 10.500l3-3.300M10 5.500v.1M5 10.500h.1M15 10.500h-.1',
  alert: 'M10 3 2.500 16.300h15ZM10 8v3.700M10 14v.1',
  info: 'M10 17a7 7 0 1 0 0-14 7 7 0 0 0 0 14ZM10 9.300v4M10 6.600v.1',
  down: 'm5.500 8 4.500 4.500L14.500 8',
  left: 'M12 5.500 7.500 10l4.500 4.500',
  right: 'M8 5.500 12.500 10 8 14.500',
  eye: 'M2 10s2.800-5.500 8-5.500S18 10 18 10s-2.800 5.500-8 5.500S2 10 2 10ZM10 12.300a2.300 2.300 0 1 0 0-4.600 2.300 2.300 0 0 0 0 4.600Z',
  eyeOff: 'M3 3l14 14M8 4.800A8 8 0 0 1 10 4.500c5.200 0 8 5.500 8 5.500a14 14 0 0 1-2.500 3.200M12 15.200a8 8 0 0 1-2 .3C4.800 15.500 2 10 2 10a14 14 0 0 1 3.200-3.800M8.400 8.400a2.300 2.300 0 0 0 3.200 3.200',
  lock: 'M5.500 9h9A1.500 1.500 0 0 1 16 10.500V15a1.500 1.500 0 0 1-1.500 1.500h-9A1.500 1.500 0 0 1 4 15v-4.500A1.500 1.500 0 0 1 5.500 9ZM6.800 9V6.700a3.200 3.200 0 0 1 6.400 0V9',
  refresh: 'M16 4v4h-4M4 16v-4h4M15.500 8A6 6 0 0 0 5 6.500M4.500 12A6 6 0 0 0 15 13.500',
  reopen: 'M4 4v4h4M4.300 8A6.500 6.500 0 1 1 3.500 11',
  power: 'M10 3v6.500M6.300 5.500a6 6 0 1 0 7.400 0',
}

export type IconName = keyof typeof paths

// Icons are decorative. The control that holds one carries the accessible name.
export function Icon({ name, size = 18 }: { name: IconName; size?: number }) {
  return <svg className="icon" width={size} height={size} viewBox="0 0 20 20" fill="none" stroke="currentColor"
    strokeWidth="1.6" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true" focusable="false">
    <path d={paths[name]} />
  </svg>
}

// The product name set in the interface typeface. It takes the text color around it.
export function Wordmark() {
  return <span className="wordmark">MMS</span>
}
