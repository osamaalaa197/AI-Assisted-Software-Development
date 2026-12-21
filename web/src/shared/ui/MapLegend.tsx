// MapLegend (design-system catalogue; G2 prototype v1.4.4 `.legend`): names every status shape shown on the map.
// The shapes are decorative (the label carries the meaning, never colour or shape alone: DD-03).
import './map-legend.css';

export type StatusShape = 'GOOD' | 'MAINT' | 'OUT';

export function MapLegend({ items }: { items: { shape: StatusShape; label: string }[] }) {
  return (
    <div className="legend">
      {items.map((item) => (
        <div key={item.shape}>
          <span className={`shape ${item.shape}`} aria-hidden="true" />
          {item.label}
        </div>
      ))}
    </div>
  );
}
