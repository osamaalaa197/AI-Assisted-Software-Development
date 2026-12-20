// Four prototype icons (G2 v1.4.4: filter, cal, back, fwd) used only by the list screen; kept here so the shared
// icon set (also changed by the asset form task) is not touched. Same look as shared/ui/Icon.
import type { ReactElement } from 'react';
import '../../../shared/ui/icon.css';

const shapes = {
  filter: <path d="M22 3H2l8 9.5V19l4 2v-8.5Z" />,
  cal: [<rect key="a" x="3" y="4" width="18" height="18" rx="2" />, <path key="b" d="M16 2v4M8 2v4M3 10h18" />],
  back: <path d="m15 18-6-6 6-6" />,
  fwd: <path d="m9 18 6-6-6-6" />,
} satisfies Record<string, ReactElement | ReactElement[]>;

export function ListIcon({ name, flip = false }: { name: keyof typeof shapes; flip?: boolean }) {
  return (
    <svg className={flip ? 'i flip' : 'i'} viewBox="0 0 24 24" aria-hidden="true">
      {shapes[name]}
    </svg>
  );
}
