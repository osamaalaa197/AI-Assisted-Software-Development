// shared/ui components added for T-13 (design-system catalogue): MapLegend, SegmentedToggle and the `list` icon.
import { render, screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { useState } from 'react';
import { describe, expect, it } from 'vitest';
import { Icon } from '../../shared/ui/Icon';
import { MapLegend } from '../../shared/ui/MapLegend';
import { SegmentedToggle } from '../../shared/ui/SegmentedToggle';

describe('MapLegend', () => {
  it('TC051_part_legend_names_each_status_shape_as_text', () => {
    const { container } = render(
      <MapLegend items={[{ shape: 'GOOD', label: 'Good' }, { shape: 'MAINT', label: 'Needs maintenance' }, { shape: 'OUT', label: 'Out of service' }]} />,
    );
    expect(screen.getByText('Good')).toBeInTheDocument();
    expect(screen.getByText('Needs maintenance')).toBeInTheDocument();
    expect(screen.getByText('Out of service')).toBeInTheDocument();
    const shapes = Array.from(container.querySelectorAll('.legend .shape'));
    expect(shapes.map((shape) => shape.className)).toEqual(['shape GOOD', 'shape MAINT', 'shape OUT']);
    expect(shapes.every((shape) => shape.getAttribute('aria-hidden') === 'true')).toBe(true);
  });
});

function ToggleHarness() {
  const [view, setView] = useState<'map' | 'list'>('map');
  return (
    <SegmentedToggle
      label="View"
      value={view}
      onChange={setView}
      options={[
        { value: 'map', label: 'Map', icon: <Icon name="map" /> },
        { value: 'list', label: 'List', icon: <Icon name="list" /> },
      ]}
    />
  );
}

describe('SegmentedToggle', () => {
  it('TC050_part_group_is_named_and_the_pressed_option_follows_the_value', async () => {
    const user = userEvent.setup();
    const { container } = render(<ToggleHarness />);
    const group = screen.getByRole('group', { name: 'View' });
    const map = within(group).getByRole('button', { name: 'Map' });
    const list = within(group).getByRole('button', { name: 'List' });
    expect(map).toHaveAttribute('aria-pressed', 'true');
    expect(list).toHaveAttribute('aria-pressed', 'false');
    expect(list.querySelector('svg')).toHaveAttribute('aria-hidden', 'true');
    expect(list.querySelector('svg path')).toHaveAttribute('d', 'M8 6h13M8 12h13M8 18h13M3 6h.01M3 12h.01M3 18h.01');
    await user.click(list);
    expect(list).toHaveAttribute('aria-pressed', 'true');
    expect(map).toHaveAttribute('aria-pressed', 'false');
    expect(container.querySelectorAll('.seg button')).toHaveLength(2);
  });
});
