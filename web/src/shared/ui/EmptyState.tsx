// EmptyState / ForbiddenState (design-system catalogue): explains and offers the next step. Prototype `.empty`, `.forbid`.
import type { ReactNode } from 'react';
import { Icon, type IconName } from './Icon';
import './empty-state.css';

export function EmptyState({ icon, title, text, action, page = false }: {
  icon: IconName;
  title: string;
  text?: string;
  action?: ReactNode;
  /** Whole-page state (403/404): centred with the prototype's `.forbid` width. */
  page?: boolean;
}) {
  return (
    <div className={page ? 'panel empty forbid' : 'panel empty'}>
      <Icon name={icon} />
      <strong>{title}</strong>
      {text ? <span>{text}</span> : null}
      {action}
    </div>
  );
}
