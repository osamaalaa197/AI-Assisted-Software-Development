// SegmentedToggle (design-system catalogue; G2 prototype v1.4.4 `.seg`): mutually exclusive view options.
// Buttons carry `aria-pressed` inside a named group; icons are decorative, the localised label names each option.
import type { ReactNode } from 'react';
import './segmented-toggle.css';

export type SegmentedOption<T extends string> = { value: T; label: string; icon?: ReactNode };

export function SegmentedToggle<T extends string>({ label, value, options, onChange }: {
  label: string;
  value: T;
  options: SegmentedOption<T>[];
  onChange: (value: T) => void;
}) {
  return (
    <div className="seg" role="group" aria-label={label}>
      {options.map((option) => (
        <button key={option.value} type="button" aria-pressed={value === option.value} onClick={() => onChange(option.value)}>
          {option.icon}
          {option.label}
        </button>
      ))}
    </div>
  );
}
