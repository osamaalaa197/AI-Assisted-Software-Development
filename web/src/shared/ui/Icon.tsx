// Icons ported from the G2 prototype (v1.4.4) icon set: Lucide-style, 24 px grid, 1.8 stroke (ui-spec §10).
// Shapes are React elements, never HTML strings (ADR-005 v1.1, RV-SEC-10).
import type { ReactElement } from 'react';
import './icon.css';

const shapes = {
  pin: [<path key="a" d="M20 10c0 6-8 12-8 12S4 16 4 10a8 8 0 0 1 16 0Z" />, <circle key="b" cx="12" cy="10" r="3" />],
  dash: [
    <rect key="a" x="3" y="3" width="7" height="9" rx="1" />,
    <rect key="b" x="14" y="3" width="7" height="5" rx="1" />,
    <rect key="c" x="14" y="12" width="7" height="9" rx="1" />,
    <rect key="d" x="3" y="16" width="7" height="5" rx="1" />,
  ],
  map: [
    <path key="a" d="M14.1 5.9 9.9 3.8a2 2 0 0 0-1.8 0L3.6 6.1A1 1 0 0 0 3 7v12.4a1 1 0 0 0 1.4.9l3.7-1.9a2 2 0 0 1 1.8 0l4.2 2.1a2 2 0 0 0 1.8 0l4.5-2.3a1 1 0 0 0 .6-.9V4.6a1 1 0 0 0-1.4-.9l-3.7 1.9a2 2 0 0 1-1.8 0Z" />,
    <path key="b" d="M15 6v15M9 3v15" />,
  ],
  list: [<path key="a" d="M8 6h13M8 12h13M8 18h13M3 6h.01M3 12h.01M3 18h.01" />],
  plus: [<path key="a" d="M12 5v14M5 12h14" />],
  tag: [
    <path key="a" d="M12.6 2.6A2 2 0 0 0 11.2 2H4a2 2 0 0 0-2 2v7.2a2 2 0 0 0 .6 1.4l8.7 8.7a2.4 2.4 0 0 0 3.4 0l6.6-6.6a2.4 2.4 0 0 0 0-3.4Z" />,
    <circle key="b" cx="7.5" cy="7.5" r="1.5" />,
  ],
  users: [
    <path key="a" d="M16 21v-2a4 4 0 0 0-4-4H6a4 4 0 0 0-4 4v2" />,
    <circle key="b" cx="9" cy="7" r="4" />,
    <path key="c" d="M22 21v-2a4 4 0 0 0-3-3.9M16 3.1a4 4 0 0 1 0 7.8" />,
  ],
  search: [<circle key="a" cx="11" cy="11" r="7" />, <path key="b" d="m21 21-4.3-4.3" />],
  globe: [<circle key="a" cx="12" cy="12" r="10" />, <path key="b" d="M2 12h20M12 2a15 15 0 0 1 0 20M12 2a15 15 0 0 0 0 20" />],
  out: [<path key="a" d="M9 21H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h4M16 17l5-5-5-5M21 12H9" />],
  lock: [<rect key="a" x="3" y="11" width="18" height="11" rx="2" />, <path key="b" d="M7 11V7a5 5 0 0 1 10 0v4" />],
  alert: [<circle key="a" cx="12" cy="12" r="10" />, <path key="b" d="M12 8v4M12 16h.01" />],
  external: [<path key="a" d="M15 3h6v6" />, <path key="b" d="M10 14 21 3" />, <path key="c" d="M18 13v6a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2V8a2 2 0 0 1 2-2h6" />],
  refresh: [<path key="a" d="M3 12a9 9 0 0 1 15-6.7L21 8M21 3v5h-5M21 12a9 9 0 0 1-15 6.7L3 16M3 21v-5h5" />],
  // Dialog, Toast and the row actions of SCR-09 / SCR-10 (T-07 Q2)
  check: [<circle key="a" cx="12" cy="12" r="10" />, <path key="b" d="m9 12 2 2 4-4" />],
  x: [<path key="a" d="M18 6 6 18M6 6l12 12" />],
  edit: [<path key="a" d="M12 20h9M16.4 3.6a2.1 2.1 0 1 1 3 3L7 19l-4 1 1-4Z" />],
  trash: [<path key="a" d="M3 6h18M19 6v14a2 2 0 0 1-2 2H7a2 2 0 0 1-2-2V6M8 6V4a2 2 0 0 1 2-2h4a2 2 0 0 1 2 2v2" />],
  key: [<circle key="a" cx="7.5" cy="15.5" r="5.5" />, <path key="b" d="m21 2-9.6 9.6M15.5 7.5l3 3L22 7l-3-3" />],
  pause: [<circle key="a" cx="12" cy="12" r="10" />, <path key="b" d="M10 15V9M14 15V9" />],
  play: [<circle key="a" cx="12" cy="12" r="10" />, <path key="b" d="m10 8 6 4-6 4Z" />],
} satisfies Record<string, ReactElement[]>;

export type IconName = keyof typeof shapes;

/** Decorative icon (aria-hidden); `flip` mirrors directional icons in RTL. */
export function Icon({ name, flip = false }: { name: IconName; flip?: boolean }) {
  return (
    <svg className={flip ? 'i flip' : 'i'} viewBox="0 0 24 24" aria-hidden="true">
      {shapes[name]}
    </svg>
  );
}
